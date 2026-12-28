using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Phase 10: the glowing scale in the hut (layout 'm'). It only appears after the ending (flag memento).
// UP / Interact once: "break it?"; again within a few seconds: the scale shatters and New Game+ begins
// (NewGamePlusRules.Next replaces the save, then the game reloads through the title, which continues the slot).
public class Memento : MonoBehaviour
{
    [SerializeField] private Sprite[] _frames;
    [SerializeField] private SpriteRenderer _prompt;
    [SerializeField] private Sprite[] _promptFrames;
    [SerializeField] private float _range = 1.2f;
    [SerializeField] private float _confirmTime = 4f;

    private SpriteRenderer _renderer;
    private PlayerController _player;
    private float _confirmUntil = -1f;
    private bool _breaking;

    public void Configure(Sprite[] frames, SpriteRenderer prompt, Sprite[] promptFrames)
    {
        _frames = frames;
        _prompt = prompt;
        _promptFrames = promptFrames;
    }

    private void Start()
    {
        _renderer = GetComponent<SpriteRenderer>();
        _player = FindFirstObjectByType<PlayerController>();
        gameObject.SetActive(NewGamePlusRules.CanBegin(Progress.Data));
        if (_prompt != null) _prompt.enabled = false;
    }

    private void Update()
    {
        if (_renderer != null && _frames != null && _frames.Length > 0)
            _renderer.sprite = _frames[(int)(Time.time * 4f) % _frames.Length];
        if (_breaking) return;

        WorldManager world = WorldManager.Instance;
        bool near = _player != null && (world == null || !world.IsBusy) && _player.CanInteract
                    && Mathf.Abs(_player.transform.position.x - transform.position.x) <= _range
                    && Mathf.Abs(_player.transform.position.y - transform.position.y) <= 1.2f;
        if (_prompt != null)
        {
            _prompt.enabled = near;
            if (near && _promptFrames != null && _promptFrames.Length > 0)
                _prompt.sprite = _promptFrames[(int)(Time.unscaledTime * 3f) % _promptFrames.Length];
        }
        if (!near || !_player.ConsumeInteract()) return;

        if (Time.time > _confirmUntil)
        {
            _confirmUntil = Time.time + _confirmTime;
            Sfx.UI("menu_move");
            Notice.Show("The scale is warm. Break it, and walk the long way home again?  (press again: New Game+)", NoticeStyle.Story, _confirmTime);
            return;
        }
        StartCoroutine(Break());
    }

    private IEnumerator Break()
    {
        _breaking = true;
        if (_prompt != null) _prompt.enabled = false;
        _player.SetControlLocked(true);
        Sfx.UI("gate_open", 0.7f, 1.4f);
        CameraShake.Shake(0.6f, 0.25f);
        Light2D light = GetComponentInChildren<Light2D>();
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.2f)
        {
            if (light != null) light.intensity = Mathf.Lerp(1f, 6f, t);
            transform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(t * 40f) * t);
            yield return null;
        }
        PlayerFx.DeathBurst(transform.position);
        if (_renderer != null) _renderer.enabled = false;
        yield return new WaitForSecondsRealtime(1f);

        GameSession.Instance?.BeginNewGamePlus();
        TitleScreen.AutoContinue = true;
        PauseMenu.QuitToTitle();
    }
}
