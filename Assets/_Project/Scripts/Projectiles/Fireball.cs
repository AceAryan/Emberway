using UnityEngine;

// Mira's fireball (Phase 6, the dragon's gift). Flies straight, burns what it touches:
//   enemy        -> damage + posture, then bursts
//   IBurnable    -> burns it (bramble gates), then bursts
//   ground       -> bursts
// With the Flame Burst skill the burst also hits everything within `BurstRadius`.
// Created from code like the enemies' projectiles (no prefab).
public class Fireball : MonoBehaviour
{
    public const float BurstRadius = 1.7f;
    private const float Radius = 0.3f, Speed = 15f, Lifetime = 1.4f, PostureDamage = 30f;

    private Vector2 _velocity;
    private int _damage;
    private bool _burst;
    private float _life;
    private Sprite[] _frames;
    private float _animTime;
    private SpriteRenderer _sr;
    private Entity _owner;
    private int _groundLayer;
    private static readonly Collider2D[] Hits = new Collider2D[12];

    public static Fireball Spawn(Entity owner, Vector2 position, float direction, int damage, bool burst)
    {
        var go = new GameObject("Fireball");
        go.transform.position = position;
        go.transform.localScale = new Vector3(Mathf.Sign(direction), 1f, 1f);   // art flies right
        var fb = go.AddComponent<Fireball>();
        fb._owner = owner;
        fb._velocity = new Vector2(Mathf.Sign(direction) * Speed, 0f);
        fb._damage = damage;
        fb._burst = burst;
        fb._life = Lifetime;
        fb._groundLayer = LayerMask.NameToLayer("Ground");
        ProgressionArt art = ProgressionArt.Instance;
        fb._frames = art != null ? art.Fireball : null;
        fb._sr = go.AddComponent<SpriteRenderer>();
        fb._sr.sortingOrder = 30;
        if (fb._frames != null && fb._frames.Length > 0) fb._sr.sprite = fb._frames[0];
        var light = go.AddComponent<UnityEngine.Rendering.Universal.Light2D>();   // lights up dark caves as it flies
        light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
        light.color = new Color(1f, 0.6f, 0.3f);
        light.intensity = 1.2f;
        light.pointLightOuterRadius = 3f;
        light.pointLightInnerRadius = 0.2f;
        Sfx.Play("fireball_cast", position);
        return fb;
    }

    private void Update()
    {
        if (_frames == null || _frames.Length == 0) return;
        _animTime += Time.deltaTime;
        _sr.sprite = _frames[SpriteAnimationClock.FrameIndex(_animTime, 14f, _frames.Length, true)];
    }

    private void FixedUpdate()
    {
        transform.position += (Vector3)(_velocity * Time.fixedDeltaTime);
        _life -= Time.fixedDeltaTime;
        if (_life <= 0f)
        {
            Explode(false);
            return;
        }
        int n = Physics2D.OverlapCircle(transform.position, Radius, ContactFilter2D.noFilter, Hits);
        for (int i = 0; i < n; i++)
        {
            Collider2D col = Hits[i];
            IBurnable burnable = col.GetComponentInParent<IBurnable>();
            if (burnable != null)
            {
                burnable.Burn(transform.position);
                Explode(true);
                return;
            }
            if (col.CompareTag("Enemy") && col.TryGetComponent(out Entity enemy) && !enemy.IsDead)
            {
                HitEnemy(enemy);
                Explode(true);
                return;
            }
            if (col.gameObject.layer == _groundLayer && !col.isTrigger)
            {
                Explode(true);
                return;
            }
        }
    }

    private void HitEnemy(Entity enemy)
    {
        enemy.TakeDamage(new DamageInfo(_damage, transform.position, 5f) { Source = _owner, PostureDamage = PostureDamage, Fire = true });
    }

    private void Explode(bool impact)
    {
        ProgressionArt art = ProgressionArt.Instance;
        OneShotEffect.Spawn(art != null ? art.FireBurst : null, transform.position, 18f, 40, false, null);
        if (impact) Sfx.Play("fireball_hit", transform.position);
        if (_burst && impact)
        {
            int n = Physics2D.OverlapCircle(transform.position, BurstRadius, ContactFilter2D.noFilter, Hits);
            for (int i = 0; i < n; i++)
            {
                IBurnable b = Hits[i].GetComponentInParent<IBurnable>();
                if (b != null) b.Burn(transform.position);
                else if (Hits[i].CompareTag("Enemy") && Hits[i].TryGetComponent(out Entity e) && !e.IsDead)
                    e.TakeDamage(new DamageInfo(1, transform.position, 4f) { Source = _owner, PostureDamage = 15f, Fire = true });
            }
            CameraShake.Shake(0.15f, 0.12f);
        }
        Destroy(gameObject);
    }
}
