using UnityEngine;

// The baby dragon (stage 1: walker). Follows Mira, cheers for her, and can be caught by a trapper's net.
//
//   Follow  - stays a little behind Mira; walks, runs to catch up, teleports (poof) if left far behind
//   Cheer   - happy hop after a perfect parry or a defeated enemy
//   Netted  - caught: struggles on the ground until Mira hits the net
//   Carried - a trapper picked it up and is walking away with it; hitting him makes him drop it
//
// It is NOT an Entity: it has no health and can't be hurt. It moves kinematically (raycasts for
// ground and walls, no physics forces), so it never pushes or blocks anyone. See Docs/Systems/Companion.md.
[RequireComponent(typeof(SpriteAnimator))]
public class DragonCompanion : MonoBehaviour, INettable, IStrikeable
{
    // The dragon in the scene (one at a time). Enemies use it to find their second target.
    public static DragonCompanion Active { get; private set; }

    [Header("Follow")]
    [Tooltip("How far behind Mira it likes to stay.")]
    [SerializeField] private float _followDistance = 1.2f;
    [SerializeField] private float _walkSpeed = 3.5f;
    [Tooltip("Runs instead of walking when further than this from its spot.")]
    [SerializeField] private float _runDistance = 3f;
    [SerializeField] private float _runSpeed = 9f;
    [Tooltip("Close enough: stop and idle.")]
    [SerializeField] private float _arriveTolerance = 0.25f;

    [Header("Catch up")]
    [Tooltip("Further than this from Mira: teleport next to her.")]
    [SerializeField] private float _teleportDistance = 10f;
    [Tooltip("Can't reach Mira (wall, ledge, she's on a higher platform) for this long: teleport.")]
    [SerializeField] private float _stuckTeleportTime = 1.2f;

    [Header("Body")]
    [SerializeField] private LayerMask _groundLayer;
    [Tooltip("Distance from the pivot down to the feet (sprite: 8 px = 0.25).")]
    [SerializeField] private float _footOffset = 0.25f;
    [SerializeField] private float _halfWidth = 0.3f;
    [SerializeField] private float _gravity = 35f;
    [SerializeField] private float _maxFallSpeed = 15f;

    [Header("Growing up (Phase 6)")]
    [Tooltip("Stage 2 hops: can climb steps up to this high (units).")]
    [SerializeField] private float _hopStepHeight = 1.1f;
    [Tooltip("Stage 3 flies: hovers this far above Mira's feet.")]
    [SerializeField] private float _flyHeight = 1.3f;
    [SerializeField] private float _flySpeed = 7f;
    [Tooltip("Glow radius normally / with Candle Light in a dark room.")]
    [SerializeField] private float _glowRadius = 2.6f;
    [SerializeField] private float _candleRadius = 7.5f;

    [Header("Reactions")]
    [SerializeField] private float _cheerCooldown = 0.5f;
    [SerializeField] private float _netOverlayFps = 4f;

    private readonly StateMachine _brain = new StateMachine();
    private FollowState _follow;
    private CheerState _cheer;
    private NettedState _netted;
    private CarriedState _carried;

    private Rigidbody2D _rb;
    private SpriteAnimator _anim;
    private SpriteRenderer _sprite;
    private SpriteRenderer _netOverlay;
    private Transform _player;
    private PlayerController _playerController;
    private Transform _carryPoint;
    private int _baseSortingOrder;
    private float _verticalSpeed;
    private bool _grounded;
    private float _nextCheerTime;
    private float _nextLockedNoticeTime;
    private int _stage = 1;
    private SpriteAnimationSet _babySet;
    private UnityEngine.Rendering.Universal.Light2D _glow;

    public Enemy Carrier { get; private set; }
    public bool IsNetted => _brain.Current == _netted;            // on the ground in a net
    public bool IsCarried => _brain.Current == _carried;
    public bool IsCaptured => IsNetted || IsCarried;
    public bool CanBeNetted => _brain.Current == _follow || _brain.Current == _cheer;
    // Story lock (CompanionDirector): while hunters guard the net, Mira's hits can't cut it.
    public bool NetLocked { get; set; }
    public string CurrentStateName => _brain.Current?.ToString() ?? "-";
    public int Stage => _stage;
    private bool Flying => _stage >= 3 && !IsCaptured;

    private Vector2 Position => _rb != null ? _rb.position : (Vector2)transform.position;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _anim = GetComponent<SpriteAnimator>();
        _sprite = GetComponent<SpriteRenderer>();
        _baseSortingOrder = _sprite.sortingOrder;
        if (_groundLayer.value == 0) _groundLayer = LayerMask.GetMask("Ground");
        AddEmberGlow();
        _babySet = _anim.Set;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            _player = player.transform;
            _playerController = player.GetComponent<PlayerController>();
        }

        _follow = new FollowState(this);
        _cheer = new CheerState(this);
        _netted = new NettedState(this);
        _carried = new CarriedState(this);
        _netOverlay = CreateNetOverlay();
    }

    private void OnEnable()
    {
        Active = this;
        EventBus<ParryEvent>.Subscribe(OnParry);
        EventBus<EnemyDefeatedEvent>.Subscribe(OnEnemyDefeated);
        EventBus<PlayerRespawnedEvent>.Subscribe(OnPlayerRespawned);
        EventBus<DragonEvolvedEvent>.Subscribe(OnEvolved);
        EventBus<RoomEnteredEvent>.Subscribe(OnRoomEntered);
        EventBus<AbilityGrantedEvent>.Subscribe(OnAbilityGranted);
    }

    private void OnDisable()
    {
        if (Active == this) Active = null;
        EventBus<ParryEvent>.Unsubscribe(OnParry);
        EventBus<EnemyDefeatedEvent>.Unsubscribe(OnEnemyDefeated);
        EventBus<PlayerRespawnedEvent>.Unsubscribe(OnPlayerRespawned);
        EventBus<DragonEvolvedEvent>.Unsubscribe(OnEvolved);
        EventBus<RoomEnteredEvent>.Unsubscribe(OnRoomEntered);
        EventBus<AbilityGrantedEvent>.Unsubscribe(OnAbilityGranted);
    }

    private void Start()
    {
        if (_brain.Current == null) _brain.ChangeState(_follow);   // MakeCaptive may have set a state already
        SetStage(Progress.Data.DragonStage, false);
        UpdateGlow();
    }

    // ---------------- growing up (Phase 6) ----------------

    private void OnEvolved(DragonEvolvedEvent e) => SetStage(e.Stage, true);
    private void OnRoomEntered(RoomEnteredEvent e) => UpdateGlow();
    private void OnAbilityGranted(AbilityGrantedEvent e) => UpdateGlow();

    public void SetStage(int stage, bool announce)
    {
        stage = Mathf.Clamp(stage, 1, 3);
        if (stage == _stage && !announce) return;
        _stage = stage;
        ProgressionArt art = ProgressionArt.Instance;
        SpriteAnimationSet set = stage == 3 && art != null && art.DragonFlutter != null ? art.DragonFlutter
                               : stage >= 2 && art != null && art.DragonHop != null ? art.DragonHop : _babySet;
        if (set != null) _anim.SetSet(set);
        if (!announce) return;
        CombatFx fx = CombatFx.Instance;
        CombatFx.Play(fx != null ? fx.Poof : null, transform.position);
        CombatFx.Play(fx != null ? fx.Sparkle : null, transform.position + Vector3.up * 0.6f, false, transform);
        Sfx.Follow("evolve", transform);
        if (_brain.Current == _follow) _brain.ChangeState(_cheer);
    }

    // Brighter in dark rooms once it has Candle Light.
    private void UpdateGlow()
    {
        if (_glow == null) return;
        bool candle = Room.Current != null && Room.Current.IsDark && Progress.Data.HasAbility(Ability.CandleLight);
        _glow.pointLightOuterRadius = candle ? _candleRadius : _glowRadius;
        _glow.intensity = candle ? 1.15f : 0.75f;
    }

    // Shrines, story beats: a happy hop no matter the cooldown.
    public void Celebrate()
    {
        if (_brain.Current == _follow || _brain.Current == _cheer) _brain.ChangeState(_cheer);
    }

    private void Update()
    {
        _brain.Tick(Time.deltaTime);
        if (_netOverlay.enabled)
        {
            Sprite[] frames = CombatFx.Instance != null ? CombatFx.Instance.NetTrap : null;
            if (frames != null && frames.Length > 0)
                _netOverlay.sprite = frames[(int)(Time.time * _netOverlayFps) % frames.Length];
        }
    }

    private void FixedUpdate() => _brain.FixedTick(Time.fixedDeltaTime);

    // ---------------- events ----------------

    private void OnParry(ParryEvent e)
    {
        if (e.Perfect) TryCheer();
    }

    private void OnEnemyDefeated(EnemyDefeatedEvent e) => TryCheer();

    private void OnPlayerRespawned(PlayerRespawnedEvent e)
    {
        // Mira lost: the dragon is back with her (freed if it was caught). The world may already
        // have brought it over (room reload): then don't poof twice.
        if (_brain.Current == _follow && _player != null && Vector2.Distance(_player.position, Position) < 2.5f) return;
        JoinPlayer();
    }

    // Back at Mira's side, following (after a room change, respawn...). Frees it if it was caught.
    public void JoinPlayer()
    {
        NetLocked = false;
        if (IsCaptured) Release(false);
        TeleportToPlayer();
        _brain.ChangeState(_follow);
    }

    // Story (before the rescue): waiting at `position`, caught in the hunters' net.
    public void MakeCaptive(Vector2 position)
    {
        Carrier = null;
        _carryPoint = null;
        _verticalSpeed = 0f;
        _grounded = false;
        if (_rb != null) _rb.position = position;
        transform.position = position;
        _brain.ChangeState(_netted);
    }

    private void TryCheer()
    {
        if (_brain.Current != _follow || Time.time < _nextCheerTime) return;
        _nextCheerTime = Time.time + _cheerCooldown;
        _brain.ChangeState(_cheer);
    }

    // A fire dragon gives off a little warm light (most visible in caves). Created in code: no prefab change.
    private void AddEmberGlow()
    {
        _glow = GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
        if (_glow != null) return;
        var go = new GameObject("Ember Glow");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        var light = go.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
        light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
        light.color = new Color(1f, 0.62f, 0.3f);   // palette EMBER, softened
        light.intensity = 0.75f;
        light.pointLightInnerRadius = 0.2f;
        light.pointLightOuterRadius = 2.6f;
        light.falloffIntensity = 0.7f;
        go.AddComponent<LightFlicker>().Configure(0.12f, 2.2f);
        _glow = light;
    }

    // ---------------- net, capture, rescue ----------------

    // INettable: a trapper's net hit us. Stays caught until Mira frees it (duration ignored).
    public bool TryNet(float duration)
    {
        if (!CanBeNetted) return false;
        _brain.ChangeState(_netted);
        EventBus<DragonCapturedEvent>.Publish(new DragonCapturedEvent { Captured = true, Position = Position });
        return true;
    }

    // A trapper reached the netted dragon and picks it up.
    public bool TryPickUp(Enemy carrier, Transform carryPoint)
    {
        if (!IsNetted || carrier == null || carryPoint == null) return false;
        Carrier = carrier;
        _carryPoint = carryPoint;
        _brain.ChangeState(_carried);
        return true;
    }

    // The carrier was hit/stunned/killed: falls to the ground, still in the net.
    public void Drop(Enemy carrier)
    {
        if (!IsCarried || carrier != Carrier) return;
        Carrier = null;
        _brain.ChangeState(_netted);
    }

    // IStrikeable: Mira's attack hit us. If caught, that cuts the net.
    public void Strike(Entity attacker)
    {
        if (!(attacker is PlayerController) || !IsCaptured) return;
        if (NetLocked)
        {
            if (Time.time >= _nextLockedNoticeTime)
            {
                _nextLockedNoticeTime = Time.time + 3f;
                Notice.Show("The net won't give while the hunters are watching!", NoticeStyle.Alert);
            }
            return;
        }
        Release(true);
        _brain.ChangeState(_cheer);   // "thank you!"
    }

    private void Release(bool announce)
    {
        Carrier = null;
        _carryPoint = null;
        _verticalSpeed = 0f;
        CombatFx.Play(CombatFx.Instance != null ? CombatFx.Instance.Poof : null, transform.position);
        if (announce)
        {
            Sfx.Play("net_cut", transform.position);
            Sfx.UI("freed", 0.8f);
        }
        if (announce)
            EventBus<DragonCapturedEvent>.Publish(new DragonCapturedEvent { Captured = false, Position = Position });
    }

    // ---------------- movement (kinematic) ----------------

    // One physics step: walk horizontally by vx (stopping at walls and ledges) and fall / land.
    // Returns how far it actually moved horizontally.
    private float Step(float vx, float dt)
    {
        Vector2 pos = Position;
        float startX = pos.x;

        if (vx != 0f && _grounded && !Blocked(pos, Mathf.Sign(vx)))
            pos.x += vx * dt;

        // Ground: cast down from a little above the feet. Small steps up are climbed automatically
        // (a hopping stage-2 dragon climbs whole tiles).
        float step = _stage >= 2 ? _hopStepHeight : 0.25f;
        float fall = Mathf.Max(0f, -_verticalSpeed * dt);
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(pos.x, pos.y - _footOffset + step), Vector2.down,
                                             step + fall + 0.02f, _groundLayer);
        if (hit && _verticalSpeed <= 0f)
        {
            pos.y = hit.point.y + _footOffset;
            _verticalSpeed = 0f;
            _grounded = true;
        }
        else
        {
            _grounded = false;
            _verticalSpeed = Mathf.Max(_verticalSpeed - _gravity * dt, -_maxFallSpeed);
            pos.y += _verticalSpeed * dt;
        }

        MoveTo(pos);
        return pos.x - startX;
    }

    // Wall in front, or a drop of more than ~1 unit (a baby dragon doesn't jump down cliffs).
    private bool Blocked(Vector2 pos, float dir)
    {
        if (_stage >= 2)   // hops: walls higher than a step block it, drops don't
        {
            Vector2 high = pos + Vector2.up * (_hopStepHeight - _footOffset + 0.05f);
            return Physics2D.Raycast(high, Vector2.right * dir, _halfWidth + 0.1f, _groundLayer);
        }
        if (Physics2D.Raycast(pos, Vector2.right * dir, _halfWidth + 0.1f, _groundLayer)) return true;
        Vector2 ahead = new Vector2(pos.x + dir * (_halfWidth + 0.1f), pos.y - _footOffset + 0.1f);
        return !Physics2D.Raycast(ahead, Vector2.down, 1.1f, _groundLayer);
    }

    // Stage 3: flies to a spot above and beside Mira, ignoring the ground. Returns distance moved.
    private float Fly(float dt)
    {
        Vector2 pos = Position;
        Vector2 target = new Vector2(FollowTargetX, _player.position.y + _flyHeight + Mathf.Sin(Time.time * 3f) * 0.12f);
        Vector2 next = Vector2.MoveTowards(pos, target, _flySpeed * Mathf.Max(1f, Vector2.Distance(pos, target) * 0.6f) * dt);
        _grounded = false;
        _verticalSpeed = 0f;
        MoveTo(next);
        return next.x - pos.x;
    }

    private void MoveTo(Vector2 pos)
    {
        if (_rb != null) _rb.MovePosition(pos);
        else transform.position = pos;
    }

    private void Face(float dir)
    {
        if (dir != 0f) transform.localScale = new Vector3(Mathf.Sign(dir), 1f, 1f);
    }

    private float PlayerFacing => _player != null ? Mathf.Sign(_player.localScale.x) : 1f;

    // The spot it wants to be at: a little to the side of Mira it's already on. (Using "behind her" made
    // it run through her to the other side every time she turned around mid-fight.) When she walks
    // away, the side it's on IS behind her.
    private float FollowTargetX
    {
        get
        {
            float side = transform.position.x <= _player.position.x ? -1f : 1f;
            return _player.position.x + side * _followDistance;
        }
    }

    // Teleport destination: behind Mira, where she's coming from.
    private float BehindPlayerX => _player.position.x - PlayerFacing * _followDistance;

    private void TeleportToPlayer()
    {
        if (_player == null) return;
        CombatFx fx = CombatFx.Instance;
        CombatFx.Play(fx != null ? fx.Poof : null, transform.position);

        // Land behind Mira if there's floor there, else right at her feet.
        Vector2 target = new Vector2(BehindPlayerX, _player.position.y);
        RaycastHit2D floor = Physics2D.Raycast(target + Vector2.up * 0.5f, Vector2.down, 3f, _groundLayer);
        if (!floor) target.x = _player.position.x;

        _verticalSpeed = 0f;
        _grounded = false;
        if (_rb != null) _rb.position = target;
        transform.position = target;
        Face(PlayerFacing);
        CombatFx.Play(fx != null ? fx.Poof : null, target);
    }

    private SpriteRenderer CreateNetOverlay()
    {
        var go = new GameObject("NetOverlay");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -_footOffset + 0.4f, 0f);
        go.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = _baseSortingOrder + 1;
        sr.enabled = false;
        return sr;
    }

    private void SetCaughtVisuals(bool caught, int sortingOrder)
    {
        _netOverlay.enabled = caught;
        _sprite.sortingOrder = sortingOrder;
        _netOverlay.sortingOrder = sortingOrder + 1;
    }

    // =====================================================================
    // States
    // =====================================================================

    private class FollowState : State<DragonCompanion>
    {
        private float _vx;
        private float _stuckTime;
        private float _lastMoved;

        public FollowState(DragonCompanion owner) : base(owner) { }

        private float _nextChirp;

        public override void Enter()
        {
            _stuckTime = 0f;
            _nextChirp = Time.time + Random.Range(4f, 10f);
            Owner.SetCaughtVisuals(false, Owner._baseSortingOrder);
        }

        public override void Tick(float dt)
        {
            DragonCompanion d = Owner;
            if (d._player == null) return;
            if (Time.time >= _nextChirp)
            {
                _nextChirp = Time.time + Random.Range(8f, 16f);   // happy little noises now and then
                Sfx.Follow("dragon_chirp", d.transform, 0.8f, 1f, 0.08f);
            }
            if (d._playerController != null && d._playerController.IsRespawning)
            {
                _vx = 0f;
                return;
            }

            float dx = d.FollowTargetX - d.transform.position.x;
            float distance = Vector2.Distance(d.transform.position, d._player.position);

            float speed = Mathf.Abs(dx) > d._runDistance ? d._runSpeed
                        : Mathf.Abs(dx) > d._arriveTolerance ? d._walkSpeed : 0f;
            _vx = Mathf.Sign(dx) * speed;

            // Stuck = wants to move but isn't getting anywhere (wall, ledge, Mira on a higher platform).
            bool wantsToMove = Mathf.Abs(dx) > d._arriveTolerance + 1f;
            bool notMoving = Mathf.Abs(_lastMoved) < 0.001f;
            bool farAbove = d._player.position.y - d.transform.position.y > 1.5f;
            _stuckTime = (wantsToMove && notMoving) || farAbove ? _stuckTime + dt : 0f;

            if (d.Flying)
            {
                if (distance > d._teleportDistance * 1.5f) d.TeleportToPlayer();
                d.Face(Mathf.Abs(dx) > 0.3f ? dx : d._player.position.x - d.transform.position.x);
                d._anim.Play(Mathf.Abs(dx) > d._arriveTolerance + 0.5f ? "walk" : "idle");
                return;
            }

            bool playerOnGround = d._playerController == null || d._playerController.IsGrounded;
            if (playerOnGround && (distance > d._teleportDistance || _stuckTime > d._stuckTeleportTime))
            {
                d.TeleportToPlayer();
                _stuckTime = 0f;
                return;
            }

            if (speed > 0f) d.Face(_vx);
            else d.Face(d._player.position.x - d.transform.position.x);   // idle: look at Mira
            d._anim.Play(speed == 0f || !d._grounded ? "idle" : speed >= d._runSpeed ? "run" : "walk");
        }

        public override void FixedTick(float dt) => _lastMoved = Owner.Flying ? Owner.Fly(dt) : Owner.Step(_vx, dt);
    }

    private class CheerState : State<DragonCompanion>
    {
        public CheerState(DragonCompanion owner) : base(owner) { }

        public override void Enter()
        {
            Owner.SetCaughtVisuals(false, Owner._baseSortingOrder);
            Owner._anim.Play("cheer", true);
            Sfx.Follow("dragon_cheer", Owner.transform);
            CombatFx fx = CombatFx.Instance;
            CombatFx.Play(fx != null ? fx.Sparkle : null, Owner.transform.position + Vector3.up * 0.55f, false, Owner.transform);
        }

        public override void Tick(float dt)
        {
            if (Owner._anim.IsFinished) Owner._brain.ChangeState(Owner._follow);
        }

        public override void FixedTick(float dt)
        {
            if (Owner.Flying) Owner.Fly(dt);
            else Owner.Step(0f, dt);
        }
    }

    private class NettedState : State<DragonCompanion>
    {
        private float _nextCry;

        public NettedState(DragonCompanion owner) : base(owner) { }

        public override void Enter()
        {
            Owner.SetCaughtVisuals(true, Owner._baseSortingOrder);
            Owner._anim.Play("struggle");
            _nextCry = Time.time + 0.5f;
        }

        // Crying for help on repeat: positional, so Mira can find the dragon by ear.
        public override void Tick(float dt)
        {
            if (Time.time < _nextCry) return;
            _nextCry = Time.time + Random.Range(2.5f, 4.5f);
            Sfx.Follow("dragon_cry", Owner.transform, 0.9f);
        }

        public override void FixedTick(float dt) => Owner.Step(0f, dt);   // falls if dropped mid-air
    }

    private class CarriedState : State<DragonCompanion>
    {
        public CarriedState(DragonCompanion owner) : base(owner) { }

        public override void Enter()
        {
            // Slung over the hunter's back shoulder: drawn BEHIND him.
            var carrierSprite = Owner.Carrier.GetComponent<SpriteRenderer>();
            int order = carrierSprite != null ? carrierSprite.sortingOrder - 1 : Owner._baseSortingOrder;
            Owner.SetCaughtVisuals(true, order);
            Owner._anim.Play("struggle");
        }

        public override void Tick(float dt)
        {
            // Carrier destroyed without dropping us (shouldn't happen, but never get stuck): fall.
            if (Owner.Carrier == null || Owner._carryPoint == null)
            {
                Owner.Carrier = null;
                Owner._brain.ChangeState(Owner._netted);
            }
        }

        public override void FixedTick(float dt)
        {
            if (Owner._carryPoint == null) return;
            Owner.MoveTo(Owner._carryPoint.position);
            Owner._verticalSpeed = 0f;
            Owner.Face(Mathf.Sign(Owner.Carrier.transform.localScale.x));
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, _teleportDistance);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.down * _footOffset);
    }
}
