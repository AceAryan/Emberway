using UnityEngine;

// Marker in a room: before the rescue, the baby dragon waits here caught in a net (CompanionDirector).
public class DragonCaptiveSpot : MonoBehaviour
{
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.85f, 0.26f, 0.23f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, 0.35f);
    }
}
