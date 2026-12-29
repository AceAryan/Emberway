using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Phase 9: conversations with portraits. DialogueBox.Play("boss_hunters") shows Resources/Dialogue/boss_hunters.txt
// page by page: the text types out with the speaker's voice blips; Confirm finishes the line, then moves on.
// The game is paused while it's open (unscaled time); Mira can't act.
public class DialogueBox : MonoBehaviour
{
    public static bool IsPlaying => _instance != null;
    private static DialogueBox _instance;

    private const float CharsPerSecond = 46f;

    private DialogueScript _script;
    private Action _onDone;
    private float _prevTimeScale;
    private RectTransform _box, _portraitFrame;
    private Image _portrait;
    private Text _name, _text, _more;
    private int _line;
    private float _shown;
    private bool _typing;
    private int _openedFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _instance = null;

    public static bool Exists(string id) => Resources.Load<TextAsset>("Dialogue/" + id) != null;

    // Returns false (and calls onDone at once) if the dialogue is missing or broken.
    public static bool Play(string id, Action onDone = null)
    {
        if (ShowcaseDirector.Active) return false;
        TextAsset asset = Resources.Load<TextAsset>("Dialogue/" + id);
        DialogueScript script = asset != null ? DialogueScript.Parse(asset.text) : null;
        if (script == null || !script.IsValid || _instance != null)
        {
            if (script != null && !script.IsValid) Debug.LogError($"[DialogueBox] {id}: " + string.Join("; ", script.Errors));
            else if (asset == null) Debug.LogWarning($"[DialogueBox] No dialogue '{id}'.");
            onDone?.Invoke();
            return false;
        }
        var go = new GameObject("Dialogue " + id);
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<DialogueBox>();
        _instance._script = script;
        _instance._onDone = onDone;
        _instance.Build();
        return true;
    }

    // Coroutine helper: yield return DialogueBox.PlayAndWait(id);
    public static IEnumerator PlayAndWait(string id)
    {
        bool done = false;
        Play(id, () => done = true);
        while (!done) yield return null;
    }

    private void Build()
    {
        _prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        _openedFrame = Time.frameCount;
        UIKit.MakeCanvas(gameObject, 1050);
        _box = UIKit.Rect(transform, "Box", new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(1560f, 300f), new Vector2(0.5f, 0f));
        UIKit.Frame(_box);
        _portraitFrame = UIKit.Rect(_box, "Portrait", new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(256f, 256f), new Vector2(0f, 0.5f));
        UIKit.Frame(_portraitFrame, 1f);
        _portrait = UIKit.Icon(UIKit.Rect(_portraitFrame, "Image", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 240f)), null);
        _name = UIKit.Label(UIKit.Rect(_box, "Name", new Vector2(0f, 1f), new Vector2(316f, -40f), new Vector2(900f, 50f), new Vector2(0f, 0.5f)),
                            "", 40, UIKit.Ember, TextAnchor.MiddleLeft, FontStyle.Bold);
        _text = UIKit.Label(UIKit.Rect(_box, "Text", new Vector2(0f, 1f), new Vector2(316f, -75f), new Vector2(1200f, 200f), new Vector2(0f, 1f)),
                            "", 36, UIKit.Paper, TextAnchor.UpperLeft);
        _more = UIKit.Label(UIKit.Rect(_box, "More", new Vector2(1f, 0f), new Vector2(-40f, 30f), new Vector2(60f, 40f)),
                            "v", 32, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        ShowLine(0);
    }

    private void ShowLine(int index)
    {
        _line = index;
        DialogueScript.Line line = _script.Lines[index];
        Speaker s = Speakers.Find(line.Speaker);
        bool hasPortrait = !string.IsNullOrEmpty(s.Portrait);
        Sprite sprite = hasPortrait ? LoadPortrait(s.Portrait) : null;
        _portraitFrame.gameObject.SetActive(sprite != null);
        _portrait.sprite = sprite;
        // portraits face right; speakers on the right side are mirrored to face Mira
        _portraitFrame.anchorMin = _portraitFrame.anchorMax = _portraitFrame.pivot = new Vector2(s.Right ? 1f : 0f, 0.5f);
        _portraitFrame.anchoredPosition = new Vector2(s.Right ? -30f : 30f, 0f);
        _portrait.rectTransform.localScale = new Vector3(s.Right ? -1f : 1f, 1f, 1f);
        float textLeft = sprite != null && !s.Right ? 316f : 50f;
        float textWidth = sprite != null ? 1200f : 1460f;
        ((RectTransform)_name.transform).anchoredPosition = new Vector2(textLeft, -40f);
        ((RectTransform)_text.transform).anchoredPosition = new Vector2(textLeft, -75f);
        ((RectTransform)_text.transform).sizeDelta = new Vector2(textWidth, 200f);
        _name.text = s.Name;
        _name.color = UIKit.Ember;
        if (ColorUtility.TryParseHtmlString("#" + s.Color, out Color c)) _name.color = c;
        _text.fontStyle = line.Speaker == "narrator" ? FontStyle.Italic : FontStyle.Normal;
        _shown = 0f;
        _typing = true;
        _text.text = "";
        _more.enabled = false;
    }

    private static Sprite LoadPortrait(string id)
    {
        Sprite[] sprites = Resources.LoadAll<Sprite>("Portraits/portrait_" + id);
        return sprites != null && sprites.Length > 0 ? sprites[0] : null;
    }

    private void Update()
    {
        Time.timeScale = 0f;
        DialogueScript.Line line = _script.Lines[_line];
        if (_typing)
        {
            int before = (int)_shown;
            _shown += Time.unscaledDeltaTime * CharsPerSecond;
            int now = Mathf.Min(line.Text.Length, (int)_shown);
            for (int i = before; i < now; i++)
                if (i % 3 == 0 && !char.IsWhiteSpace(line.Text[i])) Blip(line.Speaker);
            _text.text = line.Text.Substring(0, now);
            if (now >= line.Text.Length) { _typing = false; _more.enabled = true; }
        }
        else _more.rectTransform.anchoredPosition = new Vector2(-40f, 30f + Mathf.Sin(Time.unscaledTime * 6f) * 4f);

        if (Time.frameCount == _openedFrame || !MenuInput.Confirm()) return;
        if (_typing)
        {
            _typing = false;
            _text.text = line.Text;
            _more.enabled = true;
        }
        else if (_line + 1 < _script.Lines.Count)
        {
            Sfx.UI("menu_move", 0.4f);
            ShowLine(_line + 1);
        }
        else Close();
    }

    private static void Blip(string speakerId)
    {
        Speaker s = Speakers.Find(speakerId);
        if (s == null || string.IsNullOrEmpty(s.Voice)) return;
        Sfx.UI(s.Voice, 0.45f, s.Pitch * UnityEngine.Random.Range(0.94f, 1.06f));
    }

    private void Close()
    {
        Time.timeScale = _prevTimeScale <= 0f ? 1f : _prevTimeScale;
        _instance = null;
        Action done = _onDone;
        Destroy(gameObject);
        done?.Invoke();
    }

    private void OnDestroy()
    {
        if (_instance == this) { _instance = null; Time.timeScale = 1f; }
    }
}
