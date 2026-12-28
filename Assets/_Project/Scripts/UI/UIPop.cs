using UnityEngine;

// 5.6 Polish: a panel settles in when it opens (scale 0.94 -> 1 with a soft overshoot, alpha 0 -> 1), unscaled time.
[RequireComponent(typeof(RectTransform))]
public class UIPop : MonoBehaviour
{
    private CanvasGroup _group;
    private float _time = 0.16f, _t = 1f;

    public void Play(float time)
    {
        _group = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        _time = Mathf.Max(0.01f, time);
        _t = 0f;
        Apply();
    }

    private void OnEnable()
    {
        if (_group != null) Play(_time);   // re-opened: play again
    }

    private void Update()
    {
        if (_t >= 1f) return;
        _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / _time);
        Apply();
    }

    private void Apply()
    {
        float k = _t;
        float ease = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f);   // easeOutBack
        transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.94f, 1f, ease);
        if (_group != null) _group.alpha = Mathf.Clamp01(k * 1.6f);
    }
}
