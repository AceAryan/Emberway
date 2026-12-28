using NUnit.Framework;

public class BossTests
{
    [Test]
    public void Phases_AdvanceByHealthAndNeverGoBack()
    {
        var p = new BossPhases(0.3f, 0.6f);   // any order
        Assert.AreEqual(3, p.Count);
        Assert.IsFalse(p.Update(0.9f));
        Assert.AreEqual(0, p.Phase);
        Assert.IsTrue(p.Update(0.6f), "exactly at the threshold counts");
        Assert.AreEqual(1, p.Phase);
        Assert.IsFalse(p.Update(0.5f));
        Assert.IsFalse(p.Update(0.95f), "healing never goes back a phase");
        Assert.AreEqual(1, p.Phase);
        Assert.IsTrue(p.Update(0.1f));
        Assert.AreEqual(2, p.Phase);
    }

    [Test]
    public void Phases_BigHitSkipsStraightToTheLatePhase()
    {
        var p = new BossPhases(0.6f, 0.3f);
        Assert.IsTrue(p.Update(0.2f));
        Assert.AreEqual(2, p.Phase);
        p.Reset();
        Assert.AreEqual(0, p.Phase);
    }

    [Test]
    public void Catalog_BossesExistAndRewardsFollowTheStory()
    {
        Assert.AreEqual(Ability.Fireball, BossCatalog.Find(BossCatalog.Hunters).Grants);
        Assert.AreEqual(2, BossCatalog.Find(BossCatalog.Hunters).EvolvesDragonTo);
        Assert.AreEqual(Ability.EmberWings, BossCatalog.Find(BossCatalog.Gloom).Grants);
        Assert.AreEqual(3, BossCatalog.Find(BossCatalog.Gloom).EvolvesDragonTo);
        Assert.IsNotNull(BossCatalog.Find(BossCatalog.Cinder));
        Assert.IsNull(BossCatalog.Find("nope"));
        Assert.AreEqual("boss_gloom", WorldFlags.BossDefeated(BossCatalog.Gloom));
    }
}
