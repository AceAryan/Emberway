using UnityEngine;

// Plays a sprite sequence once at a position, then destroys itself. No Animator needed.
// Uses unscaled time so effects keep playing during hit-stop (that's when they matter most).
public class OneShotEffect : MonoBehaviour
{
    private Sprite[] _frames;
    private float _fps;
    private float _time;
    private SpriteRenderer _renderer;

    // flipX: mirror the sprite (effects drawn facing right, e.g. the blast cone).
    // follow: parent to this transform so the effect moves with it (telegraph glint over a walking enemy).
    public static OneShotEffect Spawn(Sprite[] frames, Vector3 position, float fps = 20f, int sortingOrder = 40,
                                      bool flipX = false, Transform follow = null)
    {
        if (frames == null || frames.Length == 0) return null;

        var go = new GameObject("FX " + frames[0].name);
        go.transform.position = position;
        if (follow != null) go.transform.SetParent(follow, true);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingOrder = sortingOrder;
        sr.flipX = flipX;

        var fx = go.AddComponent<OneShotEffect>();
        fx._frames = frames;
        fx._fps = Mathf.Max(1f, fps);
        fx._renderer = sr;
        return fx;
    }

    private void Update()
    {
        _time += Time.unscaledDeltaTime;
        int frame = (int)(_time * _fps);
        if (frame >= _frames.Length)
        {
            Destroy(gameObject);
            return;
        }
        _renderer.sprite = _frames[frame];
    }
}
