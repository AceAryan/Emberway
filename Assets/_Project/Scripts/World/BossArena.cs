using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A boss room (Phase 7, layout "boss: <id>"). Holds the fighters (one Boss, or a group such as the
// hunters), starts the fight when Mira walks in, seals the doors, drives the BossHUD, and pays out
// when every fighter is down: flag saved, sparks, dragon evolution, new ability (BossCatalog).
// Dying reloads the hearth room, which resets the fight. See Docs/Systems/Bosses.md.
public class BossArena : MonoBehaviour
{
    [SerializeField] private string _bossId;
    [SerializeField] private List<Enemy> _fighters = new List<Enemy>();
    [Tooltip("World-space box the fighters stay in (their territory).")]
    [SerializeField] private Rect _bounds;
    [Tooltip("Group fights: health / posture multipliers for every fighter.")]
    [SerializeField] private float _healthMultiplier = 1f;
    [SerializeField] private float _postureMultiplier = 1f;
    [Tooltip("The fight starts once Mira is this far from every door.")]
    [SerializeField] private float _wakeDistance = 4f;

    public static BossArena Active { get; private set; }

    public string BossId => _bossId;
    public BossDef Def { get; private set; }
    public bool Engaged { get; private set; }
    public bool Defeated { get; private set; }
    public IReadOnlyList<Enemy> Fighters => _fighters;

    private readonly List<ArenaSeal> _seals = new List<ArenaSeal>();
    private int _totalMax;
    private Transform _player;
    private RoomDoor[] _doors = new RoomDoor[0];

    public void Configure(string bossId, Rect bounds, List<Enemy> fighters, float healthMultiplier, float postureMultiplier)
    {
        _bossId = bossId;
        _bounds = bounds;
        _fighters = fighters;
        _healthMultiplier = healthMultiplier;
        _postureMultiplier = postureMultiplier;
    }

    public bool Contains(Vector2 p) => _bounds.Contains(p);
    public Rect Bounds => _bounds;

    // Combined health of the fighters still standing, 0..1 (for the boss bar).
    public float HealthFraction
    {
        get
        {
            if (_totalMax <= 0) return 0f;
            int sum = 0;
            foreach (Enemy e in _fighters) if (e != null && !e.IsDead) sum += e.CurrentHealth;
            return Mathf.Clamp01((float)sum / _totalMax);
        }
    }

    // The fighter whose posture the HUD shows (single bosses; groups show none).
    public Enemy Main => _fighters.Count == 1 ? _fighters[0] : null;

    private void Awake()
    {
        Active = this;
        Def = BossCatalog.Find(_bossId);
        if (Def == null) Debug.LogError($"[BossArena] unknown boss id '{_bossId}'");
    }

    private void Start()
    {
        _fighters.RemoveAll(f => f == null);
        if (Progress.HasFlag(WorldFlags.BossDefeated(_bossId)))
        {
            Defeated = true;
            foreach (Enemy f in _fighters) Destroy(f.gameObject);
            _fighters.Clear();
            return;
        }
        foreach (Enemy f in _fighters)
        {
            f.JoinArena(this, _healthMultiplier, _postureMultiplier);
            _totalMax += f.MaxHealth;
        }
    }

    private void OnEnable() => EventBus<EnemyDefeatedEvent>.Subscribe(OnEnemyDefeated);

    private void OnDisable()
    {
        EventBus<EnemyDefeatedEvent>.Unsubscribe(OnEnemyDefeated);
        if (Engaged && !Defeated) RoomDoor.Sealed = false;   // room unloaded mid-fight (death)
    }

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }

    private void Update()
    {
        if (Engaged || Defeated || _fighters.Count == 0) return;
        // cached once: searching the scene every frame adds up (Phase 10 performance pass)
        if (_player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            _player = p.transform;
            _doors = FindObjectsByType<RoomDoor>(FindObjectsSortMode.None);
        }
        if (!Contains(_player.position)) return;
        foreach (RoomDoor door in _doors)
            if (door != null && Vector2.Distance(door.SpawnPoint, _player.position) < _wakeDistance) return;
        Engage();
    }

    private void Engage()
    {
        Engaged = true;
        RoomDoor.Sealed = true;
        foreach (RoomDoor door in FindObjectsByType<RoomDoor>(FindObjectsSortMode.None))
            _seals.Add(ArenaSeal.Create(door));
        Sfx.UI("boss_intro");
        EventBus<BossEngagedEvent>.Publish(new BossEngagedEvent { BossId = _bossId });
        StartCoroutine(Intro());
    }

    // Phase 9: a few words first (Resources/Dialogue/boss_<id>, once per save), then the title card.
    private IEnumerator Intro()
    {
        string talk = "boss_" + _bossId;
        if (DialogueBox.Exists(talk) && !Progress.HasFlag("talk_" + talk))
        {
            yield return new WaitForSecondsRealtime(0.6f);
            Progress.SetFlag("talk_" + talk);
            yield return DialogueBox.PlayAndWait(talk);
        }
        BossHUD.Show(this);
    }

    private void OnEnemyDefeated(EnemyDefeatedEvent e)
    {
        if (!Engaged || Defeated || !_fighters.Contains(e.Enemy)) return;
        bool anyLeft = false;
        foreach (Enemy f in _fighters) if (f != null && f != e.Enemy && !f.IsDead) anyLeft = true;
        if (!anyLeft) StartCoroutine(Victory(e.Position));
    }

    private IEnumerator Victory(Vector2 where)
    {
        Defeated = true;
        // A slow-motion beat on the last blow.
        Time.timeScale = 0.25f;
        CameraShake.Shake(0.8f, 0.35f);
        Sfx.UI("boss_defeated");
        yield return new WaitForSecondsRealtime(1.2f);
        if (Time.timeScale > 0f) Time.timeScale = 1f;

        BossHUD.Defeated();
        Progress.SetFlag(WorldFlags.BossDefeated(_bossId));
        RoomDoor.Sealed = false;
        foreach (ArenaSeal s in _seals) if (s != null) s.Open();
        _seals.Clear();
        EventBus<BossDefeatedEvent>.Publish(new BossDefeatedEvent { BossId = _bossId });

        if (Def != null)
        {
            if (Def.Sparks > 0) SparkPickup.Burst(where, Def.Sparks);
            yield return new WaitForSecondsRealtime(1.5f);
            if (DialogueBox.Exists("won_" + _bossId)) yield return DialogueBox.PlayAndWait("won_" + _bossId);
            Notice.Show(Def.VictoryLine, NoticeStyle.Story, 5f);
            yield return new WaitForSecondsRealtime(1f);
            if (Def.EvolvesDragonTo > 0) Progress.Evolve(Def.EvolvesDragonTo);
            if (Def.Grants.HasValue)
            {
                yield return new WaitForSecondsRealtime(2f);
                Progress.Grant(Def.Grants.Value);
            }
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.6f);
        Gizmos.DrawWireCube(_bounds.center, _bounds.size);
    }
}
