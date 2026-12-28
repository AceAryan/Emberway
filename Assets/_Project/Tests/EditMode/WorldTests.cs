using System.IO;
using NUnit.Framework;

// Phase 5: room layout parsing and the save system.
// Note: the Save* tests use JsonUtility (native Unity code), so run them in Unity's Test Runner.
public class WorldTests
{
    private const string Sample =
        "# test room\n" +
        "name: Test\n" +
        "background: 1b2b28\n" +
        "door A: Left B\n" +
        "door B: Down A\n" +
        "sign 1: Hello\\nworld\n" +
        "---\n" +
        "....1...\n" +
        "A.......\n" +
        "A..@..h.\n" +
        "###BB###\n";

    // ---------------- RoomLayout ----------------

    [Test]
    public void Layout_ParsesHeaderAndSize()
    {
        RoomLayout l = RoomLayout.Parse(Sample);
        Assert.IsTrue(l.IsValid, string.Join("; ", l.Errors));
        Assert.AreEqual("Test", l.Name);
        Assert.AreEqual("1b2b28", l.Background);
        Assert.AreEqual(8, l.Width);
        Assert.AreEqual(4, l.Height);
        Assert.AreEqual("Hello\nworld", l.Signs['1']);
    }

    [Test]
    public void Layout_ParsesNotices()
    {
        RoomLayout l = RoomLayout.Parse("name: N\nnotice 2: ~Hunters!\n---\n.2.\n###\n");
        Assert.IsTrue(l.IsValid, string.Join("; ", l.Errors));
        Assert.AreEqual("~Hunters!", l.Notices['2']);
        Assert.IsFalse(l.Signs.ContainsKey('2'));
    }

    [Test]
    public void Layout_DigitWithoutSignOrNotice_IsAnError()
    {
        RoomLayout l = RoomLayout.Parse("name: N\n---\n.3.\n###\n");
        Assert.IsFalse(l.IsValid);
    }

    [Test]
    public void Layout_DigitCannotBeSignAndNotice()
    {
        RoomLayout l = RoomLayout.Parse("name: N\nsign 1: a\nnotice 1: b\n---\n.1.\n###\n");
        Assert.IsFalse(l.IsValid);
    }

    [TestCase("~A thought", NoticeStyle.Story, "A thought")]
    [TestCase("! Watch out", NoticeStyle.Alert, "Watch out")]
    [TestCase("SPACE: jump", NoticeStyle.Tutorial, "SPACE: jump")]
    public void NoticeStyle_FromPrefix(string raw, NoticeStyle style, string text)
    {
        Assert.AreEqual(style, NoticeZone.ParseStyle(ref raw));
        Assert.AreEqual(text, raw);
    }

    [Test]
    public void Layout_FirstTextRowIsTheTop()
    {
        RoomLayout l = RoomLayout.Parse(Sample);
        Assert.AreEqual('#', l.At(0, 0), "bottom row");
        Assert.AreEqual('1', l.At(4, 3), "top row");
        Assert.AreEqual('@', l.At(3, 1));
        Assert.AreEqual('.', l.At(-1, 0), "outside = air");
    }

    [Test]
    public void Layout_DoorsGetEdgeTargetAndRect()
    {
        RoomLayout l = RoomLayout.Parse(Sample);
        RoomLayout.Door a = l.FindDoor('A');
        Assert.AreEqual(RoomLayout.Edge.Left, a.Edge);
        Assert.AreEqual("Left", a.TargetRoom);
        Assert.AreEqual('B', a.TargetDoor);
        Assert.AreEqual(1, a.MinY);
        Assert.AreEqual(2, a.MaxY);
        RoomLayout.Door b = l.FindDoor('B');
        Assert.AreEqual(RoomLayout.Edge.Bottom, b.Edge);
        Assert.AreEqual(3, b.MinX);
        Assert.AreEqual(4, b.MaxX);
    }

    [Test]
    public void Layout_ReportsUndeclaredDoorAndUnknownTile()
    {
        RoomLayout l = RoomLayout.Parse("name: X\n---\nC..\n#?#\n");
        Assert.IsFalse(l.IsValid);
        Assert.IsTrue(l.Errors.Exists(e => e.Contains("door C")));
        Assert.IsTrue(l.Errors.Exists(e => e.Contains("unknown tile '?'")));
    }

    [Test]
    public void Layout_DoorMustTouchTheEdge()
    {
        RoomLayout l = RoomLayout.Parse("name: X\ndoor A: Y A\n---\n...\n.A.\n###\n");
        Assert.IsTrue(l.Errors.Exists(e => e.Contains("edge")));
    }

    [Test]
    public void Layout_GroundMask_OpenSidesOnly()
    {
        RoomLayout l = RoomLayout.Parse("name: X\n---\n.....\n.#...\n#####\n");
        Assert.AreEqual(1 | 2 | 4, l.GroundMask(1, 1), "pillar: open top, left, right");
        Assert.AreEqual(1, l.GroundMask(3, 0), "floor: open top; bottom/sides at the border count as solid");
        Assert.AreEqual(0, l.GroundMask(1, 0), "buried under the pillar");
    }

    [Test]
    public void Layout_ParsesHexColour()
    {
        Assert.IsTrue(RoomLayout.TryParseHex("ff8000", out float r, out float g, out float b));
        Assert.AreEqual(1f, r, 1e-4f);
        Assert.AreEqual(128f / 255f, g, 1e-4f);
        Assert.AreEqual(0f, b, 1e-4f);
        Assert.IsFalse(RoomLayout.TryParseHex("xyz", out _, out _, out _));
    }

    // ---------------- SaveData (pure) ----------------

    [Test]
    public void SaveData_FlagsAndHearths()
    {
        var d = new SaveData();
        Assert.IsFalse(d.HasHearth);
        Assert.IsTrue(d.SetFlag(WorldFlags.DragonRescued));
        Assert.IsFalse(d.SetFlag(WorldFlags.DragonRescued), "second time is not new");
        d.RestAt("Hut", "hut_hearth");
        Assert.IsTrue(d.HasHearth);
        Assert.IsTrue(d.IsHearthLit("hut_hearth"));
        d.RestAt("Hut", "hut_hearth");
        Assert.AreEqual(1, d.LitHearths.Count, "no duplicates");
    }

    // ---------------- SaveSerializer / SaveStore (JsonUtility: Unity Test Runner only) ----------------

    [Test]
    public void Save_RoundTrip()
    {
        var d = new SaveData { PlayTime = 12.5f };
        d.RestAt("Forest_02", "f2");
        d.SetFlag("x");
        SaveData back = SaveSerializer.FromJson(SaveSerializer.ToJson(d));
        Assert.AreEqual("Forest_02", back.HearthRoom);
        Assert.AreEqual("f2", back.HearthId);
        Assert.IsTrue(back.HasFlag("x"));
        Assert.AreEqual(12.5f, back.PlayTime, 1e-4f);
    }

    [Test]
    public void Save_RejectsGarbageAndFutureVersions()
    {
        Assert.IsNull(SaveSerializer.FromJson(""));
        Assert.IsNull(SaveSerializer.FromJson("{ not json"));
        Assert.IsNull(SaveSerializer.FromJson("{\"Version\": 999}"));
    }

    [Test]
    public void SaveStore_WritesReadsAndFallsBackToBackup()
    {
        string dir = Path.Combine(Path.GetTempPath(), "emberway_test_" + System.Guid.NewGuid().ToString("N"));
        try
        {
            var store = new SaveStore(dir);
            Assert.IsNull(store.Read(0));
            var first = new SaveData();
            first.RestAt("Hut", "a");
            store.Write(0, first);
            var second = new SaveData();
            second.RestAt("Forest_01", "b");
            store.Write(0, second);                       // first becomes the .bak
            Assert.AreEqual("b", store.Read(0).HearthId);

            File.WriteAllText(store.PathFor(0), "{ corrupt");
            Assert.AreEqual("a", store.Read(0).HearthId, "corrupt save -> backup");

            store.Delete(0);
            Assert.IsFalse(store.Exists(0));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Test]   // JsonUtility: Unity's runner only
    public void Save_MigratesVersion1()
    {
        SaveData d = SaveSerializer.FromJson("{\"Version\": 1, \"HearthRoom\": \"Hut\", \"HearthId\": \"hut_hearth\", \"Flags\": [\"dragon_rescued\"]}");
        Assert.IsNotNull(d);
        Assert.AreEqual(SaveData.CurrentVersion, d.Version);
        Assert.AreEqual(1, d.DragonStage);
        Assert.AreEqual(0, d.Sparks);
        Assert.IsNotNull(d.Skills);
        Assert.IsTrue(d.HasFlag(WorldFlags.DragonRescued));
    }

    // ---------------- Phase 6 layout keys ----------------

    private const string Gated =
        "name: Gate\n" +
        "dark: yes\n" +
        "shrine: light\n" +
        "door A: Left B\n" +
        "gate A: light\n" +
        "---\n" +
        "A..%..+..$..o\n" +
        "#############\n";

    [Test]
    public void Layout_ParsesProgressionTilesAndGates()
    {
        RoomLayout l = RoomLayout.Parse(Gated);
        Assert.IsTrue(l.IsValid, string.Join("; ", l.Errors));
        Assert.IsTrue(l.Dark);
        Assert.AreEqual("light", l.Shrine);
        Assert.AreEqual("light", l.FindDoor('A').Requires);
        Assert.AreEqual('%', l.At(3, 1));
        Assert.AreEqual('o', l.At(12, 1));
    }

    [Test]
    public void Layout_RejectsBadGatesAndShrines()
    {
        Assert.IsFalse(RoomLayout.Parse(Gated.Replace("gate A: light", "gate A: teleport")).IsValid);
        Assert.IsFalse(RoomLayout.Parse(Gated.Replace("gate A: light", "gate B: light")).IsValid);
        Assert.IsFalse(RoomLayout.Parse(Gated.Replace("shrine: light\n", "")).IsValid);
    }

    [Test]
    public void Requirements_AbilitiesAndFlags()
    {
        var d = new SaveData();
        Assert.IsTrue(RoomLayout.IsMet("", d));
        Assert.IsFalse(RoomLayout.IsMet("light", d));
        Assert.IsFalse(RoomLayout.IsMet("flag:boss_hunters", d));
        d.GrantAbility(Ability.CandleLight);
        d.SetFlag("boss_hunters");
        Assert.IsTrue(RoomLayout.IsMet("light", d));
        Assert.IsTrue(RoomLayout.IsMet("flag:boss_hunters", d));
        Assert.IsFalse(RoomLayout.IsMet("light", null));
    }

    private const string Arena = "name: Gloom_Boss\nbiome: gloom\nboss: gloom\ndoor A: Gloom_07 B\n---\n" +
                                 "#........#\n" +
                                 "A....x...#\n" +
                                 "##########\n";

    [Test]
    public void Layout_ParsesBiomeAndBoss()
    {
        RoomLayout l = RoomLayout.Parse(Arena);
        Assert.IsTrue(l.IsValid, string.Join("; ", l.Errors));
        Assert.AreEqual("gloom", l.Biome);
        Assert.AreEqual("cave", l.Ambience, "biome picks the default ambience");
        Assert.AreEqual("gloom", l.Boss);
        CollectionAssert.AreEqual(new[] { (5, 1) }, l.BossCells());
        Assert.AreEqual("forest", RoomLayout.Parse(Arena.Replace("biome: gloom\n", "").Replace("boss: gloom\n", "boss: hunters\n")).Ambience);
    }

    [Test]
    public void Layout_RejectsBadBiomeAndBoss()
    {
        Assert.IsFalse(RoomLayout.Parse(Arena.Replace("biome: gloom", "biome: moon")).IsValid);
        Assert.IsFalse(RoomLayout.Parse(Arena.Replace("boss: gloom", "boss: dragon")).IsValid);
        Assert.IsFalse(RoomLayout.Parse(Arena.Replace("boss: gloom\n", "")).IsValid, "x without a boss");
        Assert.IsFalse(RoomLayout.Parse(Arena.Replace("A....x...#", "A........#")).IsValid, "boss without x");
    }

    // Every shipped room parses, and every door leads to a room that has the matching door back.
    [Test]
    public void AllRooms_AreValidAndLinked()
    {
        string dir = FindRoomsFolder();
        if (dir == null) Assert.Ignore("rooms folder not found from " + System.IO.Directory.GetCurrentDirectory());
        var layouts = new System.Collections.Generic.Dictionary<string, RoomLayout>();
        var errors = new System.Collections.Generic.List<string>();
        foreach (string file in System.IO.Directory.GetFiles(dir, "*.txt"))
        {
            RoomLayout l = RoomLayout.Parse(System.IO.File.ReadAllText(file));
            string fileName = System.IO.Path.GetFileNameWithoutExtension(file);
            if (!l.IsValid) errors.Add(fileName + ": " + string.Join("; ", l.Errors));
            else if (l.Name != fileName) errors.Add(fileName + ": name is " + l.Name);
            layouts[fileName] = l;
        }
        foreach (RoomLayout l in layouts.Values)
            foreach (RoomLayout.Door d in l.Doors)
            {
                if (!layouts.TryGetValue(d.TargetRoom, out RoomLayout t)) { errors.Add($"{l.Name} {d.Letter} -> missing room {d.TargetRoom}"); continue; }
                RoomLayout.Door back = t.FindDoor(d.TargetDoor);
                if (back == null) errors.Add($"{l.Name} {d.Letter} -> {d.TargetRoom} has no door {d.TargetDoor}");
                else if (back.TargetRoom != l.Name || back.TargetDoor != d.Letter) errors.Add($"{l.Name} {d.Letter} -> {d.TargetRoom} {d.TargetDoor} does not lead back");
            }
        Assert.IsEmpty(errors, string.Join("\n", errors));

        // ...and they fit together on the world map: everything reachable from the Hut, nothing overlapping.
        var problems = new System.Collections.Generic.List<string>();
        WorldAtlas.Layout(layouts, "Hut", problems);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    private static string FindRoomsFolder()
    {
        string d = System.IO.Directory.GetCurrentDirectory();
        for (int i = 0; i < 6 && d != null; i++)
        {
            string p = System.IO.Path.Combine(d, "Assets", "_Project", "World", "Rooms");
            if (System.IO.Directory.Exists(p)) return p;
            d = System.IO.Path.GetDirectoryName(d);
        }
        return null;
    }
}
