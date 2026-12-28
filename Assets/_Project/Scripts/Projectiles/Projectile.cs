using UnityEngine;

// A thrown/fired object created from code (no prefab): moves itself, checks overlaps itself
// (same idea as enemy contact damage, ADR 0004) and plays its own little sprite loop.
//
// Hitting the player goes through PlayerController.TakeDamage, so dash (dodge) and parry just work:
//   landed           -> OnHitPlayer, gone
//   parried perfect  -> reflected back at the shooter (now it hits ENEMIES)
//   parried imperfect-> breaks
//   dodged           -> keeps flying
public class Projectile : MonoBehaviour, IParryReceiver
{
    private const int SortingOrder = 30;

    protected Enemy Owner;
    protected Vector2 Velocity;
    protected Vector2 Gravity;
    protected int Damage;
    protected float Knockback;
    protected bool Reflected;

    // Phase 7: red danger projectiles can't be parried (dodge them); ground-huggers (shockwaves) ignore floors.
    public bool Unblockable { get; set; }
    public bool IgnoreGround { get; set; }

    private float _radius;
    private float _lifeLeft;
    private float _reflectPosture;
    private Sprite[] _frames;
    private float _fps;
    private bool _loop;
    private float _animTime;
    private SpriteRenderer _renderer;
    private bool _parryHandled;
    private int _groundLayer;

    private static readonly Collider2D[] Hits = new Collider2D[8];
    private static readonly ContactFilter2D AnyCollider = ContactFilter2D.noFilter;   // includes triggers

    // Create a projectile of type T (Projectile or a subclass) at `position`.
    public static T Spawn<T>(Sprite[] frames, Vector2 position, float radius, float fps = 10f, bool loop = true) where T : Projectile
    {
        var go = new GameObject(typeof(T).Name);
        go.transform.position = position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = SortingOrder;
        var p = go.AddComponent<T>();
        p._renderer = sr;
        p._frames = frames;
        p._fps = fps;
        p._loop = loop;
        p._radius = radius;
        p._groundLayer = LayerMask.NameToLayer("Ground");
        if (frames != null && frames.Length > 0) sr.sprite = frames[0];
        return p;
    }

    public void Launch(Enemy owner, Vector2 velocity, Vector2 gravity, int damage, float knockback,
                       float lifetime, float reflectPosture)
    {
        Owner = owner;
        Velocity = velocity;
        Gravity = gravity;
        Damage = damage;
        Knockback = knockback;
        _lifeLeft = lifetime;
        _reflectPosture = reflectPosture;
    }

    private void Update()
    {
        if (_frames == null || _frames.Length == 0) return;
        _animTime += Time.deltaTime;
        _renderer.sprite = _frames[SpriteAnimationClock.FrameIndex(_animTime, _fps, _frames.Length, _loop)];
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Velocity += Gravity * dt;
        transform.position += (Vector3)(Velocity * dt);

        _lifeLeft -= dt;
        if (_lifeLeft <= 0f)
        {
            Despawn(true);
            return;
        }

        TryGlint();
        int count = Physics2D.OverlapCircle(transform.position, _radius, AnyCollider, Hits);
        for (int i = 0; i < count; i++)
        {
            if (HandleHit(Hits[i])) return;   // true = this projectile is done
        }
    }

    // 5.6 Polish: the parry cue for shots is timed to the shot itself: when it is GlintLead seconds from
    // reaching Mira it flashes, plays the glint sound and starts the timing ring (Settings: Parry guide).
    public const float GlintLead = 0.32f;
    private bool _glinted;
    private static Transform _playerT;

    private void TryGlint()
    {
        if (_glinted || Reflected) return;
        if (_playerT == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            _playerT = p.transform;
        }
        Vector2 to = (Vector2)_playerT.position - (Vector2)transform.position;
        float dist = to.magnitude;
        float closing = dist > 0.01f ? Vector2.Dot(Velocity, to / dist) : 0f;
        if (closing <= 0.5f) return;                               // not coming at her
        float timeToHit = Mathf.Max(0f, dist - _radius - 0.35f) / closing;
        if (timeToHit > GlintLead) return;
        _glinted = true;
        CombatFx fx = CombatFx.Instance;
        if (fx != null) CombatFx.Play(Unblockable ? fx.TelegraphDanger : fx.TelegraphParry, transform.position, false, transform);
        Sfx.Play(Unblockable ? "glint_danger" : "glint_parry", transform.position, 1f, 1f, 0f);
        ParryFeedback.Cue(transform, Vector3.zero, timeToHit, Unblockable);
    }

    // Returns true when the projectile is finished (hit something solid / was parried).
    private bool HandleHit(Collider2D col)
    {
        if (col.gameObject.layer == _groundLayer && !IgnoreGround)
        {
            OnHitGround();
            return true;
        }

        if (Reflected)
        {
            var enemy = col.GetComponent<Enemy>();
            if (enemy != null && !enemy.IsDead)
            {
                OnHitEnemy(enemy);
                Despawn(false);
                return true;
            }
            return false;
        }

        if (col.CompareTag("Player") && col.TryGetComponent(out PlayerController player))
            return TryHitPlayer(player);

        return TryHitOther(col);
    }

    private bool TryHitPlayer(PlayerController player)
    {
        _parryHandled = false;
        var info = new DamageInfo(Damage, transform.position, Knockback)
        {
            Source = Owner,
            Parryable = !Unblockable,
            ParryReceiver = this,   // a parry bounces THIS back, it doesn't stagger the far-away shooter
        };
        if (player.TakeDamage(info))
        {
            OnHitPlayer(player);
            Despawn(false);
            return true;
        }
        return _parryHandled;   // parried: already handled. Otherwise dodged: keep flying.
    }

    // IParryReceiver
    public void OnParried(bool perfect, float postureDamage, Vector2 parrierPosition)
    {
        _parryHandled = true;
        if (perfect) Reflect();
        else Despawn(true);
    }

    // Perfect parry: fly back at whoever threw it. Subclasses can change the path (the net lobs back).
    protected virtual void Reflect()
    {
        Reflected = true;
        Sfx.Play("reflect", transform.position);
        Vector2 target = Owner != null ? (Vector2)Owner.transform.position : (Vector2)transform.position - Velocity;
        Vector2 dir = (target - (Vector2)transform.position).normalized;
        Velocity = dir * Velocity.magnitude * 1.4f;
        Gravity = Vector2.zero;
        _lifeLeft = 2f;
        if (_renderer != null) _renderer.color = new Color(1f, 0.95f, 0.6f);   // gold: "it's yours now"
    }

    public void Tint(Color color)
    {
        if (_renderer != null) _renderer.color = color;
    }

    // ---- overridable reactions ----

    protected virtual void OnHitPlayer(PlayerController player) { }

    protected virtual void OnHitEnemy(Enemy enemy)
    {
        enemy.TakeDamage(new DamageInfo(Damage, transform.position, 4f) { PostureDamage = _reflectPosture });
    }

    // Something that isn't ground, the player or an enemy (e.g. the dragon). Return true if consumed.
    protected virtual bool TryHitOther(Collider2D col) => false;

    protected virtual void OnHitGround() => Despawn(true);

    protected void Despawn(bool poof)
    {
        if (poof) CombatFx.Play(CombatFx.Instance != null ? CombatFx.Instance.Poof : null, transform.position);
        Destroy(gameObject);
    }
}
