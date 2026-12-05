using UnityEngine;

// Ember meter pips under the hearts: filled by perfect parries, spent on dragon abilities later (Phase 6).
// Listens to EmberChangedEvent only.
[RequireComponent(typeof(RectTransform))]
public class EmberHUD : MonoBehaviour
{
    [SerializeField] private Sprite _fullPip;
    [SerializeField] private Sprite _emptyPip;
    [Tooltip("Pip art is 9x11 px; 18 canvas units = 2x pixels on the 640x360 canvas.")]
    [SerializeField] private float _pipWidth = 18f;
    [SerializeField] private float _spacing = 2f;
    [SerializeField] private float _gainPopScale = 1.6f;
    [SerializeField] private float _popTime = 0.25f;

    private IconRow _row;
    private int _shown = -1;

    private void Awake()
    {
        _row = new IconRow((RectTransform)transform, "Ember", _pipWidth, _pipWidth * 11f / 9f, _spacing);
    }

    private void OnEnable() => EventBus<EmberChangedEvent>.Subscribe(OnEmberChanged);
    private void OnDisable() => EventBus<EmberChangedEvent>.Unsubscribe(OnEmberChanged);

    private void OnEmberChanged(EmberChangedEvent e)
    {
        _row.EnsureCount(e.Max);
        for (int i = 0; i < e.Max; i++)
        {
            bool full = i < e.Current;
            _row.SetSprite(i, full ? _fullPip : _emptyPip);
            if (full && _shown >= 0 && i >= _shown) _row.Pop(i, _popTime);   // newly gained pip
        }
        _shown = e.Current;
    }

    private void Update() => _row.Tick(Time.unscaledDeltaTime, _gainPopScale, _popTime);
}
