using UnityEngine;

// Projectile maths. Pure static functions (testable).
public static class Ballistics
{
    // Launch velocity that makes a projectile under constant `gravity` travel from `from` to `to`
    // in exactly `flightTime` seconds.
    //   position(t) = from + v*t + 0.5*g*t^2   ->   v = (to - from - 0.5*g*t^2) / t
    public static Vector2 LaunchVelocity(Vector2 from, Vector2 to, Vector2 gravity, float flightTime)
    {
        float t = Mathf.Max(0.05f, flightTime);
        return (to - from - 0.5f * gravity * t * t) / t;
    }

    // Position after `t` seconds (used by tests and gizmos).
    public static Vector2 PositionAt(Vector2 from, Vector2 velocity, Vector2 gravity, float t)
    {
        return from + velocity * t + 0.5f * gravity * t * t;
    }

    // Flight time that grows with distance, so far throws arc higher instead of flying flat.
    public static float FlightTimeFor(float distance, float speed, float min, float max)
    {
        return Mathf.Clamp(distance / Mathf.Max(0.01f, speed), min, max);
    }
}
