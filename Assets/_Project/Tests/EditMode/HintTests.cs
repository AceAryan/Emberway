using NUnit.Framework;

// Stuck-player hints (Systems/HintBook).
public class HintTests
{
    private static SaveData Visited(params string[] rooms)
    {
        var d = new SaveData();
        foreach (string r in rooms) d.MarkVisited(r);
        return d;
    }

    [Test]
    public void NewGame_PointsOutOfTheHut()
    {
        StringAssert.Contains("hut", HintBook.Next(Visited("Hut"), default));
    }

    [Test]
    public void InTheGlade_PointsDownIntoTheHollow()
    {
        string hint = HintBook.Next(Visited("Hut", "Forest_01", "Forest_02", "Forest_03"), default);
        StringAssert.Contains("hollow", hint);
    }

    [Test]
    public void GuardedDragon_SaysDefeatTheHunters()
    {
        var d = Visited("Hut", "Forest_01", "Forest_02", "Forest_03", "Hollow", "Clearing");
        string hint = HintBook.Next(d, new HintContext { DragonHere = true, Guards = 2 });
        StringAssert.Contains("Defeat", hint);
    }

    [Test]
    public void UnguardedDragon_SaysCutTheNet()
    {
        var d = Visited("Hut", "Forest_01", "Forest_02", "Forest_03", "Hollow", "Clearing");
        StringAssert.Contains("net", HintBook.Next(d, new HintContext { DragonHere = true, Guards = 0 }));
    }

    [Test]
    public void LeftTheClearingWithoutTheDragon_SendsYouBack()
    {
        var d = Visited("Hut", "Forest_01", "Forest_02", "Forest_03", "Hollow", "Clearing");
        StringAssert.Contains("clearing", HintBook.Next(d, new HintContext { DragonHere = false }));
    }

    [Test]
    public void Rescued_PointsOnward_ThenNothing()
    {
        var d = Visited("Hut", "Forest_01", "Forest_02", "Forest_03", "Hollow", "Clearing");
        d.SetFlag(WorldFlags.DragonRescued);
        StringAssert.Contains("right", HintBook.Next(d, default));
        d.MarkVisited("Forest_04");
        Assert.IsNull(HintBook.Next(d, default));
    }

    [Test]
    public void StuckTimer_FirstHintAfterDelay_ThenRepeats()
    {
        var t = new StuckTimer { FirstDelay = 300f, RepeatDelay = 120f };
        Assert.IsFalse(t.Tick(299f));
        Assert.IsTrue(t.Tick(2f));
        Assert.IsFalse(t.Tick(100f));
        Assert.IsTrue(t.Tick(21f));
    }

    [Test]
    public void StuckTimer_ProgressResets()
    {
        var t = new StuckTimer { FirstDelay = 300f, RepeatDelay = 120f };
        t.Tick(250f);
        t.Progress();
        Assert.IsFalse(t.Tick(250f));
        Assert.IsTrue(t.Tick(60f));
    }
}
