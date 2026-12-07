using System;

public enum AttackPhase { None, Windup, Active, Recovery }

// Runs one attack's timeline: Windup (the telegraph) -> Active (can hit) -> Recovery (punish window).
// Pure C#: Tick(deltaTime) advances it and raises PhaseChanged for every phase entered,
// even if one big deltaTime skips through several phases.
public class AttackSequence
{
    private float _windup, _active, _recovery;
    private float _timeLeft;

    public AttackPhase Phase { get; private set; } = AttackPhase.None;
    public bool IsRunning => Phase != AttackPhase.None;
    public float PhaseTimeLeft => _timeLeft;

    public event Action<AttackPhase> PhaseChanged;   // None = finished (or cancelled)

    public void Start(float windup, float active, float recovery)
    {
        _windup = Math.Max(0f, windup);
        _active = Math.Max(0f, active);
        _recovery = Math.Max(0f, recovery);
        Enter(AttackPhase.Windup, _windup);
        Tick(0f);                                    // zero-length phases are skipped immediately
    }

    public void Tick(float deltaTime)
    {
        if (!IsRunning) return;
        _timeLeft -= deltaTime;
        while (IsRunning && _timeLeft <= 0f)
        {
            float overflow = -_timeLeft;             // carry leftover time into the next phase
            switch (Phase)
            {
                case AttackPhase.Windup: Enter(AttackPhase.Active, _active); break;
                case AttackPhase.Active: Enter(AttackPhase.Recovery, _recovery); break;
                default: Enter(AttackPhase.None, 0f); return;
            }
            _timeLeft -= overflow;
        }
    }

    // Interrupted (stunned, parried): stops without finishing.
    public void Cancel()
    {
        if (IsRunning) Enter(AttackPhase.None, 0f);
    }

    private void Enter(AttackPhase phase, float duration)
    {
        Phase = phase;
        _timeLeft = duration;
        PhaseChanged?.Invoke(phase);
    }
}
