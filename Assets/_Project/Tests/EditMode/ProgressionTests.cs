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
        Assert.AreEqual(SkillStatus.NeedsSkill, SkillTree.StatusOf(d, "blaze"));
        d.Skills.Add("dragons_gift");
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
        Assert.AreEqual(SkillStatus.NeedsStage, SkillTree.TryBuy(d, "riposte"));
        d.DragonStage = 2;
        Assert.AreEqual(SkillStatus.TooExpensive, SkillTree.TryBuy(d, "riposte"));
    }

    [Test]
    public void Catalog_RequirementsExistAndIdsAreUnique()
    {
        var ids = new System.Collections.Generic.HashSet<string>();
        foreach (SkillDef s in SkillCatalog.All)
        {
            Assert.IsTrue(ids.Add(s.Id), "duplicate " + s.Id);
            if (s.Parents != null)
                foreach (string p in s.Parents)
                {
                    SkillDef parent = SkillCatalog.Find(p);
                    Assert.IsNotNull(parent, s.Id + " requires unknown " + p);
                    Assert.AreEqual(s.Branch, parent.Branch, s.Id + ": parents stay in the same tree (refunds rely on it)");
                    Assert.Less(parent.Tier, s.Tier, s.Id + ": parents sit on an earlier tier");
                }
            else Assert.AreEqual(0, s.Tier, s.Id + ": only tier 0 skills are roots");
            Assert.Greater(s.Cost, 0);
        }
        Assert.AreEqual(22, SkillCatalog.All.Length);
        foreach (SkillBranch b in SkillCatalog.Trees)
        {
            int capstones = 0;
            foreach (SkillDef s in SkillCatalog.InBranch(b)) if (s.Capstone) capstones++;
            Assert.AreEqual(1, capstones, b + " has one capstone");
        }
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

    // ---------------- 5.6 skill trees ----------------

    [Test]
    public void Tree_AnyParentUnlocks_SoThereAreSeveralPaths()
    {
        var d = new SaveData { Sparks = 1000 };
        Assert.AreEqual(SkillStatus.NeedsSkill, SkillTree.StatusOf(d, "ember_edge"));
        d.Skills.Add("quick_draw");
        Assert.AreEqual(SkillStatus.Available, SkillTree.StatusOf(d, "ember_edge"), "via Quick Draw");
        d.Skills.Clear();
        d.Skills.Add("keen_edge");
        Assert.AreEqual(SkillStatus.Available, SkillTree.StatusOf(d, "ember_edge"), "or via Keen Edge");
    }

    [Test]
    public void Tree_StageAndTreeGates()
    {
        var d = new SaveData { Sparks = 2000 };
        d.Skills.AddRange(new[] { "keen_edge", "heavy_finisher" });
        Assert.AreEqual(SkillStatus.NeedsStage, SkillTree.StatusOf(d, "riposte"), "tier 3 waits for the dragon to grow");
        d.DragonStage = 2;
        Assert.AreEqual(SkillStatus.Owned, SkillTree.TryBuy(d, "riposte"));
        d.DragonStage = 3;
        Assert.AreEqual(SkillStatus.NeedsTree, SkillTree.StatusOf(d, "ember_blade"), "capstone needs 4 skills in the tree");
        d.Skills.Add("quick_draw");
        Assert.AreEqual(SkillStatus.Available, SkillTree.StatusOf(d, "ember_blade"));
    }

    [Test]
    public void Refund_OneTree_ReturnsItsSparksOnly()
    {
        var d = new SaveData { Sparks = 0 };
        d.Skills.AddRange(new[] { "keen_edge", "heavy_finisher", "steady_hand", "old_removed_skill" });
        Assert.AreEqual(90, SkillTree.RefundValue(d, SkillBranch.Blade));
        Assert.AreEqual(90, SkillTree.Refund(d, SkillBranch.Blade));
        Assert.AreEqual(90, d.Sparks);
        Assert.IsFalse(d.HasSkill("keen_edge"));
        Assert.IsTrue(d.HasSkill("steady_hand"), "other trees untouched");
        Assert.IsTrue(d.HasSkill("old_removed_skill"), "unknown ids kept");
        Assert.AreEqual(40, SkillTree.Refund(d));
        Assert.AreEqual(130, d.Sparks);
        Assert.AreEqual(0, SkillTree.Refund(d));
    }

    [Test]
    public void Stats_NewTreeSkills()
    {
        var d = new SaveData();
        d.Skills.AddRange(new[] { "quick_draw", "iron_stance", "light_feet", "counterweight", "dragons_gift", "ember_surge" });
        PlayerStats st = PlayerStats.From(d);
        Assert.AreEqual(0.8f, st.SwingRecovery, 1e-4f);
        Assert.AreEqual(0.7f, st.GuardFill, 1e-4f);
        Assert.AreEqual(0.7f, st.DashCooldown, 1e-4f);
        Assert.AreEqual(1.5f, st.ParryPosture, 1e-4f);
        Assert.AreEqual(1.25f, st.SparkMultiplier, 1e-4f);
        Assert.IsTrue(st.EmberSurge);
        PlayerStats none = PlayerStats.From(new SaveData());
        Assert.AreEqual(1f, none.SwingRecovery);
        Assert.AreEqual(1f, none.SparkMultiplier);
    }
}
