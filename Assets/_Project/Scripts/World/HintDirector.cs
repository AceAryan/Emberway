using UnityEngine;

// Stuck-player helper (Core scene; WorldManager adds it). If nothing counts as progress for
// `firstDelay` seconds of PLAY time (paused / fading / cutscene time doesn't count), a Hint notice says what
// to do next (HintBook). Then it repeats every `repeatDelay` seconds until progress is made.
//
// Progress = entering a room for the first time, resting at a hearth, the hunters falling, freeing the dragon.
public class HintDirector : MonoBehaviour
{
    [SerializeField] private float _firstDelay = 300f;   // 5 minutes
    [SerializeField] private float _repeatDelay = 120f;

    private readonly StuckTimer _timer = new StuckTimer();
    private PlayerController _player;

    public float SecondsWithoutProgress => _timer.Elapsed;

    private void Awake()
    {
        _timer.FirstDelay = _firstDelay;
        _timer.RepeatDelay = _repeatDelay;
    }

    private void OnEnable()
    {
        EventBus<RoomEnteredEvent>.Subscribe(OnRoomEntered);
        EventBus<HearthRestedEvent>.Subscribe(OnRested);
        EventBus<HuntersDefeatedEvent>.Subscribe(OnHuntersDefeated);
        EventBus<DragonCapturedEvent>.Subscribe(OnDragonCaptured);
    }

    private void OnDisable()
    {
        EventBus<RoomEnteredEvent>.Unsubscribe(OnRoomEntered);
        EventBus<HearthRestedEvent>.Unsubscribe(OnRested);
        EventBus<HuntersDefeatedEvent>.Unsubscribe(OnHuntersDefeated);
        EventBus<DragonCapturedEvent>.Unsubscribe(OnDragonCaptured);
    }

    private void Update()
    {
        if (_player == null) _player = FindFirstObjectByType<PlayerController>();
        bool playing = Time.timeScale > 0f && _player != null && !_player.ControlLocked
                       && (WorldManager.Instance == null || !WorldManager.Instance.IsBusy);
        if (!playing || !_timer.Tick(Time.deltaTime)) return;
        ShowHint();
    }

    // Also usable from a debug key / menu later.
    public void ShowHint()
    {
        GameSession session = GameSession.Instance;
        if (session == null) return;
        CompanionDirector companion = CompanionDirector.Instance;
        var context = new HintContext
        {
            CurrentRoom = Room.Current != null ? Room.Current.RoomId : "",
            DragonHere = companion != null && companion.DragonHere,
            Guards = companion != null ? companion.Guards : 0,
        };
        string hint = HintBook.Next(session.Data, context);
        if (hint != null) Notice.Show(hint, NoticeStyle.Hint, 9f);
    }

    private void OnRoomEntered(RoomEnteredEvent e) { if (e.FirstVisit) _timer.Progress(); }
    private void OnRested(HearthRestedEvent e) => _timer.Progress();
    private void OnHuntersDefeated(HuntersDefeatedEvent e) => _timer.Progress();
    private void OnDragonCaptured(DragonCapturedEvent e) { if (!e.Captured) _timer.Progress(); }
}
