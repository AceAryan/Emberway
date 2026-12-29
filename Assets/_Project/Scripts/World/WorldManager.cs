using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs the world (Core scene): exactly one ROOM scene is loaded next to Core at a time.
//
//   Boot          load the save, open the right room (last hearth / new game / the room you pressed Play in)
//   UseDoor       fade out -> swap rooms -> place Mira at the matching door -> fade in
//   RestAt        light the hearth, heal, save, reload the room (enemies come back), fade in
//   Death         fade out -> reload the last hearth's room -> respawn Mira there
//   HazardHit     thorns / pit: damage, then a quick fade back to the last safe ground
//   TravelTo      Phase 8: hearth fast travel (from the hearth menu's Travel, via MapScreen)
//
// Everything else (player, dragon, camera, HUD) lives in Core and is never unloaded.
// See Docs/Systems/World.md and ADR 0008.
public class WorldManager : MonoBehaviour
{
    public static WorldManager Instance { get; private set; }

    // Editor "play the open room" support (Editor/PlayFromRoom.cs writes this).
    public const string DevStartRoomKey = "Emberway.DevStartRoom";

    [SerializeField] private string _newGameRoom = "Hut";
    [SerializeField] private float _fadeOutTime = 0.25f;
    [SerializeField] private float _fadeInTime = 0.3f;
    [Tooltip("After dying: wait this long (death plays out) before fading out.")]
    [SerializeField] private float _deathWait = 1f;
    [SerializeField] private float _hazardFadeTime = 0.12f;
    [Tooltip("Falling this far below the room's bottom edge counts as falling into a pit.")]
    [SerializeField] private float _pitDepth = 1.5f;
    [SerializeField] private int _pitDamage = 1;
    [Tooltip("Upward speed given when arriving through a floor opening from below.")]
    [SerializeField] private float _upwardArrivalSpeed = 14f;

    private PlayerController _player;
    private Camera _camera;
    private CinemachineCamera _vcam;
    private CinemachineConfiner2D _confiner;
    private ScreenFader _fader;
    private Scene _roomScene;
    private bool _busy;
    private bool _travelling;   // Phase 8: fast travel took over from the hearth menu

    public bool IsBusy => _busy;
    private GameSession Session => GameSession.Instance;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (!TryGetComponent(out HintDirector _)) gameObject.AddComponent<HintDirector>();   // stuck-player hints
        if (!TryGetComponent(out RoomLighting _)) gameObject.AddComponent<RoomLighting>();   // ambient light + bloom
        if (!TryGetComponent(out CutsceneDirector _)) gameObject.AddComponent<CutsceneDirector>();   // story stills
        _fader = ScreenFader.Create(transform);
        _fader.SetAlpha(1f);   // start black; Boot fades in
    }

    private void OnEnable()
    {
        EventBus<PlayerDiedEvent>.Subscribe(OnPlayerDied);
        HearthMenu.TravelHandler = OfferTravel;
    }

    private void OnDisable()
    {
        EventBus<PlayerDiedEvent>.Unsubscribe(OnPlayerDied);
        if (HearthMenu.TravelHandler == OfferTravel) HearthMenu.TravelHandler = null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Hearth menu > Travel: show the map of lit hearths. False = nowhere else to go yet (the menu stays open).
    private bool OfferTravel(string fromHearth)
    {
        bool opened = MapScreen.OpenTravel(fromHearth, pick => StartCoroutine(TravelRoutine(pick.Room, pick.HearthId)), CancelTravel);
        if (!opened)
        {
            Notice.Show("Light another hearth to travel between them.", NoticeStyle.Hint, 3f);
            return false;
        }
        _travelling = true;
        return true;
    }

    // Dev mode (pause menu > Dev: Teleport): pick ANY room on the map, go there without resting or saving.
    public void OfferDevTeleport()
    {
        if (_busy || _player == null) return;
        if (!MapScreen.OpenDevTeleport(pick => StartCoroutine(TravelRoutine(pick.Room, pick.HearthId, false)), null))
            Notice.Show("No world map baked (Rebuild Rooms).", NoticeStyle.Hint, 2f);
    }

    // Trailer capture (ShowcaseDirector): go to a room and stand at `tiles` from its bottom-left (null = its spawn).
    // No save, no rest. Waits until the room is in and the camera has settled.
    public IEnumerator ShowcaseGoTo(string roomId, Vector2? tiles, float facing)
    {
        while (_busy) yield return null;
        _busy = true;
        _player.SetControlLocked(true);
        yield return _fader.FadeTo(1f, 0.15f);
        _player.SetFrozen(true);
        yield return SwapRoom(roomId);
        _player.SetFrozen(false);
        Room room = Room.Current;
        Vector2 at = room == null ? Vector2.zero
                   : tiles.HasValue ? new Vector2(room.Area.xMin + tiles.Value.x, room.Area.yMin + tiles.Value.y) : room.DefaultSpawn;
        Place(at, facing, Vector2.zero);
        AnnounceRoom();
        yield return _fader.FadeTo(0f, 0.15f);
        _player.SetControlLocked(false);
        _busy = false;
    }

    private void CancelTravel()
    {
        _travelling = false;
        _player.SetControlLocked(false);
        _busy = false;
    }

    private IEnumerator TravelRoutine(string roomId, string hearthId, bool rest = true)
    {
        _busy = true;
        _travelling = true;
        _player.SetControlLocked(true);
        Sfx.UI("door", 0.8f);
        yield return _fader.FadeTo(1f, 0.5f);
        if (Session != null && rest)
        {
            Session.Data.RestAt(roomId, hearthId);
            Session.Save();
        }
        _player.SetFrozen(true);
        yield return SwapRoom(roomId);
        _player.SetFrozen(false);
        PlaceAtHearthOrSpawn(hearthId);
        AnnounceRoom();
        yield return _fader.FadeTo(0f, 0.6f);
        _player.SetControlLocked(false);
        _travelling = false;
        _busy = false;
    }

    private void Start()
    {
        _player = FindFirstObjectByType<PlayerController>();
        _camera = Camera.main;
        _vcam = FindFirstObjectByType<CinemachineCamera>();
        if (_vcam != null && !_vcam.TryGetComponent(out _confiner))
            _confiner = _vcam.gameObject.AddComponent<CinemachineConfiner2D>();
        if (_player == null)
        {
            Debug.LogError("[WorldManager] No PlayerController in the Core scene.");
            return;
        }
        _player.ExternalRespawn = true;
        StartCoroutine(BootRoutine());
    }

    private void Update()
    {
        // Fell out of the bottom of the room (a pit with no exit).
        Room room = Room.Current;
        if (_busy || room == null || _player == null || _player.IsRespawning || _player.IsDead) return;
        if (_player.transform.position.y < room.Area.yMin - _pitDepth)
            HazardHit(_pitDamage);
    }

    // =====================================================================
    // Public API
    // =====================================================================

    public void UseDoor(RoomDoor door)
    {
        if (_busy || door == null || string.IsNullOrEmpty(door.TargetRoom)) return;
        StartCoroutine(DoorRoutine(door.TargetRoom, door.TargetDoor));
    }

    public void RestAt(Hearth hearth)
    {
        if (_busy || hearth == null || Room.Current == null) return;
        StartCoroutine(RestRoutine(hearth.HearthId));
    }

    public void HazardHit(int damage)
    {
        if (_busy || _player == null) return;
        if (_player.HazardHit(damage))             // survived: back to safe ground
            StartCoroutine(HazardRoutine());
        // else: she died -> PlayerDiedEvent -> DeathRoutine
    }

    // =====================================================================
    // Flows
    // =====================================================================

    private IEnumerator BootRoutine()
    {
        _busy = true;
        _player.SetControlLocked(true);
        _player.SetFrozen(true);

        string room = _newGameRoom;
        string hearthId = null;
        string devRoom = ConsumeDevStartRoom();
        if (!string.IsNullOrEmpty(devRoom)) room = devRoom;
        else if (Session != null && Session.Data.HasHearth)
        {
            room = Session.Data.HearthRoom;
            hearthId = Session.Data.HearthId;
        }

        yield return SwapRoom(room);
        if (Room.Current == null && room != _newGameRoom)
        {
            Debug.LogWarning($"[WorldManager] Couldn't load '{room}', starting a new game room instead.");
            hearthId = null;
            yield return SwapRoom(_newGameRoom);
        }
        _player.SetFrozen(false);
        PlaceAtHearthOrSpawn(hearthId);
        AnnounceRoom();

        GameManager.Instance?.TransitionTo(GameState.Playing);
        yield return _fader.FadeTo(0f, _fadeInTime);
        _player.SetControlLocked(false);
        _busy = false;
    }

    private IEnumerator DoorRoutine(string targetRoom, string targetDoor)
    {
        _busy = true;
        _player.SetControlLocked(true);
        _player.SetFrozen(true);                   // no falling while the floor is being swapped
        Sfx.UI("door", 0.8f);
        yield return _fader.FadeTo(1f, _fadeOutTime);

        yield return SwapRoom(targetRoom);
        Room room = Room.Current;
        RoomDoor arrival = room != null ? room.FindDoor(targetDoor) : null;
        _player.SetFrozen(false);                  // floor is back
        if (arrival == null)
        {
            Debug.LogError($"[WorldManager] Room '{targetRoom}' has no door '{targetDoor}'.");
            Place(room != null ? room.DefaultSpawn : Vector2.zero, _player.Facing, Vector2.zero);
        }
        else
        {
            // Came up through a floor opening: pop up out of it. Otherwise arrive standing still.
            Vector2 velocity = arrival.Edge == RoomLayout.Edge.Bottom ? new Vector2(0f, _upwardArrivalSpeed) : Vector2.zero;
            float facing = arrival.ArrivalFacing != 0f ? arrival.ArrivalFacing : _player.Facing;
            Place(arrival.SpawnPoint, facing, velocity);
        }
        AnnounceRoom();

        yield return _fader.FadeTo(0f, _fadeInTime);
        _player.SetControlLocked(false);
        _busy = false;
    }

    private IEnumerator RestRoutine(string hearthId)
    {
        _busy = true;
        _player.SetControlLocked(true);
        string roomId = Room.Current.RoomId;
        Hearth hearth = Room.Current.FindHearth(hearthId);
        if (hearth != null) hearth.Light();
        Sfx.UI("rest", 0.8f);

        yield return new WaitForSecondsRealtime(0.5f);   // watch the fire catch
        yield return _fader.FadeTo(1f, 0.4f);

        _player.RestoreFull();
        if (Session != null)
        {
            Session.Data.RestAt(roomId, hearthId);
            Session.Save();
        }
        _player.SetFrozen(true);
        yield return SwapRoom(roomId);                   // reload: enemies are back
        _player.SetFrozen(false);
        PlaceAtHearthOrSpawn(hearthId);
        AnnounceRoom();
        EventBus<HearthRestedEvent>.Publish(new HearthRestedEvent { HearthId = hearthId, RoomId = roomId });

        yield return _fader.FadeTo(0f, 0.5f);
        HearthMenu.Open(hearthId);                       // skills (Phase 6), travel (Phase 8)
        while (HearthMenu.IsOpen) yield return null;
        if (_busy && !_travelling) _player.SetControlLocked(false);
        if (!_travelling) _busy = false;
    }

    private void OnPlayerDied(PlayerDiedEvent e)
    {
        if (_player != null && _player.ExternalRespawn) StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        while (_busy) yield return null;                 // e.g. died during a hazard fade
        _busy = true;
        yield return new WaitForSecondsRealtime(_deathWait);
        yield return _fader.FadeTo(1f, 0.5f);

        string room = _newGameRoom;
        string hearthId = null;
        if (Session != null && Session.Data.HasHearth)
        {
            room = Session.Data.HearthRoom;
            hearthId = Session.Data.HearthId;
        }
        yield return SwapRoom(room);                     // always reload: enemies reset

        Hearth hearth = hearthId != null && Room.Current != null ? Room.Current.FindHearth(hearthId) : null;
        Vector2 pos = hearth != null ? hearth.RestPoint : Room.Current != null ? Room.Current.DefaultSpawn : Vector2.zero;
        _player.RespawnAt(pos, hearth != null ? hearth.RestFacing : 1f);
        SnapCamera();
        AnnounceRoom();

        yield return _fader.FadeTo(0f, 0.6f);
        _busy = false;
    }

    private IEnumerator HazardRoutine()
    {
        _busy = true;
        _player.SetControlLocked(true);
        yield return new WaitForSecondsRealtime(0.15f);  // see the hit
        _player.SetFrozen(true);
        yield return _fader.FadeTo(1f, _hazardFadeTime);
        _player.SetFrozen(false);
        Place(_player.LastSafePosition, _player.Facing, Vector2.zero);
        yield return new WaitForSecondsRealtime(0.1f);
        yield return _fader.FadeTo(0f, _hazardFadeTime * 2f);
        _player.SetControlLocked(false);
        _busy = false;
    }

    // =====================================================================
    // Helpers
    // =====================================================================

    // Unload the current room (if any) and load `roomId` (a scene name) next to Core.
    private IEnumerator SwapRoom(string roomId)
    {
        if (_roomScene.IsValid() && _roomScene.isLoaded)
            yield return SceneManager.UnloadSceneAsync(_roomScene);

        AsyncOperation load = SceneManager.LoadSceneAsync(roomId, LoadSceneMode.Additive);
        if (load == null)
        {
            Debug.LogError($"[WorldManager] Room scene '{roomId}' isn't in the build's scene list. Run Emberway > Setup > Phase 5 World.");
            yield break;
        }
        yield return load;
        _roomScene = SceneManager.GetSceneByName(roomId);
        SceneManager.SetActiveScene(_roomScene);       // spawned projectiles/effects belong to the room
        ApplyRoomCamera(Room.Current);
    }

    private void PlaceAtHearthOrSpawn(string hearthId)
    {
        Room room = Room.Current;
        Hearth hearth = hearthId != null && room != null ? room.FindHearth(hearthId) : null;
        if (hearth != null) Place(hearth.RestPoint, hearth.RestFacing, Vector2.zero);
        else Place(room != null ? room.DefaultSpawn : Vector2.zero, 1f, Vector2.zero);
    }

    private void Place(Vector2 position, float facing, Vector2 velocity)
    {
        _player.Teleport(position, facing, velocity);
        SnapCamera();
    }

    private void AnnounceRoom()
    {
        Room room = Room.Current;
        if (room == null) return;
        bool first = Session != null && Session.Data.MarkVisited(room.RoomId);
        EventBus<RoomEnteredEvent>.Publish(new RoomEnteredEvent { RoomId = room.RoomId, FirstVisit = first });
    }

    private void ApplyRoomCamera(Room room)
    {
        if (room == null) return;
        if (_camera != null) _camera.backgroundColor = room.Background;
        if (_confiner != null)
        {
            _confiner.BoundingShape2D = room.CameraBounds;
            _confiner.InvalidateBoundingShapeCache();
        }
    }

    // Jump the camera to Mira instead of gliding across the new room.
    private void SnapCamera()
    {
        if (_vcam == null) return;
        _vcam.PreviousStateIsValid = false;
    }

    private static string ConsumeDevStartRoom()
    {
#if UNITY_EDITOR
        string room = UnityEditor.SessionState.GetString(DevStartRoomKey, "");
        UnityEditor.SessionState.EraseString(DevStartRoomKey);
        return room;
#else
        return null;
#endif
    }
}
