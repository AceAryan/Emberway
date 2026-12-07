using System.Collections.Generic;
using UnityEngine;

// Thorns and other environmental hazards (a trigger box). Touching one hurts Mira (ignoring
// i-frames and dashes) and sends her back to the last safe ground she stood on.
[RequireComponent(typeof(BoxCollider2D))]
public class HazardZone : MonoBehaviour
{
    private static readonly List<HazardZone> All = new List<HazardZone>();

    [SerializeField] private int _damage = 1;

    private BoxCollider2D _box;

    private void Awake() => _box = GetComponent<BoxCollider2D>();

    private void OnEnable() => All.Add(this);

    private void OnDisable() => All.Remove(this);

    // Is `point` within `radius` of any hazard? (A spot right next to thorns isn't a safe respawn spot.)
    public static bool IsNear(Vector2 point, float radius)
    {
        foreach (HazardZone h in All)
        {
            if (h._box == null) continue;
            Bounds b = h._box.bounds;
            b.Expand(new Vector3(radius * 2f, radius * 2f, 1f));
            if (b.Contains(new Vector3(point.x, point.y, b.center.z))) return true;
        }
        return false;
    }

    private void OnTriggerEnter2D(Collider2D other) => Hit(other);

    private void OnTriggerStay2D(Collider2D other) => Hit(other);

    private void Hit(Collider2D other)
    {
        if (!other.CompareTag("Player") || !other.TryGetComponent(out PlayerController player)) return;
        if (player.IsRespawning || player.IsDead) return;
        if (WorldManager.Instance != null)
        {
            WorldManager.Instance.HazardHit(_damage);
        }
        else if (player.HazardHit(_damage))   // test scenes without a world: just put her back
        {
            player.Teleport(player.LastSafePosition, player.Facing, Vector2.zero);
        }
    }
}
