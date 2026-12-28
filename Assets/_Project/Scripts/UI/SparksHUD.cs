using UnityEngine;
using UnityEngine.UI;

// Spark (currency) counter under the hearts and embers (Phase 6). Builds itself; listens to SparksChangedEvent.
// New sparks count up quickly so pickups feel rewarding.
public class SparksHUD : MonoBehaviour
{
    private static SparksHUD _instance;
    private Text _label;
    private RectTransform _root;
    private float _shown;
    private int _target;
    private float _pop;

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("SparksHUD");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<SparksHUD>();
    }

    private void Awake()
    {
        UIKit.MakeCanvas(gameObject, 20);
        _root = UIKit.Rect(transform, "Sparks", new Vector2(0f, 1f), new Vector2(36f, -196f), new Vector2(300f, 44f));
        ProgressionArt art = ProgressionArt.Instance;
        UIKit.Icon(UIKit.Rect(_root, "Icon", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(36f, 36f)), art != null ? art.SparkIcon : null);
        _label = UIKit.Label(UIKit.Rect(_root, "Count", new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(240f, 44f)),
                             "0", 34, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
        _target = Progress.Data.Sparks;
        _shown = _target;
        Refresh();
    }

    private void OnEnable() => EventBus<SparksChangedEvent>.Subscribe(OnSparks);
    private void OnDisable() => EventBus<SparksChangedEvent>.Unsubscribe(OnSparks);
    private void OnDestroy() { if (_instance == this) _instance = null; }

    private void OnSparks(SparksChangedEvent e)
    {
        _target = e.Total;
        if (e.Delta > 0) _pop = 0.15f;
    }

    private void Update()
    {
        if (Progress.Data.Sparks != _target) _target = Progress.Data.Sparks;   // new game / loaded save
        if (Mathf.Abs(_shown - _target) > 0.01f)
        {
            float speed = Mathf.Max(20f, Mathf.Abs(_target - _shown) * 4f);
            _shown = Mathf.MoveTowards(_shown, _target, speed * Time.unscaledDeltaTime);
            Refresh();
        }
        _pop = Mathf.Max(0f, _pop - Time.unscaledDeltaTime);
        _root.localScale = Vector3.one * (1f + _pop * 1.2f);
        _root.gameObject.SetActive(!CutscenePlayer.IsPlaying);
    }

    private void Refresh() => _label.text = Mathf.RoundToInt(_shown).ToString();
}
