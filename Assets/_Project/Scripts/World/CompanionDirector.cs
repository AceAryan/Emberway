using UnityEngine;

// Story gate for the baby dragon (Core scene). Until Mira rescues it (flag "dragon_rescued"):
//   - it isn't with her;
//   - in a room with a DragonCaptiveSpot it waits there, caught in the hunters' net.
// Freeing it (hitting the net) sets the flag and saves. From then on it follows her everywhere,
// rejoining her after every room change.
public class CompanionDirector : MonoBehaviour
{
    [SerializeField] private DragonCompanion _dragon;

    // No session (a test scene without Core) = the dragon is simply a companion.
    private static bool Rescued => GameSession.Instance == null || GameSession.Instance.HasFlag(WorldFlags.DragonRescued);

    private void Awake()
    {
        if (_dragon == null) _dragon = FindFirstObjectByType<DragonCompanion>(FindObjectsInactive.Include);
    }

    private void OnEnable()
    {
        EventBus<RoomEnteredEvent>.Subscribe(OnRoomEntered);
        EventBus<DragonCapturedEvent>.Subscribe(OnDragonCaptured);
    }

    private void OnDisable()
    {
        EventBus<RoomEnteredEvent>.Unsubscribe(OnRoomEntered);
        EventBus<DragonCapturedEvent>.Unsubscribe(OnDragonCaptured);
    }

    private void Start()
    {
        // Hidden until the first room decides (the world fades in from black anyway).
        if (_dragon != null && !Rescued) _dragon.gameObject.SetActive(false);
    }

    private void OnRoomEntered(RoomEnteredEvent e)
    {
        if (_dragon == null) return;
        if (Rescued)
        {
            _dragon.gameObject.SetActive(true);
            _dragon.JoinPlayer();
            return;
        }
        DragonCaptiveSpot spot = FindFirstObjectByType<DragonCaptiveSpot>();
        _dragon.gameObject.SetActive(spot != null);
        if (spot != null) _dragon.MakeCaptive(spot.transform.position);
    }

    private void OnDragonCaptured(DragonCapturedEvent e)
    {
        if (e.Captured || Rescued || GameSession.Instance == null) return;
        GameSession.Instance.SetFlag(WorldFlags.DragonRescued);   // saves right away
        Debug.Log("[CompanionDirector] The dragon is free and joins Mira.");
    }
}
