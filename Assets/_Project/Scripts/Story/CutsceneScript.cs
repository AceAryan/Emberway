using System;
using System.Collections.Generic;
using System.Globalization;

// A cutscene as text (Resources/Cutscenes/<id>.txt), parsed here (pure C#, tested in CutsceneTests):
//
//   # comment
//   [vista] from 0.05 0.03 1.15 to -0.03 0 1.02     <- a shot: picture cut_vista, drifting between two framings
//   At the edge of the Emberway wood...             <- one caption page per line
//   Mira has lived there...
//
// Framing = pan x, pan y (fractions of the picture size) and zoom (1 = fills the screen).
// "from ... to ..." is optional (default: a slow push-in).
public class CutsceneScript
{
    public struct Framing
    {
        public float X, Y, Zoom;
        public Framing(float x, float y, float zoom) { X = x; Y = y; Zoom = zoom; }
    }

    public class Shot
    {
        public string Image;
        public Framing From = new Framing(0f, 0f, 1.08f);
        public Framing To = new Framing(0f, 0f, 1f);
        public readonly List<string> Captions = new List<string>();
    }

    public readonly List<Shot> Shots = new List<Shot>();
    public readonly List<string> Errors = new List<string>();
    public bool IsValid => Errors.Count == 0 && Shots.Count > 0;

    public static CutsceneScript Parse(string text)
    {
        var script = new CutsceneScript();
        string[] lines = (text ?? "").Replace("\r\n", "\n").Split('\n');
        Shot shot = null;
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            if (line.StartsWith("["))
            {
                shot = script.ParseShot(line, i + 1);
                if (shot != null) script.Shots.Add(shot);
                continue;
            }
            if (shot == null)
            {
                script.Errors.Add($"line {i + 1}: caption before the first [shot]");
                continue;
            }
            shot.Captions.Add(line.Replace("\n", "\n"));
        }
        if (script.Shots.Count == 0) script.Errors.Add("no shots");
        foreach (Shot s in script.Shots)
            if (s.Captions.Count == 0) script.Errors.Add($"shot [{s.Image}] has no captions");
        return script;
    }

    private Shot ParseShot(string line, int lineNo)
    {
        int close = line.IndexOf(']');
        if (close <= 1)
        {
            Errors.Add($"line {lineNo}: expected [image]");
            return null;
        }
        var shot = new Shot { Image = line.Substring(1, close - 1).Trim() };
        string rest = line.Substring(close + 1).Trim();
        if (rest.Length == 0) return shot;

        string[] t = rest.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (t.Length != 8 || t[0] != "from" || t[4] != "to"
            || !TryFraming(t, 1, out shot.From) || !TryFraming(t, 5, out shot.To))
        {
            Errors.Add($"line {lineNo}: expected 'from <x> <y> <zoom> to <x> <y> <zoom>'");
            return shot;
        }
        return shot;
    }

    private static bool TryFraming(string[] t, int i, out Framing f)
    {
        f = default;
        if (!F(t[i], out float x) || !F(t[i + 1], out float y) || !F(t[i + 2], out float z) || z <= 0f) return false;
        f = new Framing(x, y, z);
        return true;
    }

    private static bool F(string s, out float v) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);

    // How long a caption stays up when the player doesn't press anything (reading time).
    public static float ReadingTime(string caption) => 2.2f + (caption?.Length ?? 0) / 15f;
}
