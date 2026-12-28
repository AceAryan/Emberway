using NUnit.Framework;

// Phase 6: abilities, sparks, skills, heart shards, derived player stats.
public class ProgressionTests
{
    [Test]
    public void Abilities_GrantOnceAndParseIds()
    {
        var d = new SaveData();
        Assert.IsFalse(d.HasAbility(Ability.Fireball));
        Assert.IsTrue(d.GrantAbility(Ability.Fireball));
        Assert.IsFalse(d.GrantAbility(Ability.Fireball));
        Assert.IsTrue(d.HasAbility(Ability.Fireball));
        Assert.IsTrue(AbilityIds.TryParse("light", out Ability a) && a == Ability.CandleLight);
        Assert.IsTrue(AbilityIds.TryParse(" Wings ", out a) && a == Ability.EmberWings);
        Assert.IsFalse(AbilityIds.TryParse("teleport", out _));
    }

    [Test]
    public void Sparks_CannotGoNegative()
    {
        var d = new SaveData();
        d.AddSparks(50);
        d.AddSparks(-10);
        Assert.AreEqual(50, d.Sparks);
        Assert.IsFalse(d.TrySpendSparks(60));
        Assert.IsTrue(d.TrySpendSparks(20));
        Assert.AreEqual(30, d.Sparks);
    }

    [Test]
    public void Skill_StatusFollowsRequirementsAndCost()
    {
        var d = new SaveData();
        Assert.AreEqual(SkillStatus.TooExpensive, SkillTree.StatusOf(d, "keen_edge"));
        Assert.AreEqual(SkillStatus.NeedsSkill, SkillTree.StatusOf(d, "heavy_finisher"));
        Assert.AreEqual(SkillStatus.NeedsAbility, SkillTree.StatusOf(d, "blaze"));
        Assert.AreEqual(SkillStatus.Unknown, SkillTree.StatusOf(d, "nope"));
        d.AddSparks(100);
        Assert.AreEqual(SkillStatus.Available, SkillTree.StatusOf(d, "keen_edge"));
    }

    [Test]
    public void Skill_BuySpendsSparksOnce()
    {
        var d = new SaveData();
        d.AddSparks(100);
        Assert.AreEqual(SkillStatus.Owned, SkillTree.TryBuy(d, "keen_edge"));
        Assert.AreEqual(70, d.Sparks);
        Assert.AreEqual(SkillStatus.Owned, SkillTree.TryBuy(d, "keen_edge"));   // already owned: no charge
        Assert.AreEqual(70, d.Sparks);
        Assert.AreEqual(SkillStatus.Owned, SkillTree.TryBuy(d, "heavy_finisher"));
        Assert.AreEqual(10, d.Sparks);
        Assert.AreEqual(SkillStatus.TooExpensive, SkillTree.TryBuy(d, "riposte"));
    }

    [Test]
    public void Catalog_RequirementsExistAndIdsAreUnique()
    {
        var ids = new System.Collections.Generic.HashSet<string>();
        foreach (SkillDef s in SkillCatalog.All)
        {
            Assert.IsTrue(ids.Add(s.Id), "duplicate " + s.Id);
            if (!string.IsNullOrEmpty(s.Requires)) Assert.IsNotNull(SkillCatalog.Find(s.Requires), s.Id + " requires unknown " + s.Requires);
            Assert.Greater(s.Cost, 0);
        }
        Assert.AreEqual(12, SkillCatalog.All.Length);
    }

    [Test]
    public void HeartShards_FourMakeAHeart()
    {
        var d = new SaveData();
        Assert.AreEqual(5, PlayerStats.From(d).MaxHealth);
        for (int i = 0; i < 3; i++) d.Collect(SaveData.ShardPrefix + "room/" + i);
        d.Collect("bramble:room/1");   // other pickups don't count
        Assert.AreEqual(3, d.HeartShards);
        Assert.AreEqual(5, PlayerStats.From(d).MaxHealth);
        d.Collect(SaveData.ShardPrefix + "room/3");
        Assert.AreEqual(6, PlayerStats.From(d).MaxHealth);
    }

    [Test]
    public void Stats_ReflectSkillsAndAbilities()
    {
        var d = new SaveData();
        PlayerStats fresh = PlayerStats.From(d);
        Assert.AreEqual(1f, fresh.PostureMultiplier);
        Assert.IsFalse(fresh.HasFireball);
        Assert.AreEqual(3, fresh.MendCost);

        d.Skills.AddRange(new[] { "keen_edge", "kindling", "warm_heart", "thick_cloak" });
        d.GrantAbility(Ability.Fireball);
        d.DragonStage = 7;
        PlayerStats s = PlayerStats.From(d);
        Assert.AreEqual(1.3f, s.PostureMultiplier, 1e-4);
        Assert.AreEqual(7, s.MaxEmber);
        Assert.AreEqual(2, s.MendCost);
        Assert.IsTrue(s.HasFireball);
        Assert.AreEqual(3, s.DragonStage);   // clamped
        Assert.AreEqual(1, s.ReduceDamage(1));
        Assert.AreEqual(2, s.ReduceDamage(3));
        Assert.AreEqual(1, PlayerStats.From(null).DragonStage);
    }
}
