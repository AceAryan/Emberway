using System.Collections.Generic;
using UnityEngine;

// Invisible trigger placed by a room layout's "notice N: text" line. When Mira walks in, the text appears on
// screen (Notice.Show) instead of on a signpost. Each zone fires once per play session, so walking back and
// forth through the Hut doesn't repeat the movement tutorial.
[RequireComponent(typeof(BoxCollider2D))]
public class NoticeZone : MonoBehaviour
{
    [SerializeField, TextArea] private string _text;
    [SerializeField] private NoticeStyle _style = NoticeStyle.Tutorial;
    [Tooltip("Unique within the room; used to remember that the notice was shown.")]
    [SerializeField] private string _id;

    private static readonly HashSet<string> Shown = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetShown() => Shown.Clear();   // fresh for every Play session (domain reload off)

    public void Configure(string id, string text, NoticeStyle style)
    {
        _id = id;
        _text = text;
        _style = style;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (!Shown.Add(gameObject.scene.name + "/" + _id)) return;
        Notice.Show(_text, _style);
    }

    // Text written with a leading "~" in the layout is narration (Story style); "!" is an Alert.
    public static NoticeStyle ParseStyle(ref string text)
    {
        if (text.StartsWith("~")) { text = text.Substring(1).TrimStart(); return NoticeStyle.Story; }
        if (text.StartsWith("!")) { text = text.Substring(1).TrimStart(); return NoticeStyle.Alert; }
        return NoticeStyle.Tutorial;
    }
}
