using UnityEngine;

// Blocks a gated door (Phase 6, layout "gate X: <requirement>") with a wall until the requirement is met,
// and tells Mira why when she walks up to it:
//   light    -> a wall of darkness ("too dark to go on")
//   wings    -> (used on high exits) "too high to reach"
//   fireball -> "bramble" (usually real BrambleGate tiles are used instead)
//   flag:... -> e.g. a boss arena that stays shut until the boss falls
public class DoorGate : MonoBehaviour
{
    [SerializeField] private RoomDoor _door;
    [SerializeField] private Collider2D _wall;
    [SerializeField] private SpriteRenderer _veil;

    private float _nextNotice;
    private bool _open;

    public void Configure(RoomDoor door, Collider2D wall, SpriteRenderer veil)
    {
        _door = door;
        _wall = wall;
        _veil = veil;
    }

    private void Start() => Refresh(true);

    private void Update()
    {
        if (!_open) Refresh(false);
        if (_veil != null && _veil.enabled)
        {
            Color c = _veil.color;
            c.a = 0.85f + 0.1f * Mathf.Sin(Time.time * 1.7f);
            _veil.color = c;
        }
    }

    private void Refresh(bool instant)
    {
        bool open = _door == null || _door.IsOpen;
        if (open == _open && !instant) return;
        _open = open;
        if (_wall != null) _wall.enabled = !open;
        if (_veil != null) _veil.enabled = !open;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_open || !other.CompareTag("Player") || Time.time < _nextNotice) return;
        _nextNotice = Time.time + 4f;
        Notice.Show(Message(_door != null ? _door.Requires : ""), NoticeStyle.Hint, 3.5f);
    }

    public static string Message(string requires) => requires switch
    {
        AbilityIds.CandleLight => "Pitch black ahead. Without more light you'd be lost in there.",
        AbilityIds.EmberWings => "The way on is too high to reach.",
        AbilityIds.Fireball => "Thick bramble blocks the way.",
        _ => "The way is shut.",
    };
}
