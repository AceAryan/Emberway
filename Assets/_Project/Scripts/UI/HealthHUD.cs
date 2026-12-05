using UnityEngine;

// Shows the player's health as hearts (one per max HP), top-left of the screen.
//   full heart        = health
//   ember-outlined    = recoverable (lost to an imperfect parry; land hits to win it back)
//   empty heart       = lost
// Listens to PlayerHealthChangedEvent, so it never references the player directly.
[RequireComponent(typeof(RectTransform))]
public class HealthHUD : MonoBehaviour
{
    [SerializeField] private Sprite _fullHeart;
    [SerializeField] private Sprite _emptyHeart;
    [SerializeField] private Sprite _recoverableHeart;
    [Tooltip("Heart size in canvas units. Canvas reference is 640x360 and the art is 13x12 px, so 26 = 2x pixels.")]
    [SerializeField] private float _heartSize = 26f;
    [SerializeField] private float _spacing = 3f;
    [Tooltip("A heart that is lost or regained briefly pops to this scale.")]
    [SerializeField] private float _lostPopScale = 1.5f;
    [SerializeField] private float _lostPopTime = 0.2f;

    private IconRow _row;
    private int _shownCurrent = -1;

    private void Awake()
    {
        _row = new IconRow((RectTransform)transform, "Heart", _heartSize, _heartSize * 12f / 13f, _spacing);
    }

    private void OnEnable() => EventBus<PlayerHealthChangedEvent>.Subscribe(OnHealthChanged);
    private void OnDisable() => EventBus<PlayerHealthChangedEvent>.Unsubscribe(OnHealthChanged);

    private void OnHealthChanged(PlayerHealthChangedEvent e)
    {
        _row.EnsureCount(e.Max);

        for (int i = 0; i < e.Max; i++)
        {
            bool full = i < e.Current;
            bool recoverable = !full && i < e.Current + e.Recoverable && _recoverableHeart != null;
            _row.SetSprite(i, full ? _fullHeart : recoverable ? _recoverableHeart : _emptyHeart);

            bool changed = _shownCurrent >= 0 && full != (i < _shownCurrent);   // lost or regained just now
            if (changed) _row.Pop(i, _lostPopTime);
        }
        _shownCurrent = e.Current;
    }

    private void Update() => _row.Tick(Time.unscaledDeltaTime, _lostPopScale, _lostPopTime);
}
