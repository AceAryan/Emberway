using System.IO;
using NUnit.Framework;

public class DialogueTests
{
    [Test]
    public void Parse_ReadsSpeakersAndLines()
    {
        var s = DialogueScript.Parse("# hi\nmira: Hello there.\n\nDragon: *chirp*\\n(again)\n");
        Assert.IsTrue(s.IsValid, string.Join("; ", s.Errors));
        Assert.AreEqual(2, s.Lines.Count);
        Assert.AreEqual("mira", s.Lines[0].Speaker);
        Assert.AreEqual("dragon", s.Lines[1].Speaker);
        Assert.AreEqual("*chirp*\n(again)", s.Lines[1].Text);
    }

    [Test]
    public void Parse_RejectsUnknownSpeakersAndEmptyScripts()
    {
        Assert.IsFalse(DialogueScript.Parse("bob: hi").IsValid);
        Assert.IsFalse(DialogueScript.Parse("mira:").IsValid);
        Assert.IsFalse(DialogueScript.Parse("no colon here").IsValid);
        Assert.IsFalse(DialogueScript.Parse("# only a comment").IsValid);
    }

    [Test]
    public void Layout_ParsesTalkZones()
    {
        var l = RoomLayout.Parse("name: R\ntalk 3: gloom_enter\n---\n#....#\n#.3..#\n######");
        Assert.IsTrue(l.IsValid, string.Join("; ", l.Errors));
        Assert.AreEqual("gloom_enter", l.Talks['3']);
        Assert.IsFalse(RoomLayout.Parse("name: R\ntalk 3: gloom_enter\nnotice 3: hi\n---\n#.3.#\n#####").IsValid);
        Assert.IsTrue(RoomLayout.Parse("name: R\n---\n#.=.#\n#####").IsValid);
    }

    // Every shipped conversation parses, every speaker has a portrait, and every room's "talk" points at one.
    [Test]
    public void ShippedDialogue_IsValidAndReferenced()
    {
        string project = FindProject();
        if (project == null) Assert.Ignore("project folder not found");
        string dialogue = Path.Combine(project, "Assets", "_Project", "Resources", "Dialogue");
        var errors = new System.Collections.Generic.List<string>();
        foreach (string file in Directory.GetFiles(dialogue, "*.txt"))
        {
            DialogueScript s = DialogueScript.Parse(File.ReadAllText(file));
            if (!s.IsValid) errors.Add(Path.GetFileName(file) + ": " + string.Join("; ", s.Errors));
        }
        foreach (Speaker sp in Speakers.All)
            if (sp.Portrait.Length > 0 && !File.Exists(Path.Combine(project, "Assets", "_Project", "Resources", "Portraits", $"portrait_{sp.Portrait}.png")))
                errors.Add($"speaker {sp.Id}: no portrait_{sp.Portrait}.png");
        foreach (string room in Directory.GetFiles(Path.Combine(project, "Assets", "_Project", "World", "Rooms"), "*.txt"))
        {
            RoomLayout l = RoomLayout.Parse(File.ReadAllText(room));
            foreach (string talk in l.Talks.Values)
                if (!File.Exists(Path.Combine(dialogue, talk + ".txt"))) errors.Add($"{Path.GetFileName(room)}: talk '{talk}' has no Dialogue/{talk}.txt");
        }
        Assert.IsEmpty(errors, string.Join("\n", errors));
    }

    [Test]
    public void ShippedCutscenes_AreValid()
    {
        string project = FindProject();
        if (project == null) Assert.Ignore("project folder not found");
        string dir = Path.Combine(project, "Assets", "_Project", "Resources", "Cutscenes");
        var errors = new System.Collections.Generic.List<string>();
        foreach (string file in Directory.GetFiles(dir, "*.txt"))
        {
            CutsceneScript s = CutsceneScript.Parse(File.ReadAllText(file));
            if (!s.IsValid) errors.Add(Path.GetFileName(file) + ": " + string.Join("; ", s.Errors));
            else
                foreach (CutsceneScript.Shot shot in s.Shots)
                    if (!File.Exists(Path.Combine(dir, "cut_" + shot.Image + ".png"))) errors.Add($"{Path.GetFileName(file)}: no cut_{shot.Image}.png");
        }
        Assert.IsEmpty(errors, string.Join("\n", errors));
    }

    private static string FindProject()
    {
        string d = Directory.GetCurrentDirectory();
        for (int i = 0; i < 6 && d != null; i++)
        {
            if (Directory.Exists(Path.Combine(d, "Assets", "_Project"))) return d;
            d = Path.GetDirectoryName(d);
        }
        return null;
    }
}
