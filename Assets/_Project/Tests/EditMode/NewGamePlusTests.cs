using NUnit.Framework;

public class NewGamePlusTests
{
    private static SaveData Finished()
    {
        var d = new SaveData { Sparks = 120, PlayTime = 3600f, DragonStage = 3, HearthRoom = "Hut", HearthId = "hut_hearth" };
        d.SetFlag(WorldFlags.DragonRescued);
        d.SetFlag(WorldFlags.GameComplete);
        d.SetFlag(WorldFlags.Memento);
        d.GrantAbility(Ability.Fireball);
        d.Skills.Add("blade_1");
        d.Collect(SaveData.ShardPrefix + "Forest_02/a");
        d.Collect("Forest_02/jar");
        d.LitHearths.Add("hut_hearth");
        d.VisitedRooms.Add("Hut");
        return d;
    }

    [Test]
    public void CanBegin_OnlyAfterTheEndingWithTheMemento()
    {
        Assert.IsFalse(NewGamePlusRules.CanBegin(new SaveData()));
        Assert.IsTrue(NewGamePlusRules.CanBegin(Finished()));
    }

    [Test]
    public void Next_KeepsSkillsSparksShards_ResetsTheWorld()
    {
        SaveData done = Finished();
        SaveData next = NewGamePlusRules.Next(done);
        Assert.AreEqual(1, next.NewGamePlus);
        Assert.AreEqual(120, next.Sparks);
        Assert.AreEqual(3600f, next.PlayTime);
        CollectionAssert.AreEqual(done.Skills, next.Skills);
        Assert.AreEqual(1, next.HeartShards);
        Assert.IsFalse(next.IsCollected("Forest_02/jar"));
        Assert.IsEmpty(next.Flags);
        Assert.IsEmpty(next.Abilities);
        Assert.IsEmpty(next.LitHearths);
        Assert.AreEqual(1, next.DragonStage);
        Assert.IsFalse(next.HasHearth);
        Assert.AreNotSame(done.Skills, next.Skills);
        Assert.AreEqual(2, NewGamePlusRules.Next(next).NewGamePlus);
    }

    [Test]
    public void Multipliers_StartAtNgPlusOne_AndAreCapped()
    {
        Assert.AreEqual(1f, NewGamePlusRules.DamageMultiplier(0));
        Assert.AreEqual(1.5f, NewGamePlusRules.DamageMultiplier(1));
        Assert.AreEqual(2.5f, NewGamePlusRules.DamageMultiplier(50));
        Assert.AreEqual(1.3f, NewGamePlusRules.PostureMultiplier(1), 1e-5f);
        Assert.AreEqual(5, NewGamePlusRules.ScaleHealth(4, 1));
        Assert.AreEqual(2, NewGamePlusRules.ScaleHealth(2, 0));
    }

    [Test]
    public void DamageScaler_CarriesTheFraction()
    {
        var s = new DamageScaler();
        Assert.AreEqual(new[] { 1, 2, 1, 2 }, new[] { s.Scale(1, 1.5f), s.Scale(1, 1.5f), s.Scale(1, 1.5f), s.Scale(1, 1.5f) });
        Assert.AreEqual(3, new DamageScaler().Scale(2, 1.5f));
        Assert.AreEqual(1, new DamageScaler().Scale(1, 1f));
    }

    [Test]
    public void Layout_RemixCellsPairWithTheirEnemies()
    {
        var l = RoomLayout.Parse("name: R\nremix: t s\n---\n#?...#\n#..m?#\n######");
        Assert.IsTrue(l.IsValid, string.Join("; ", l.Errors));
        var cells = l.RemixCells();
        Assert.AreEqual(2, cells.Count);
        Assert.AreEqual((1, 2, 't'), cells[0]);
        Assert.AreEqual((4, 1, 's'), cells[1]);
        Assert.IsFalse(RoomLayout.Parse("name: R\nremix: t\n---\n#??#\n####").IsValid);
        Assert.IsFalse(RoomLayout.Parse("name: R\nremix: q\n---\n#?.#\n####").IsValid);
    }
}
