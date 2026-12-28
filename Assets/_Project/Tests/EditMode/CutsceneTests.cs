using NUnit.Framework;

// Cutscene script parsing (Story/CutsceneScript).
public class CutsceneTests
{
    [Test]
    public void ParsesShotsFramingAndCaptions()
    {
        CutsceneScript s = CutsceneScript.Parse(
            "# comment\n[vista] from 0.05 0.03 1.15 to -0.03 0 1.02\nFirst line.\nSecond line.\n\n[door]\nOnly one.\n");
        Assert.IsTrue(s.IsValid, string.Join("; ", s.Errors));
        Assert.AreEqual(2, s.Shots.Count);
        Assert.AreEqual("vista", s.Shots[0].Image);
        Assert.AreEqual(1.15f, s.Shots[0].From.Zoom, 1e-5f);
        Assert.AreEqual(-0.03f, s.Shots[0].To.X, 1e-5f);
        Assert.AreEqual(2, s.Shots[0].Captions.Count);
        Assert.AreEqual(1f, s.Shots[1].To.Zoom, 1e-5f, "default framing");
    }

    [Test]
    public void CaptionBeforeAnyShot_IsAnError()
    {
        Assert.IsFalse(CutsceneScript.Parse("Hello\n[vista]\nHi\n").IsValid);
    }

    [Test]
    public void ShotWithoutCaptions_IsAnError()
    {
        Assert.IsFalse(CutsceneScript.Parse("[vista]\n[door]\nHi\n").IsValid);
    }

    [Test]
    public void BadFraming_IsAnError()
    {
        Assert.IsFalse(CutsceneScript.Parse("[vista] from 1 2 to 3\nHi\n").IsValid);
    }

    [Test]
    public void LongerCaptions_StayUpLonger()
    {
        Assert.Greater(CutsceneScript.ReadingTime(new string('a', 80)), CutsceneScript.ReadingTime("Hi"));
    }

    [Test]
    public void ShippedScripts_AreValid()
    {
        foreach (string id in new[] { "prologue", "hunters", "freed" })
        {
            string path = System.IO.Path.Combine("Assets/_Project/Resources/Cutscenes", id + ".txt");
            CutsceneScript s = CutsceneScript.Parse(System.IO.File.ReadAllText(path));
            Assert.IsTrue(s.IsValid, id + ": " + string.Join("; ", s.Errors));
            foreach (CutsceneScript.Shot shot in s.Shots)
            {
                string pic = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path), "cut_" + shot.Image + ".png");
                Assert.IsTrue(System.IO.File.Exists(pic), $"{id}: missing picture {pic}");
            }
        }
    }

    [Test]
    public void ParsesEffectsAndTransitions()
    {
        CutsceneScript s = CutsceneScript.Parse(
            "[hunters] from 0 0 1.1 to 0 0 1\ntransition: flash\nfx: embers 160 128\nfx: glow 160 128 40 ember\nfx: blink\nHi\n");
        Assert.IsTrue(s.IsValid, string.Join(";", s.Errors));
        CutsceneScript.Shot shot = s.Shots[0];
        Assert.AreEqual(CutsceneScript.Transition.Flash, shot.In);
        Assert.AreEqual(3, shot.Effects.Count);
        Assert.AreEqual("glow", shot.Effects[1].Kind);
        Assert.AreEqual("ember", shot.Effects[1].Color);
        Assert.AreEqual(40f, shot.Effects[1].Arg(2, 0f));
        Assert.AreEqual(1, shot.Captions.Count, "fx lines are not captions");
    }

    [Test]
    public void BadEffects_AreErrors()
    {
        Assert.IsFalse(CutsceneScript.Parse("[a]\nfx: lasers\nHi\n").IsValid);
        Assert.IsFalse(CutsceneScript.Parse("[a]\nfx: embers 1\nHi\n").IsValid);
        Assert.IsFalse(CutsceneScript.Parse("[a]\ntransition: wipe\nHi\n").IsValid);
    }
}
