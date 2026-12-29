using NUnit.Framework;

public class ShowcaseTests
{
    [Test]
    public void Parse_ReadsShotSettingsAndInputs()
    {
        ShowcaseScript s = ShowcaseScript.Parse(@"
# comment
shot fight
room Forest_02
at 18 3
dragon 2
zoom 5
hud off
face left
seconds 6
at 1.5 attack
at 0.2 move 1 0
at 1.0 jump
at 1.4 release jump
end");
        Assert.IsTrue(s.IsValid, string.Join("; ", s.Errors));
        ShowcaseScript.Shot shot = s.Shots[0];
        Assert.AreEqual("fight", shot.Name);
        Assert.AreEqual("Forest_02", shot.Room);
        Assert.IsTrue(shot.HasPosition);
        Assert.AreEqual(18f, shot.PosX);
        Assert.AreEqual(2, shot.Dragon);
        Assert.IsFalse(shot.Hud);
        Assert.AreEqual(-1f, shot.Facing);
        Assert.AreEqual(4, shot.Inputs.Count);
        Assert.AreEqual("move", shot.Inputs[0].Action, "inputs are sorted by time");
        Assert.AreEqual(1f, shot.Inputs[0].X);
        Assert.AreEqual("release", shot.Inputs[2].Action);
    }

    [Test]
    public void Parse_ReportsMistakes()
    {
        ShowcaseScript s = ShowcaseScript.Parse("room Hut\nshot a\nseconds x\nwobble\nshot b\nroom Hut");
        Assert.IsFalse(s.IsValid);
        Assert.AreEqual(4, s.Errors.Count, string.Join("; ", s.Errors));   // room before shot, bad number, unknown key, shot a has no room
    }
}
