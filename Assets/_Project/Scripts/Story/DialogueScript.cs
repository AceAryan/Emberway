using System;
using System.Collections.Generic;

// Phase 9: a conversation as text (Resources/Dialogue/<id>.txt), parsed here (pure C#, tested in DialogueTests):
//
//   # comment
//   trapper: There she is!                 <- speaker id (Speakers catalog) : one page of text
//   mira: Let it go. It's only a baby.
//   dragon: *chirp!* (It hides behind your boots.)
//
// "\n" inside a line is a line break. Blank lines are ignored.
public class DialogueScript
{
    public struct Line
    {
        public string Speaker;
        public string Text;
    }

    public readonly List<Line> Lines = new List<Line>();
    public readonly List<string> Errors = new List<string>();
    public bool IsValid => Errors.Count == 0 && Lines.Count > 0;

    public static DialogueScript Parse(string text)
    {
        var script = new DialogueScript();
        string[] rows = (text ?? "").Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < rows.Length; i++)
        {
            string row = rows[i].Trim();
            if (row.Length == 0 || row.StartsWith("#")) continue;
            int colon = row.IndexOf(':');
            if (colon <= 0) { script.Errors.Add($"line {i + 1}: expected 'speaker: text'"); continue; }
            string speaker = row.Substring(0, colon).Trim().ToLowerInvariant();
            string said = row.Substring(colon + 1).Trim().Replace("\\n", "\n");
            if (Speakers.Find(speaker) == null) { script.Errors.Add($"line {i + 1}: unknown speaker '{speaker}'"); continue; }
            if (said.Length == 0) { script.Errors.Add($"line {i + 1}: '{speaker}' says nothing"); continue; }
            script.Lines.Add(new Line { Speaker = speaker, Text = said });
        }
        if (script.Lines.Count == 0 && script.Errors.Count == 0) script.Errors.Add("no lines");
        return script;
    }
}

// Who can speak: display name, portrait (Resources/Portraits/portrait_<id>), side of the box, voice blip, name colour.
public class Speaker
{
    public string Id, Name, Portrait, Voice, Color;
    public bool Right;
    public float Pitch = 1f;
}

public static class Speakers
{
    public static readonly Speaker[] All =
    {
        new Speaker { Id = "mira", Name = "Mira", Portrait = "mira", Voice = "talk_mira", Color = "ff9a3c" },
        new Speaker { Id = "dragon", Name = "Little dragon", Portrait = "dragon", Voice = "talk_dragon", Color = "ff6a5a", Right = true },
        new Speaker { Id = "trapper", Name = "Trapper", Portrait = "trapper", Voice = "talk_hunter", Color = "a8c87a", Right = true },
        new Speaker { Id = "gunner", Name = "Gunner", Portrait = "gunner", Voice = "talk_hunter", Color = "e0a070", Right = true, Pitch = 0.82f },
        new Speaker { Id = "mother", Name = "Dragon mother", Portrait = "mother", Voice = "talk_elder", Color = "ffd27a", Right = true, Pitch = 1.12f },
        new Speaker { Id = "father", Name = "Dragon father", Portrait = "father", Voice = "talk_elder", Color = "e8b860", Right = true, Pitch = 0.85f },
        new Speaker { Id = "warden", Name = "Ashen Warden", Portrait = "warden", Voice = "talk_warden", Color = "ff7a3a", Right = true },
        new Speaker { Id = "narrator", Name = "", Portrait = "", Voice = "", Color = "c8c8d0" },
    };

    public static Speaker Find(string id)
    {
        foreach (Speaker s in All) if (s.Id == id) return s;
        return null;
    }
}
