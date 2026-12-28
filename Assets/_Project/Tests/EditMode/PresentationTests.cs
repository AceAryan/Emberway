using System.Collections.Generic;
using NUnit.Framework;

public class PresentationTests
{
    [Test]
    public void Settings_StepsClampAndRound()
    {
        Assert.AreEqual(1f, GameSettings.Step(0.95f, 1), 1e-5);
        Assert.AreEqual(0f, GameSettings.Step(0.05f, -1), 1e-5);
        Assert.AreEqual(0.7f, GameSettings.Step(0.6f, 1), 1e-5);
        Assert.AreEqual(2, GameSettings.StepShake(2, 1));
        Assert.AreEqual(0, GameSettings.StepShake(0, -1));
        var s = new GameSettings { Master = 3f, Music = -1f, Shake = 9, Bindings = null }.Sanitized();
        Assert.AreEqual(1f, s.Master);
        Assert.AreEqual(0f, s.Music);
        Assert.AreEqual(2, s.Shake);
        Assert.AreEqual("", s.Bindings);
        Assert.AreEqual(0.5f, new GameSettings { Shake = 1 }.ShakeIntensity);
    }

    [Test]
    public void SlotSummary_DescribesSaves()
    {
        Assert.AreEqual("Empty", SlotSummary.Title(null));
        Assert.AreEqual("12m", SlotSummary.FormatTime(12 * 60 + 30));
        Assert.AreEqual("1h 05m", SlotSummary.FormatTime(65 * 60));
        var d = new SaveData();
        Assert.AreEqual("Whispering Forest", SlotSummary.Title(d));
        d.RestAt("Gloom_06", "Gloom_06_hearth");
        Assert.AreEqual("Gloom Hollows", SlotSummary.Title(d));
        d.NewGamePlus = 1;
        StringAssert.Contains("NG+", SlotSummary.Title(d));
        StringAssert.Contains("1 hearths", SlotSummary.Detail(d));
    }

    [Test]
    public void Atlas_PlacesNeighboursAtTheirDoors()
    {
        var a = RoomLayout.Parse("name: A\ndoor B: B A\n---\n#####\n#...B\n#...B\n#####");
        var b = RoomLayout.Parse("name: B\ndoor A: A B\ndoor C: C A\n---\n###CC#\n#....#\n#....#\nA....#\nA....#\n######");
        var c = RoomLayout.Parse("name: C\ndoor A: B C\n---\n####\n#..#\n#..#\n#AA#");
        Assert.IsTrue(a.IsValid, string.Join(";", a.Errors));
        Assert.IsTrue(b.IsValid, string.Join(";", b.Errors));
        Assert.IsTrue(c.IsValid, string.Join(";", c.Errors));
        var rooms = new Dictionary<string, RoomLayout> { ["A"] = a, ["B"] = b, ["C"] = c };
        var problems = new List<string>();
        var map = WorldAtlas.Layout(rooms, "A", problems);
        Assert.IsEmpty(problems, string.Join("; ", problems));
        Assert.AreEqual(5, map["B"].X);                 // right of A
        Assert.AreEqual(map["A"].Y + 1 - 1, map["B"].Y);  // A's door rows 1-2, B's door rows 1-2
        Assert.AreEqual(map["B"].YMax, map["C"].Y);     // C above B
        Assert.AreEqual(map["B"].X + 3 - 1, map["C"].X); // B's top door at x 3, C's bottom door at x 1
    }

    [Test]
    public void Atlas_RegionNames()
    {
        Assert.AreEqual("Gloom Hollows", WorldAtlas.RegionOf("Gloom_Boss"));
        Assert.AreEqual("Cinder Heights", WorldAtlas.RegionOf("Cinder_03"));
        Assert.AreEqual("Realm Gateway", WorldAtlas.RegionOf("Gateway_02"));
        Assert.AreEqual("Whispering Forest", WorldAtlas.RegionOf("Clearing"));
    }
}
