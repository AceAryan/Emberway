using NUnit.Framework;

// Parry timing rules (Systems/ParryTimer). Defaults: perfect 0.16, window 0.3, rearm 0.15.
public class ParryTimerTests
{
    private static ParryTimer NewTimer() => new ParryTimer();

    [Test]
    public void HitSoonAfterPress_IsPerfect()
    {
        var p = NewTimer();
        Assert.IsTrue(p.TryStart(10f));
        Assert.AreEqual(ParryResult.Perfect, p.Resolve(10.1f));
    }

    [Test]
    public void LateHitInsideWindow_IsImperfect()
    {
        var p = NewTimer();
        p.TryStart(10f);
        Assert.AreEqual(ParryResult.Imperfect, p.Resolve(10.25f));
    }

    [Test]
    public void HitAfterWindow_IsNotAParry()
    {
        var p = NewTimer();
        p.TryStart(10f);
        Assert.AreEqual(ParryResult.None, p.Resolve(10.4f));
        Assert.IsFalse(p.IsActive);
    }

    [Test]
    public void EarlyPress_CanBeCorrectedByPressingAgain()
    {
        var p = NewTimer();
        p.TryStart(10f);                       // too early
        Assert.IsFalse(p.TryStart(10.1f), "still re-arming");
        Assert.IsTrue(p.TryStart(10.2f), "re-armed: second press allowed");
        Assert.AreEqual(ParryResult.Perfect, p.Resolve(10.3f), "one whiff barely shrinks the window");
    }

    [Test]
    public void Mashing_ShrinksThePerfectWindow()
    {
        var p = NewTimer();
        float t = 10f;
        for (int i = 0; i < 5; i++, t += 0.16f) p.TryStart(t);
        Assert.Less(p.CurrentPerfectWindow, 0.1f);
        Assert.GreaterOrEqual(p.CurrentPerfectWindow, p.MinPerfectWindow);
    }

    [Test]
    public void PenaltyIsForgottenAfterAPause()
    {
        var p = NewTimer();
        p.TryStart(10f);
        p.TryStart(10.2f);
        p.TryStart(10.4f);
        p.Tick(11f);
        Assert.IsTrue(p.TryStart(12.5f));
        Assert.AreEqual(p.PerfectWindow, p.CurrentPerfectWindow, 1e-5f);
    }

    [Test]
    public void SuccessfulParry_RearmsQuickly()
    {
        var p = NewTimer();
        p.TryStart(10f);
        p.Resolve(10.05f);
        Assert.IsTrue(p.TryStart(10.12f), "combo: next swing can be parried right away");
    }
}
