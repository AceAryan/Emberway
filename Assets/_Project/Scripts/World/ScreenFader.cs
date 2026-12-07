using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Full-screen black overlay for room transitions. Creates its own canvas (no setup needed).
// Uses UNSCALED time, so it works during hit-stop and pause.
public class ScreenFader : MonoBehaviour
{
    private Image _image;

    public float Alpha => _image != null ? _image.color.a : 0f;

    public static ScreenFader Create(Transform parent)
    {
        var go = new GameObject("ScreenFader");
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;                       // above the HUD
        var imageGo = new GameObject("Black");
        imageGo.transform.SetParent(go.transform, false);
        var rt = imageGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var fader = go.AddComponent<ScreenFader>();
        fader._image = imageGo.AddComponent<Image>();
        fader._image.raycastTarget = false;
        fader.SetAlpha(0f);
        return fader;
    }

    public void SetAlpha(float a)
    {
        Color c = Color.black;
        c.a = Mathf.Clamp01(a);
        _image.color = c;
        _image.enabled = c.a > 0f;
    }

    public IEnumerator FadeTo(float target, float duration)
    {
        float start = Alpha;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            SetAlpha(Mathf.Lerp(start, target, t / duration));
            yield return null;
        }
        SetAlpha(target);
    }
}
