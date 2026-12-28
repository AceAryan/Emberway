using UnityEngine;

// Plays clips from a SpriteAnimationSet on this object's SpriteRenderer. Code calls Play("walk").
// Uses SCALED time: animations freeze during hit-stop and pause, like the rest of the world.
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimator : MonoBehaviour
{
    [SerializeField] private SpriteAnimationSet _set;
    [SerializeField] private string _defaultClip = "idle";

    private SpriteRenderer _renderer;
    private SpriteAnimationSet.Clip _clip;
    private float _time;

    public string CurrentClip => _clip != null ? _clip.Name : null;
    public bool IsFinished => _clip == null || SpriteAnimationClock.IsFinished(_time, _clip.Fps, _clip.Frames.Length, _clip.Loop);
    public SpriteAnimationSet Set => _set;

    private void Awake()
    {
        _renderer = GetComponent<SpriteRenderer>();
        if (_clip == null) Play(_defaultClip);
    }

    // Swap to another set (the dragon growing up). Keeps playing the same clip name if the new set has it.
    public void SetSet(SpriteAnimationSet set)
    {
        if (set == null || set == _set) return;
        string current = CurrentClip;
        _set = set;
        _clip = null;
        Play(current ?? _defaultClip, true);
    }

    public bool Has(string clipName) => _set != null && _set.Find(clipName) != null;

    // Same clip again = keep playing (no restart) unless restart is true. Unknown names are ignored.
    public void Play(string clipName, bool restart = false)
    {
        if (_set == null || string.IsNullOrEmpty(clipName)) return;
        if (!restart && _clip != null && _clip.Name == clipName) return;
        SpriteAnimationSet.Clip clip = _set.Find(clipName);
        if (clip == null || clip.Frames == null || clip.Frames.Length == 0) return;
        _clip = clip;
        _time = 0f;
        Apply();
    }

    private void Update()
    {
        if (_clip == null) return;
        _time += Time.deltaTime;
        Apply();
    }

    private void Apply()
    {
        if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
        _renderer.sprite = _clip.Frames[SpriteAnimationClock.FrameIndex(_time, _clip.Fps, _clip.Frames.Length, _clip.Loop)];
    }
}
