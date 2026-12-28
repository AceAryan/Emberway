using System;

// Keeping a distance band without stuttering (pure C#, tested in EnemyAITests).
// A plain "too close -> back off, too far -> step in, else stop" flips between walking and standing every
// frame right at the edge. Spacing adds HYSTERESIS: once it starts moving it keeps going until it is
// `Margin` inside the band, so it settles instead of jittering.
[Serializable]
public class Spacing
{
    public float Min, Max, Margin = 0.5f;
    private int _mode;   // -1 backing off, +1 closing in, 0 holding

    public Spacing(float min, float max, float margin = 0.5f)
    {
        Min = min; Max = Math.Max(min, max); Margin = margin;
    }

    public int Mode => _mode;

    // dx = target.x - self.x. Returns the walk direction: -1, 0 or +1 (world x).
    public float Direction(float dx)
    {
        float d = Math.Abs(dx);
        float side = dx >= 0f ? 1f : -1f;
        float half = (Max - Min) * 0.5f;
        float m = Math.Min(Margin, half);
        if (_mode == -1 && d >= Min + m) _mode = 0;
        else if (_mode == 1 && d <= Max - m) _mode = 0;
        if (_mode == 0)
        {
            if (d < Min) _mode = -1;
            else if (d > Max) _mode = 1;
        }
        return _mode == 0 ? 0f : _mode * side;
    }

    public void Reset() => _mode = 0;
}
