using UnityEngine;

// An ember shrine (Phase 6): an old stone pedestal holding a floating ember. When Mira brings the dragon
// close, it eats the ember and learns an ability (e.g. Candle Light). Optionally only once a flag is set.
[RequireComponent(typeof(SpriteRenderer))]
public class EmberShrine : MonoBehaviour
{
    [SerializeField] private string _ability = AbilityIds.CandleLight;
    [SerializeField] private float _range = 1.6f;

    private SpriteRenderer _sr;
    private Sprite[] _lit, _spent;
    private Transform _player;
    private UnityEngine.Rendering.Universal.Light2D _light;
    private bool _used;
    private float _t;

    public void Configure(string ability) => _ability = ability;

    private void Start()
    {
        _sr = GetComponent<SpriteRenderer>();
        ProgressionArt art = ProgressionArt.Instance;
        _lit = art != null ? art.Shrine : null;
        _spent = art != null ? art.ShrineSpent : null;
        var p = GameObject.FindGameObjectWithTag("Player");
        _player = p != null ? p.transform : null;
        _used = !AbilityIds.TryParse(_ability, out Ability a) || Progress.Data.HasAbility(a);
        if (!_used)
        {
            _light = gameObject.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            _light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            _light.color = new Color(1f, 0.62f, 0.3f);
            _light.intensity = 1.2f;
            _light.pointLightOuterRadius = 4.5f;
            gameObject.AddComponent<LightFlicker>().Configure(0.15f, 3f);
            SoundEmitter.Attach(gameObject, "hearth_loop", 0.6f);
        }
        ShowFrame();
    }

    private void ShowFrame()
    {
        Sprite[] frames = _used ? _spent : _lit;
        if (frames != null && frames.Length > 0) _sr.sprite = frames[SpriteAnimationClock.FrameIndex(_t, 6f, frames.Length, true)];
    }

    private void Update()
    {
        _t += Time.deltaTime;
        ShowFrame();
        if (_used || _player == null || Vector2.Distance(_player.position, transform.position) > _range) return;
        if (!AbilityIds.TryParse(_ability, out Ability ability)) return;
        DragonCompanion dragon = DragonCompanion.Active;
        if (dragon == null || dragon.IsCaptured) return;   // the dragon has to be with her

        _used = true;
        if (_light != null) _light.enabled = false;
        var emitter = GetComponent<AudioSource>();
        if (emitter != null) emitter.Stop();
        CombatFx fx = CombatFx.Instance;
        CombatFx.Play(fx != null ? fx.Sparkle : null, transform.position + Vector3.up * 0.7f);
        dragon.Celebrate();
        Progress.Grant(ability);
    }
}
