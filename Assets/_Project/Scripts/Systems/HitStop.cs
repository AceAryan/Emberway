using UnityEngine;

// Hit-stop: freeze (or slow) the whole game for a few hundredths of a second on a big impact.
// It sells the weight of a hit: perfect parries, posture breaks, finishers.
//
//   HitStop.Freeze(0.1f);          // full freeze for 0.1 real seconds
//   HitStop.Freeze(0.1f, 0.05f);   // near-freeze (5% speed)
//
// Overlapping calls extend the freeze. Everything that must keep moving during it (UI pops, effects)
// uses Time.unscaledDeltaTime.
public static class HitStop
{
    private static HitStopRunner _runner;

    public static void Freeze(float duration, float timeScale = 0f)
    {
        if (duration <= 0f || !Application.isPlaying) return;
        if (_runner == null)   // also true after a scene reload / domain-reload-free Play
        {
            var go = new GameObject("[HitStop]");
            Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<HitStopRunner>();
        }
        _runner.Freeze(duration, timeScale);
    }
}
