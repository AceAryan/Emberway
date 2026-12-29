using UnityEngine;

// How a notice looks (see NoticeHUD):
//   Tutorial  bottom of the screen, framed: controls ("SPACE: jump")
//   Story     upper third, larger, no frame, fades slowly: thoughts / narration
//   Hint      top, framed, with an ember "HINT" title: the stuck-player helper
//   Alert     centre, short and punchy: "The hunters are watching the net!"
public enum NoticeStyle { Tutorial, Story, Hint, Alert }

// Show text on screen without a signpost in the world. Anyone can call this; the HUD creates itself.
public static class Notice
{
    public static void Show(string text, NoticeStyle style = NoticeStyle.Tutorial, float duration = 0f)
    {
        if (ShowcaseDirector.Active) return;   // clean trailer footage
        if (string.IsNullOrEmpty(text)) return;
        NoticeHUD.Ensure();
        if (duration <= 0f) duration = DefaultDuration(text, style);
        EventBus<NoticeEvent>.Publish(new NoticeEvent { Text = text, Style = style, Duration = duration });
    }

    // Long enough to read: a base time plus ~16 characters per second.
    public static float DefaultDuration(string text, NoticeStyle style)
    {
        float baseTime = style == NoticeStyle.Alert ? 1.6f : style == NoticeStyle.Story ? 3f : 2.5f;
        return baseTime + (text?.Length ?? 0) / 16f;
    }
}
