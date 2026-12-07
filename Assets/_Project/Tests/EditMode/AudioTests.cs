using NUnit.Framework;
using UnityEngine;

// Directional 2D audio (Systems/AudioSpatial).
public class AudioTests
{
    [Test]
    public void OnScreen_IsFullVolumeAndClear()
    {
        SpatialMix m = AudioSpatial.Compute(new Vector2(3f, 0f));
        Assert.AreEqual(1f, m.Gain, 1e-4f);
        Assert.AreEqual(AudioSpatial.OpenCutoff, m.Cutoff, 1f);
    }

    [Test]
    public void LeftAndRight_PanToTheirSide_NeverFully()
    {
        Assert.Less(AudioSpatial.Compute(new Vector2(-6f, 0f)).Pan, -0.2f);
        Assert.Greater(AudioSpatial.Compute(new Vector2(6f, 0f)).Pan, 0.2f);
        Assert.LessOrEqual(Mathf.Abs(AudioSpatial.Compute(new Vector2(100f, 0f)).Pan), AudioSpatial.MaxPan);
    }

    [Test]
    public void OffScreen_IsQuieterAndMuffled()
    {
        SpatialMix near = AudioSpatial.Compute(new Vector2(5f, 0f));
        SpatialMix far = AudioSpatial.Compute(new Vector2(18f, 0f));
        Assert.Less(far.Gain, near.Gain);
        Assert.Greater(far.Gain, 0f, "still audible: you can hear hunters before you see them");
        Assert.Less(far.Cutoff, 8000f);
    }

    [Test]
    public void BeyondHearing_IsSilent()
    {
        Assert.AreEqual(0f, AudioSpatial.Compute(new Vector2(40f, 0f)).Gain, 1e-4f);
    }

    [Test]
    public void VerticalDistance_CountsMore()
    {
        float side = AudioSpatial.Compute(new Vector2(15f, 0f)).Gain;
        float below = AudioSpatial.Compute(new Vector2(0f, -15f)).Gain;
        Assert.Less(below, side);
    }
}
