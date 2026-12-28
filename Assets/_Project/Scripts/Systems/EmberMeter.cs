// The ember meter: filled by perfect parries, spent later on dragon abilities (Phase 6).
// Pure C# so it can be unit-tested.
public class EmberMeter
{
    public int Max { get; private set; }
    public int Current { get; private set; }
    public bool IsFull => Current >= Max;

    public EmberMeter(int max)
    {
        Max = max < 1 ? 1 : max;
    }

    // Returns true if the value changed (false when already full or amount <= 0).
    public bool Add(int amount)
    {
        if (amount <= 0 || IsFull) return false;
        Current = System.Math.Min(Max, Current + amount);
        return true;
    }

    // Phase 6 (Kindling skill): a bigger meter keeps what's already in it.
    public void SetMax(int max)
    {
        Max = max < 1 ? 1 : max;
        if (Current > Max) Current = Max;
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0 || Current < amount) return false;
        Current -= amount;
        return true;
    }
}
