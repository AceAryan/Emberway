using NUnit.Framework;

// Pure-logic tests for Phase 3 meters (no GameObjects needed).
public class CombatMeterTests
{
    // ---------------- PostureMeter ----------------

    private static PostureMeter NewPosture() => new PostureMeter(max: 100f, decayDelay: 1f, decayRate: 20f, breakDuration: 2f);

    [Test]
    public void Posture_Add_AccumulatesAndClamps()
    {
        var p = NewPosture();
        p.Add(30f);
        Assert.AreEqual(30f, p.Current);
        Assert.AreEqual(0.3f, p.Normalized, 1e-5f);
        Assert.IsFalse(p.IsBroken);
    }

    [Test]
    public void Posture_ReachingMax_BreaksOnce()
    {
        var p = NewPosture();
        int broken = 0;
        p.Broken += () => broken++;

        p.Add(60f);
        p.Add(60f);   // reaches max -> break
        p.Add(50f);   // ignored while broken

        Assert.IsTrue(p.IsBroken);
        Assert.AreEqual(1, broken);
    }

    [Test]
    public void Posture_BreakEndsAfterDuration_AndResets()
    {
        var p = NewPosture();
        bool recovered = false;
        p.Recovered += () => recovered = true;

        p.Add(100f);
        p.Tick(1.5f);
        Assert.IsTrue(p.IsBroken);
        p.Tick(0.6f);

        Assert.IsFalse(p.IsBroken);
        Assert.IsTrue(recovered);
        Assert.AreEqual(0f, p.Current);
    }

    [Test]
    public void Posture_DecaysOnlyAfterDelay()
    {
        var p = NewPosture();
        p.Add(50f);
        p.Tick(0.9f);                 // still inside the delay
        Assert.AreEqual(50f, p.Current);
        p.Tick(0.1f);                 // delay reached: decay starts this tick
        p.Tick(1f);                   // 1 s of decay = 20
        Assert.Less(p.Current, 50f);
        Assert.GreaterOrEqual(p.Current, 50f - 20f - 2f - 1e-3f);
    }

    [Test]
    public void Posture_AddResetsDecayDelay()
    {
        var p = NewPosture();
        p.Add(50f);
        p.Tick(0.9f);
        p.Add(10f);                   // new hit: delay starts over
        p.Tick(0.9f);
        Assert.AreEqual(60f, p.Current);
    }

    [Test]
    public void Posture_EndBreak_ConsumesBreakEarly()
    {
        var p = NewPosture();
        p.Add(100f);
        p.EndBreak();
        Assert.IsFalse(p.IsBroken);
        Assert.AreEqual(0f, p.Current);
    }

    // ---------------- RecoverableHealth ----------------

    [Test]
    public void Recoverable_RestoresAHeartEveryNHits()
    {
        var r = new RecoverableHealth(hitsToRecover: 2);
        r.Add(1, cap: 5);

        Assert.IsFalse(r.RegisterHit());
        Assert.IsTrue(r.RegisterHit());
        Assert.AreEqual(0, r.Amount);
        Assert.IsFalse(r.RegisterHit(), "nothing left to recover");
    }

    [Test]
    public void Recoverable_IsCappedByMissingHearts()
    {
        var r = new RecoverableHealth(2);
        r.Add(3, cap: 1);
        Assert.AreEqual(1, r.Amount);
    }

    [Test]
    public void Recoverable_ClearDropsAmountAndProgress()
    {
        var r = new RecoverableHealth(3);
        r.Add(1, 5);
        r.RegisterHit();
        r.Clear();
        Assert.AreEqual(0, r.Amount);
        Assert.AreEqual(0, r.Progress);
    }

    // ---------------- EmberMeter ----------------

    [Test]
    public void Posture_Relieve_LowersButNotWhileBroken()
    {
        var p = NewPosture();
        p.Add(60f);
        p.Relieve(25f);
        Assert.AreEqual(35f, p.Current, 0.001f);
        p.Relieve(100f);
        Assert.AreEqual(0f, p.Current, 0.001f);
        p.Add(100f);
        p.Relieve(50f);
        Assert.IsTrue(p.IsBroken, "relief can't undo a break");
    }

    [Test]
    public void Ember_AddClampsAtMax_AndReportsChange()
    {
        var e = new EmberMeter(3);
        Assert.IsTrue(e.Add(2));
        Assert.IsTrue(e.Add(5));
        Assert.AreEqual(3, e.Current);
        Assert.IsFalse(e.Add(1), "already full");
    }

    [Test]
    public void Ember_TrySpend_RequiresEnough()
    {
        var e = new EmberMeter(5);
        e.Add(2);
        Assert.IsFalse(e.TrySpend(3));
        Assert.IsTrue(e.TrySpend(2));
        Assert.AreEqual(0, e.Current);
    }
}
