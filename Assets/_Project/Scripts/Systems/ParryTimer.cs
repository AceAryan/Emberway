using System;

public enum ParryResult { None, Perfect, Imperfect }

// The parry's timing rules (pure C#, tested in ParryTimerTests). Times are absolute seconds (Time.time).
//
//   press ──► window open for `Window` s
//             hit within `PerfectWindow` of the press  -> Perfect
//             hit later but still inside the window    -> Imperfect ("early" press)
//             window runs out with no hit              -> whiff
//   hit ────► LATE GRACE (5.6): a parryable hit with no window open is held `LateGrace` s; a press in that
//             time still counts as Perfect (ResolveLate). It forgives input latency and the human habit of
//             reacting to the impact rather than before it. (Reference points: Nine Sols ~0.13 s perfect /
//             0.5 s imprecise, Sekiro ~0.2 s.)
//
// Re-pressing is allowed `Rearm` s after a press (so an early press doesn't lock you out of the real
// timing), but every whiff in the last `SpamMemory` s shrinks the perfect window by `SpamPenalty`.
// Mashing still gives imperfect parries, never perfect ones. A successful parry clears the penalty.
[Serializable]
public class ParryTimer
{
    public float PerfectWindow = 0.2f;
    public float Window = 0.4f;
    public float LateGrace = 0.08f;
    public float Rearm = 0.15f;
    public float SpamPenalty = 0.04f;
    public float MinPerfectWindow = 0.06f;
    public float SpamMemory = 0.8f;
    public float SuccessRearm = 0.05f;

    private bool _active;
    private float _start;
    private float _ready = float.NegativeInfinity;
    private float _perfectNow;
    private int _recentWhiffs;
    private float _lastWhiff = float.NegativeInfinity;

    public bool IsActive => _active;
    public float CurrentPerfectWindow => _perfectNow;
    public int RecentWhiffs => _recentWhiffs;

    public bool CanStart(float now) => now >= _ready;

    // Opens a fresh window. Returns false while re-arming.
    public bool TryStart(float now)
    {
        Tick(now);
        if (!CanStart(now)) return false;
        if (_active) Whiff(now);                         // pressed again before the old window ended
        if (now - _lastWhiff > SpamMemory) _recentWhiffs = 0;
        _active = true;
        _start = now;
        _ready = now + Rearm;
        _perfectNow = Math.Max(MinPerfectWindow, PerfectWindow - SpamPenalty * _recentWhiffs);
        return true;
    }

    // Closes the window when it runs out (a whiff).
    public void Tick(float now)
    {
        if (_active && now - _start > Window) Whiff(_start + Window);
    }

    // A parryable hit arrives now: what happens?
    public ParryResult Resolve(float now)
    {
        Tick(now);
        if (!_active) return ParryResult.None;
        _active = false;
        _recentWhiffs = 0;
        _ready = now + SuccessRearm;                     // ready for the next swing of a combo almost at once
        return now - _start <= _perfectNow ? ParryResult.Perfect : ParryResult.Imperfect;
    }

    // A late press inside the grace after a hit: Perfect, and re-armed for the next swing.
    public ParryResult ResolveLate(float now)
    {
        _active = false;
        _recentWhiffs = 0;
        _ready = now + SuccessRearm;
        return ParryResult.Perfect;
    }

    // Could a press within `within` seconds start a parry? (Used to decide whether a hit gets the late grace.)
    public bool CanStartWithin(float now, float within) => now + within >= _ready;

    public void Cancel() => _active = false;            // hurt, dash, death...

    private void Whiff(float when)
    {
        _active = false;
        _recentWhiffs++;
        _lastWhiff = when;
    }
}
