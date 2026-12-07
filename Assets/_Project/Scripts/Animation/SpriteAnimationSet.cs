using System;
using UnityEngine;

// A named list of sprite animations for one character, e.g. "idle", "walk", "throw_windup".
// Used by SpriteAnimator for AI-driven characters (enemies, the dragon) whose animation is chosen
// by code (their state machine) rather than by an Animator graph. See ADR 0006.
[CreateAssetMenu(fileName = "Animations", menuName = "Emberway/Sprite Animation Set")]
public class SpriteAnimationSet : ScriptableObject
{
    [Serializable]
    public class Clip
    {
        public string Name;
        public Sprite[] Frames;
        [Min(0.1f)] public float Fps = 10f;
        public bool Loop = true;

        public float Duration => Frames == null ? 0f : Frames.Length / Fps;
    }

    public Clip[] Clips = Array.Empty<Clip>();

    public Clip Find(string clipName)
    {
        foreach (Clip c in Clips)
            if (c.Name == clipName) return c;
        return null;
    }
}

// Which frame to show after `time` seconds. Pure function (testable).
public static class SpriteAnimationClock
{
    public static int FrameIndex(float time, float fps, int frameCount, bool loop)
    {
        if (frameCount <= 0) return 0;
        int frame = (int)Math.Floor(time * fps);
        if (frame < 0) return 0;
        return loop ? frame % frameCount : Math.Min(frame, frameCount - 1);
    }

    public static bool IsFinished(float time, float fps, int frameCount, bool loop)
    {
        return !loop && time * fps >= frameCount;
    }
}
