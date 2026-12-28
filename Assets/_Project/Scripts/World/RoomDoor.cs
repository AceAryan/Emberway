using UnityEngine;

// An exit on the edge of a room (a trigger strip). Walking into it takes Mira to TargetRoom,
// arriving at that room's door TargetDoor. Door ids are single letters (the layout's grid letters).
[RequireComponent(typeof(BoxCollider2D))]
public class RoomDoor : MonoBehaviour
{
    [SerializeField] private string _doorId = "A";
    [SerializeField] private string _targetRoom;
    [SerializeField] private string _targetDoor = "A";
    [SerializeField] private RoomLayout.Edge _edge;
    [Tooltip("Arrival point when coming IN through this door (inside the room, outside the trigger).")]
    [SerializeField] private Transform _spawnPoint;
    [Tooltip("Phase 6: \"\" = open; an ability (fireball, light, wings) or flag:<name> needed to pass.")]
    [SerializeField] private string _requires = "";

    // Phase 7: a boss fight seals every door of the room until it's won (BossArena).
    public static bool Sealed;

    public string DoorId => _doorId;
    public string TargetRoom => _targetRoom;
    public string TargetDoor => _targetDoor;
    public RoomLayout.Edge Edge => _edge;
    public string Requires => _requires;
    public bool IsOpen => RoomLayout.IsMet(_requires, Progress.Data);
    public void SetRequirement(string requires) => _requires = requires ?? "";
    public Vector2 SpawnPoint => _spawnPoint != null ? (Vector2)_spawnPoint.position : (Vector2)transform.position;

    // Facing when arriving through this door: into the room.
    public float ArrivalFacing => _edge == RoomLayout.Edge.Left ? 1f : _edge == RoomLayout.Edge.Right ? -1f : 0f;

    public void Configure(string doorId, string targetRoom, string targetDoor, RoomLayout.Edge edge, Transform spawnPoint)
    {
        _doorId = doorId;
        _targetRoom = targetRoom;
        _targetDoor = targetDoor;
        _edge = edge;
        _spawnPoint = spawnPoint;
    }

    private void OnTriggerEnter2D(Collider2D other) => TryUse(other);

    // Stay too: if Mira was standing in it when control came back, she still leaves.
    private void OnTriggerStay2D(Collider2D other) => TryUse(other);

    private void TryUse(Collider2D other)
    {
        if (!other.CompareTag("Player") || WorldManager.Instance == null) return;
        if (!other.TryGetComponent(out PlayerController player) || player.IsRespawning || player.IsDead) return;
        if (!IsOpen || Sealed) return;   // the DoorGate's / arena seal's wall handles it
        WorldManager.Instance.UseDoor(this);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.6f, 0.6f);
        if (TryGetComponent(out BoxCollider2D box))
            Gizmos.DrawWireCube(transform.TransformPoint(box.offset), box.size);
        Gizmos.DrawWireSphere(SpawnPoint, 0.25f);
    }
}
