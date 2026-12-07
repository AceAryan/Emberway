using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Screen-space messages (Notice.Show). Builds its own canvas the first time it's needed and survives scene
// loads. One notice per style can be on screen at a time; more of the same style wait in a queue.
// Runs on UNSCALED time so hit-stop and pause don't freeze text mid-fade.
public class NoticeHUD : MonoBehaviour
{
    private const float FadeIn = 0.25f, FadeOut = 0.45f, MaxWidth = 1000f;

    private static NoticeHUD _instance;

    private class Slot
    {
        public RectTransform Root;
        public CanvasGroup Group;
        public Text Title, Body;
        public Image Frame;
        public readonly Queue<NoticeEvent> Queue = new Queue<NoticeEvent>();
        public string Showing;
        public Coroutine Routine;
    }

    private readonly Dictionary<NoticeStyle, Slot> _slots = new Dictionary<NoticeStyle, Slot>();
    private Font _font;

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("NoticeHUD");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<NoticeHUD>();
    }

    private void Awake()
    {
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;   // above the HUD, below the ScreenFader (1000) and cutscenes
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        _slots[NoticeStyle.Tutorial] = BuildSlot("Tutorial", new Vector2(0.5f, 0.12f), 34, FontStyle.Normal, true, null);
        _slots[NoticeStyle.Story] = BuildSlot("Story", new Vector2(0.5f, 0.74f), 42, FontStyle.Italic, false, null);
        _slots[NoticeStyle.Hint] = BuildSlot("Hint", new Vector2(0.5f, 0.86f), 32, FontStyle.Normal, true, "HINT");
        _slots[NoticeStyle.Alert] = BuildSlot("Alert", new Vector2(0.5f, 0.6f), 40, FontStyle.Bold, false, null);
    }

    private void OnEnable() => EventBus<NoticeEvent>.Subscribe(OnNotice);
    private void OnDisable() => EventBus<NoticeEvent>.Unsubscribe(OnNotice);
    private void OnDestroy() { if (_instance == this) _instance = null; }

    private void OnNotice(NoticeEvent e)
    {
        Slot slot = _slots[e.Style];
        if (slot.Showing == e.Text) return;                                     // already on screen
        foreach (NoticeEvent q in slot.Queue) if (q.Text == e.Text) return;     // already waiting
        // Alerts and hints are about NOW: replace instead of queueing.
        if (e.Style == NoticeStyle.Alert || e.Style == NoticeStyle.Hint) slot.Queue.Clear();
        slot.Queue.Enqueue(e);
        if (slot.Routine == null) slot.Routine = StartCoroutine(Run(slot));
        else if (e.Style == NoticeStyle.Alert || e.Style == NoticeStyle.Hint)
        {
            StopCoroutine(slot.Routine);
            slot.Routine = StartCoroutine(Run(slot));
        }
    }

    private IEnumerator Run(Slot slot)
    {
        while (slot.Queue.Count > 0)
        {
            NoticeEvent e = slot.Queue.Dequeue();
            slot.Showing = e.Text;
            Layout(slot, e.Text);
            PlayChime(e.Style);
            float start = slot.Group.alpha;
            for (float t = 0f; t < FadeIn; t += Time.unscaledDeltaTime)
            {
                slot.Group.alpha = Mathf.Lerp(start, 1f, t / FadeIn);
                slot.Root.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, t / FadeIn);
                yield return null;
            }
            slot.Group.alpha = 1f;
            slot.Root.localScale = Vector3.one;
            for (float t = 0f; t < e.Duration && !(slot.Queue.Count > 0 && t > 1.2f); t += Time.unscaledDeltaTime)
                yield return null;   // a queued notice cuts this one short (but not before it was readable)
            for (float t = 0f; t < FadeOut; t += Time.unscaledDeltaTime)
            {
                slot.Group.alpha = 1f - t / FadeOut;
                yield return null;
            }
            slot.Group.alpha = 0f;
            slot.Showing = null;
        }
        slot.Routine = null;
    }

    private static void PlayChime(NoticeStyle style)
    {
        switch (style)
        {
            case NoticeStyle.Tutorial: Sfx.UI("notice", 0.8f); break;
            case NoticeStyle.Hint: Sfx.UI("hint"); break;
            case NoticeStyle.Story: Sfx.UI("story"); break;
            // Alerts come with an action that already makes a sound.
        }
    }

    // Size the frame to the text: wrap at MaxWidth, never wider than the text needs.
    private void Layout(Slot slot, string text)
    {
        slot.Body.text = text;
        var bodyRt = slot.Body.rectTransform;
        bodyRt.sizeDelta = new Vector2(MaxWidth, 10f);
        float width = Mathf.Min(MaxWidth, slot.Body.preferredWidth + 2f);
        bodyRt.sizeDelta = new Vector2(width, 10f);
        float height = slot.Body.preferredHeight;
        bodyRt.sizeDelta = new Vector2(width, height);

        float titleH = slot.Title != null ? 30f : 0f;
        const float padX = 36f, padY = 18f;
        slot.Root.sizeDelta = new Vector2(width + padX * 2f, height + titleH + padY * 2f);
        bodyRt.anchoredPosition = new Vector2(0f, -titleH * 0.5f);
        if (slot.Title != null) slot.Title.rectTransform.anchoredPosition = new Vector2(0f, (height + titleH) * 0.5f - titleH * 0.5f + 2f);
    }

    private Slot BuildSlot(string name, Vector2 anchor, int size, FontStyle style, bool framed, string title)
    {
        var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform, false);
        root.anchorMin = root.anchorMax = anchor;
        root.pivot = new Vector2(0.5f, 0.5f);
        var slot = new Slot { Root = root, Group = root.gameObject.AddComponent<CanvasGroup>() };
        slot.Group.alpha = 0f;
        slot.Group.blocksRaycasts = slot.Group.interactable = false;

        if (framed)
        {
            slot.Frame = root.gameObject.AddComponent<Image>();
            slot.Frame.color = new Color(0.05f, 0.08f, 0.07f, 0.86f);
            slot.Frame.raycastTarget = false;
            // Thin ember line along the top edge.
            var line = new GameObject("Ember", typeof(RectTransform)).GetComponent<RectTransform>();
            line.SetParent(root, false);
            line.anchorMin = new Vector2(0f, 1f);
            line.anchorMax = new Vector2(1f, 1f);
            line.sizeDelta = new Vector2(0f, 3f);
            line.anchoredPosition = new Vector2(0f, -1.5f);
            var img = line.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 0.6f, 0.24f, 0.9f);   // palette EMBER
            img.raycastTarget = false;
        }

        slot.Body = MakeText(root, "Body", size, style, new Color(1f, 0.96f, 0.76f));   // palette SPARK
        if (title != null)
        {
            slot.Title = MakeText(root, "Title", 22, FontStyle.Bold, new Color(1f, 0.6f, 0.24f));
            slot.Title.text = title;
            slot.Title.rectTransform.sizeDelta = new Vector2(400f, 30f);
        }
        return slot;
    }

    private Text MakeText(RectTransform parent, string name, int size, FontStyle style, Color color)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        var text = rt.gameObject.AddComponent<Text>();
        text.font = _font;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.lineSpacing = 1.1f;
        text.raycastTarget = false;
        var shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return text;
    }
}
