using System;

// "Caught in a net": can't move until the timer runs out. Each struggle (button press) cuts time off,
// so mashing escapes faster. Pure C# (testable).
public class RootStatus
{
    private readonly float _struggleStep;

    public float Remaining { get; private set; }
    public bool IsActive => Remaining > 0f;

    public event Action Released;

    public RootStatus(float struggleStep)
    {
        _struggleStep = Math.Max(0f, struggleStep);
    }

    public void Apply(float duration)
    {
        Remaining = Math.Max(Remaining, duration);   // a second net doesn't SHORTEN the first
    }

    public void Struggle() => Reduce(_struggleStep);

    public void Tick(float deltaTime) => Reduce(deltaTime);

    public void Clear()
    {
        if (IsActive) Reduce(Remaining);
    }

    private void Reduce(float amount)
    {
        if (!IsActive) return;
        Remaining -= amount;
        if (Remaining <= 0f)
        {
            Remaining = 0f;
            Released?.Invoke();
        }
    }
}
