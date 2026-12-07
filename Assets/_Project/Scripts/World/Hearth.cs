using UnityEngine;
using UnityEngine.Rendering.Universal;

// Ember hearth: Emberway's save point. Stand next to it and press UP (or Interact) to rest:
// Mira lights it, heals, the game saves, the room's enemies come back, and she respawns here.
[RequireComponent(typeof(SpriteAnimator))]
public class Hearth : MonoBehaviour
{
    [Tooltip("Unique in the whole world: saves remember hearths by id.")]
    [SerializeField] private string _hearthId = "hearth";
    [SerializeField] private float _range = 1.3f;
    [Tooltip("Where Mira stands when resting / respawning (relative to the hearth).")]
    [SerializeField] private Vector2 _restOffset = new Vector2(-1f, 0f);
    [SerializeField] private SpriteRenderer _prompt;
    [SerializeField] private Sprite[] _promptFrames;
    [Tooltip("Warm light + rising embers, on only while the hearth is lit.")]
    [SerializeField] private Light2D _glow;
    [SerializeField] private ParticleSystem _embers;

    private SpriteAnimator _anim;
    private PlayerController _player;
    private bool _lit;

    public string HearthId => _hearthId;
    public bool IsLit => _lit;
    public Vector2 RestPoint => (Vector2)transform.position + _restOffset;
    public float RestFacing => _restOffset.x <= 0f ? 1f : -1f;   // facing the fire

    public void Configure(string hearthId, SpriteRenderer prompt, Sprite[] promptFrames, Vector2 restOffset)
    {
        _hearthId = hearthId;
        _prompt = prompt;
        _promptFrames = promptFrames;
        _restOffset = restOffset;
    }

    public void SetEffects(Light2D glow, ParticleSystem embers)
    {
        _glow = glow;
        _embers = embers;
    }

    private void Awake() => _anim = GetComponent<SpriteAnimator>();

    private void ShowFire(bool lit)
    {
        if (_glow != null) _glow.enabled = lit;
        if (_embers == null) return;
        if (lit) _embers.Play();
        else _embers.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void Start()
    {
        _player = FindFirstObjectByType<PlayerController>();
        _lit = GameSession.Instance != null && GameSession.Instance.Data.IsHearthLit(_hearthId);
        _anim.Play(_lit ? "lit" : "unlit");
        ShowFire(_lit);
        if (_prompt != null) _prompt.enabled = false;
        if (_lit) SoundEmitter.Attach(gameObject, "hearth_loop", 0.9f);
    }

    private void Update()
    {
        WorldManager world = WorldManager.Instance;
        bool near = _player != null && world != null && !world.IsBusy && _player.CanInteract
                    && Mathf.Abs(_player.transform.position.x - transform.position.x) <= _range
                    && Mathf.Abs(_player.transform.position.y - transform.position.y) <= 1f;

        if (_prompt != null)
        {
            _prompt.enabled = near;
            if (near && _promptFrames != null && _promptFrames.Length > 0)
                _prompt.sprite = _promptFrames[(int)(Time.unscaledTime * 3f) % _promptFrames.Length];
        }
        if (near && _player.ConsumeInteract())
            world.RestAt(this);
    }

    public void Light()
    {
        if (_lit) return;
        _lit = true;
        _anim.Play("lit");
        ShowFire(true);
        Sfx.Play("hearth_ignite", transform.position);
        SoundEmitter.Attach(gameObject, "hearth_loop", 0.9f);
        CombatFx fx = CombatFx.Instance;
        CombatFx.Play(fx != null ? fx.Sparkle : null, transform.position + Vector3.up * 0.4f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
        Gizmos.DrawWireCube(transform.position, new Vector3(_range * 2f, 2f, 0f));
        Gizmos.DrawWireSphere(RestPoint, 0.2f);
    }
}
