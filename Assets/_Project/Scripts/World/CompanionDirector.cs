using UnityEngine;

// Story gate for the baby dragon (Core scene). Until Mira rescues it (flag "dragon_rescued"):
//   - it isn't with her;
//   - in a room with a DragonCaptiveSpot it waits there, caught in the hunters' net;
//   - the net stays LOCKED while any hunter (trapper / gunner) in that room is alive. When the last one
//     falls: HuntersDefeatedEvent + a notice, and Mira's next hit cuts the net.
// Freeing it (hitting the net) sets the flag and saves. From then on it follows her everywhere,
// rejoining her after every room change.
public class CompanionDirector : MonoBehaviour
{
    [SerializeField] private DragonCompanion _dragon;

    public static CompanionDirector Instance { get; private set; }

    // Hunters still guarding the captive dragon in the current room (0 when there is no captive here).
    public int Guards { get; private set; }
    public bool DragonHere { get; private set; }

    // No session (a test scene without Core) = the dragon is simply a companion.
    private static bool Rescued => GameSession.Instance == null || GameSession.Instance.HasFlag(WorldFlags.DragonRescued);

    private void Awake()
    {
        Instance = this;
        if (_dragon == null) _dragon = FindFirstObjectByType<DragonCompanion>(FindObjectsInactive.Include);
    }

    private void OnEnable()
    {
        EventBus<RoomEnteredEvent>.Subscribe(OnRoomEntered);
        EventBus<DragonCapturedEvent>.Subscribe(OnDragonCaptured);
        EventBus<EnemyDefeatedEvent>.Subscribe(OnEnemyDefeated);
    }

    private void OnDisable()
    {
        EventBus<RoomEnteredEvent>.Unsubscribe(OnRoomEntered);
        EventBus<DragonCapturedEvent>.Unsubscribe(OnDragonCaptured);
        EventBus<EnemyDefeatedEvent>.Unsubscribe(OnEnemyDefeated);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        // Hidden until the first room decides (the world fades in from black anyway).
        if (_dragon != null && !Rescued) _dragon.gameObject.SetActive(false);
    }

    private void OnRoomEntered(RoomEnteredEvent e)
    {
        Guards = 0;
        DragonHere = false;
        if (_dragon == null) return;
        if (Progress.HasFlag(WorldFlags.DragonHome))           // after the finale it lives with its parents
        {
            _dragon.gameObject.SetActive(false);
            return;
        }
        if (Rescued)
        {
            _dragon.gameObject.SetActive(true);
            _dragon.JoinPlayer();
            return;
        }
        DragonCaptiveSpot spot = FindFirstObjectByType<DragonCaptiveSpot>();
        _dragon.gameObject.SetActive(spot != null);
        if (spot == null) return;
        _dragon.MakeCaptive(spot.transform.position);
        DragonHere = true;
        Guards = CountHunters(null);
        _dragon.NetLocked = Guards > 0;
    }

    private void OnEnemyDefeated(EnemyDefeatedEvent e)
    {
        if (!DragonHere || Guards == 0 || !IsHunter(e.Enemy)) return;
        Guards = CountHunters(e.Enemy);   // the defeated one is destroyed only after this event
        if (Guards > 0) return;
        if (_dragon != null) _dragon.NetLocked = false;
        EventBus<HuntersDefeatedEvent>.Publish(new HuntersDefeatedEvent { RoomId = Room.Current != null ? Room.Current.RoomId : "" });
        Notice.Show("The hunters are gone. The little one is still caught in their net...", NoticeStyle.Story);
        Notice.Show("Strike the net (attack) to cut the dragon free", NoticeStyle.Tutorial);
    }

    // Trappers and gunners are the hunters; hounds are their animals and don't guard the net.
    private static bool IsHunter(Enemy e) => e is TrapperEnemy || e is GunnerEnemy;

    private static int CountHunters(Enemy ignore)
    {
        int n = 0;
        foreach (Enemy e in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            if (e != ignore && IsHunter(e) && !e.IsDead) n++;
        return n;
    }

    private void OnDragonCaptured(DragonCapturedEvent e)
    {
        if (e.Captured || Rescued || GameSession.Instance == null) return;
        GameSession.Instance.SetFlag(WorldFlags.DragonRescued);   // saves right away
        Debug.Log("[CompanionDirector] The dragon is free and joins Mira.");
    }
}
