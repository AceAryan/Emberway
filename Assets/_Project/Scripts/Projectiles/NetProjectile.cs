using UnityEngine;

// The trapper's net: lobbed in an arc. Catches Mira (root) or the baby dragon (captured).
// Perfectly parried, it's lobbed back and tangles the trapper himself.
public class NetProjectile : Projectile
{
    private float _rootTime;
    private float _tangleTime;
    private float _flightSpeed;

    public void Configure(float rootTime, float tangleTime, float flightSpeed)
    {
        _rootTime = rootTime;
        _tangleTime = tangleTime;
        _flightSpeed = flightSpeed;
    }

    protected override void OnHitPlayer(PlayerController player)
    {
        if (player.TryNet(_rootTime)) Sfx.Play("net_snare", player.transform.position);
    }

    // The dragon (or anything else nettable that isn't the player).
    protected override bool TryHitOther(Collider2D col)
    {
        if (!col.TryGetComponent(out INettable target) || target is PlayerController) return false;
        if (!target.TryNet(_rootTime)) return false;   // already caught: fly past
        Sfx.Play("net_snare", transform.position);
        Despawn(false);
        return true;
    }

    protected override void Reflect()
    {
        base.Reflect();
        if (Owner == null) return;
        // Arc back onto the thrower instead of flying straight.
        Vector2 from = transform.position, to = Owner.transform.position;
        float t = Ballistics.FlightTimeFor(Vector2.Distance(from, to), _flightSpeed, 0.35f, 0.8f);
        Gravity = Physics2D.gravity;
        Velocity = Ballistics.LaunchVelocity(from, to, Gravity, t);
    }

    protected override void OnHitEnemy(Enemy enemy)
    {
        base.OnHitEnemy(enemy);           // damage + posture
        if (!enemy.IsDead) enemy.Entangle(_tangleTime);
    }
}
