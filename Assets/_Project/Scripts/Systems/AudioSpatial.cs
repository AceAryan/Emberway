using UnityEngine;

// 2D "where is that sound?" (pure, tested in AudioTests). Unity's 3D audio doesn't suit a side-scroller
// (the listener is a camera 10 units in front of the scene), so we do it by hand:
//
//   gain    full inside `Near` of the camera centre, then fades out to 0 at `Far`
//   pan     left/right from the horizontal offset (never fully one ear: that sounds broken on headphones)
//   cutoff  far sounds lose their highs (low-pass), like hearing through trees: off-screen hunters
//           sound muffled but you can still tell which side they're on.
//
// Vertical distance counts a bit more than horizontal (rooms are wider than tall).
public struct SpatialMix
{
    public float Gain;
    public float Pan;
    public float Cutoff;
}

public static class AudioSpatial
{
    public const float Near = 9f, Far = 28f, PanWidth = 11f, MaxPan = 0.8f;
    public const float OpenCutoff = 22000f, FarCutoff = 900f, VerticalWeight = 1.4f;

    public static SpatialMix Compute(Vector2 offsetFromListener)
    {
        float dx = offsetFromListener.x, dy = offsetFromListener.y * VerticalWeight;
        float dist = Mathf.Sqrt(dx * dx + dy * dy);
        float t = Mathf.Clamp01((dist - Near) / (Far - Near));   // 0 = near, 1 = at the edge of hearing
        float gain = 1f - t * t * (3f - 2f * t);                  // smoothstep falloff
        float cutoff = Mathf.Lerp(OpenCutoff, FarCutoff, Mathf.Sqrt(t));
        float pan = Mathf.Clamp(dx / PanWidth, -1f, 1f) * MaxPan;
        return new SpatialMix { Gain = gain, Pan = pan, Cutoff = cutoff };
    }
}
