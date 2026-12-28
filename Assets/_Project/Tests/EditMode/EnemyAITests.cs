using NUnit.Framework;

// 5.6 AI pass: spacing hysteresis and giving up on an unreachable player.
public class EnemyAITests
{
    [Test]
    public void Spacing_BacksOff_UntilInsideTheBand()
    {
        var s = new Spacing(3f, 6f, 0.5f);
        Assert.AreEqual(-1f, s.Direction(2f), "too close, player to the right: back off left");
        Assert.AreEqual(-1f, s.Direction(3.2f), "keeps backing off until min + margin");
        Assert.AreEqual(0f, s.Direction(3.6f));
        Assert.AreEqual(0f, s.Direction(3.1f), "holding: small drift back inside doesn't restart it");
    }

    [Test]
    public void Spacing_ClosesIn_AndMirrors()
    {
        var s = new Spacing(3f, 6f, 0.5f);
        Assert.AreEqual(-1f, s.Direction(-8f), "too far, player to the left: walk left");
        Assert.AreEqual(-1f, s.Direction(-5.8f));
        Assert.AreEqual(0f, s.Direction(-5.4f));
    }

    [Test]
    public void Spacing_NoJitterAtTheEdge()
    {
        var s = new Spacing(3f, 6f, 0.5f);
        int changes = 0;
        float last = s.Direction(6.01f);
        for (int i = 0; i < 20; i++)
        {
            float d = s.Direction(i % 2 == 0 ? 5.99f : 6.01f);   // hovering on the boundary
            if (d != last) changes++;
            last = d;
        }
        Assert.LessOrEqual(changes, 1);
    }

    [Test]
    public void Awareness_GiveUp_IgnoresSightButNotHits()
    {
        var a = new Awareness(1.5f);
        a.Update(0f, true);
        Assert.IsTrue(a.IsAggro);
        a.GiveUp(1f, 3f);
        a.Update(2f, true);
        Assert.IsFalse(a.IsAggro, "ignoring sight for 3 s");
        a.Update(4.5f, true);
        Assert.IsTrue(a.IsAggro, "noticed again afterwards");
        a.GiveUp(5f, 3f);
        a.Provoke(5.5f);
        Assert.IsTrue(a.IsAggro, "a hit always provokes");
    }
}
