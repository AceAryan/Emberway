using System;
using UnityEngine;

// Posture = how close a fighter is to being broken. Pure C# (no MonoBehaviour) so it can be unit-tested;
// PostureComponent wraps it and ticks it every frame.
//
//   hits / parries  --Add-->  Current rises
//   no hits for DecayDelay   ->  Current falls by DecayRate per second (the fighter steadies)
//   Current reaches Max      ->  BROKEN for BreakDuration (Broken event), then resets to 0 (Recovered)
public class PostureMeter
{
    public float Max { get; private set; }
    public float Current { get; private set; }
    public bool IsBroken => _breakTimer > 0f;
    public float Normalized => Max > 0f ? Current / Max : 0f;
    public float BreakTimeLeft => Mathf.Max(0f, _breakTimer);

    public event Action Broken;
    public event Action Recovered;

    private readonly float _decayDelay;
    private readonly float _decayRate;
    private readonly float _breakDuration;
    private float _sinceLastAdd;
    private float _breakTimer;

    public PostureMeter(float max, float decayDelay, float decayRate, float breakDuration)
    {
        Max = Mathf.Max(1f, max);
        _decayDelay = decayDelay;
        _decayRate = decayRate;
        _breakDuration = breakDuration;
    }

    // Adds posture damage. Ignored while broken (you can't "over-break").
    public void Add(float amount)
    {
        if (IsBroken || amount <= 0f) return;
        Current = Mathf.Min(Max, Current + amount);
        _sinceLastAdd = 0f;
        if (Current >= Max)
        {
            _breakTimer = _breakDuration;
            Broken?.Invoke();
        }
    }

    public void Tick(float deltaTime)
    {
        if (IsBroken)
        {
            _breakTimer -= deltaTime;
            if (_breakTimer <= 0f) EndBreak();
            return;
        }

        _sinceLastAdd += deltaTime;
        if (_sinceLastAdd >= _decayDelay)
            Current = Mathf.Max(0f, Current - _decayRate * deltaTime);
    }

    // Bosses and arena fighters get a sturdier guard.
    public void SetMax(float max)
    {
        Max = Mathf.Max(1f, max);
        Current = Mathf.Min(Current, Max);
    }

    // Steadies the fighter (e.g. the player's perfect parry). Ignored while broken.
    public void Relieve(float amount)
    {
        if (IsBroken || amount <= 0f) return;
        Current = Mathf.Max(0f, Current - amount);
    }

    // Ends a break early (e.g. consumed by a finisher) and resets posture.
    public void EndBreak()
    {
        bool wasBroken = _breakTimer > 0f || Current >= Max;
        _breakTimer = 0f;
        Current = 0f;
        _sinceLastAdd = 0f;
        if (wasBroken) Recovered?.Invoke();
    }
}
