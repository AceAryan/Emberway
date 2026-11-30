using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Shows the player's health as hearts (one per max HP), top-left of the screen.
// Listens to PlayerHealthChangedEvent, so it never references the player directly.
[RequireComponent(typeof(RectTransform))]
public class HealthHUD : MonoBehaviour
{
    [SerializeField] private Sprite _fullHeart;
    [SerializeField] private Sprite _emptyHeart;
    [Tooltip("Heart size in canvas units. Canvas reference is 640x360 and the art is 13x12 px, so 26 = 2x pixels.")]
    [SerializeField] private float _heartSize = 26f;
    [SerializeField] private float _spacing = 3f;
    [Tooltip("A heart that is lost briefly pops to this scale.")]
    [SerializeField] private float _lostPopScale = 1.5f;
    [SerializeField] private float _lostPopTime = 0.2f;

    private readonly List<Image> _hearts = new List<Image>();
    private readonly List<float> _popTimers = new List<float>();
    private int _shownCurrent = -1;

    private void OnEnable() => EventBus<PlayerHealthChangedEvent>.Subscribe(OnHealthChanged);
    private void OnDisable() => EventBus<PlayerHealthChangedEvent>.Unsubscribe(OnHealthChanged);

    private void OnHealthChanged(PlayerHealthChangedEvent e)
    {
        EnsureHeartCount(e.Max);

        for (int i = 0; i < _hearts.Count; i++)
        {
            bool full = i < e.Current;
            // Pop the hearts that were just lost (were full, now empty).
            if (!full && _shownCurrent > i)
                _popTimers[i] = _lostPopTime;
            _hearts[i].sprite = full ? _fullHeart : _emptyHeart;
            _hearts[i].enabled = i < e.Max;
        }
        _shownCurrent = e.Current;
    }

    private void Update()
    {
        for (int i = 0; i < _hearts.Count; i++)
        {
            if (_popTimers[i] <= 0f) continue;
            _popTimers[i] -= Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_popTimers[i] / _lostPopTime);           // 1 -> 0
            _hearts[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, _lostPopScale, t);
        }
    }

    // Creates heart Images as children, laid out left to right from this object's top-left corner.
    private void EnsureHeartCount(int count)
    {
        while (_hearts.Count < count)
        {
            int i = _hearts.Count;
            var go = new GameObject($"Heart {i + 1}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(_heartSize, _heartSize * 12f / 13f);
            rt.anchoredPosition = new Vector2(_heartSize * 0.5f + i * (_heartSize + _spacing), -_heartSize * 0.5f);

            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            _hearts.Add(img);
            _popTimers.Add(0f);
        }
    }
}
