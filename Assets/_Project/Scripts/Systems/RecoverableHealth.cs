// Hearts lost to an IMPERFECT parry become "recoverable": land enough hits on enemies and they come back.
// Taking a real (unblocked) hit makes them permanent (Clear). Pure C# so it can be unit-tested.
public class RecoverableHealth
{
    public int Amount { get; private set; }
    public int HitsToRecover { get; }
    public int Progress { get; private set; }   // hits landed towards the next heart

    public RecoverableHealth(int hitsToRecover)
    {
        HitsToRecover = hitsToRecover < 1 ? 1 : hitsToRecover;
    }

    // Marks hearts as recoverable, never more than `cap` (= hearts that are actually missing).
    public void Add(int hearts, int cap)
    {
        if (hearts <= 0) return;
        Amount = System.Math.Min(Amount + hearts, System.Math.Max(0, cap));
    }

    // Call when the player lands a hit. Returns true when a heart should be restored now.
    public bool RegisterHit()
    {
        if (Amount == 0) return false;
        Progress++;
        if (Progress < HitsToRecover) return false;
        Progress = 0;
        Amount--;
        return true;
    }

    public void Clear()
    {
        Amount = 0;
        Progress = 0;
    }
}
