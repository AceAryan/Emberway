using System.Collections.Generic;
using System.Globalization;

// Trailer capture shot list (Tools/Trailer/shots.txt), parsed without Unity so it can be tested.
//
//   shot forest_run            starts a shot (name = output folder)
//   room Forest_02             room scene to load
//   at 8 3                     Mira's position in tiles from the room's bottom-left (omit = the room's spawn)
//   seconds 5                  length of the capture
//   preroll 1                  seconds to wait (not captured) after arriving, before input starts
//   dragon 2                   dragon stage 1..3 (0 = no dragon)
//   zoom 5.5                   camera orthographic size (omit = the room's)
//   hud off                    hide the HUD for this shot
//   face left                  initial facing
//   ability fireball           grant an ability (fireball, light, wings)
//   at 1.2 move 1 0            from 1.2 s: hold the stick (x y)
//   at 1.5 jump | release jump | attack | parry | dash | fireball
//   end
public class ShowcaseScript
{
    public class Input
    {
        public float Time;
        public string Action;   // move, jump, release, attack, parry, dash, fireball
        public float X, Y;      // move
    }

    public class Shot
    {
        public string Name = "";
        public string Room = "";
        public bool HasPosition;
        public float PosX, PosY;
        public float Seconds = 4f;
        public float Preroll = 1f;
        public int Dragon = 1;
        public float Zoom;      // 0 = keep
        public bool Hud = true;
        public float Facing = 1f;
        public readonly List<string> Abilities = new List<string>();
        public readonly List<Input> Inputs = new List<Input>();
    }

    public readonly List<Shot> Shots = new List<Shot>();
    public readonly List<string> Errors = new List<string>();
    public bool IsValid => Errors.Count == 0 && Shots.Count > 0;

    private static readonly HashSet<string> Actions = new HashSet<string> { "move", "jump", "release", "attack", "parry", "dash", "fireball" };

    public static ShowcaseScript Parse(string text)
    {
        var script = new ShowcaseScript();
        Shot shot = null;
        string[] lines = (text ?? "").Replace("\r", "").Split('\n');
        for (int n = 0; n < lines.Length; n++)
        {
            string line = lines[n];
            int hash = line.IndexOf('#');
            if (hash >= 0) line = line.Substring(0, hash);
            string[] w = line.Trim().Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (w.Length == 0) continue;
            string where = $"line {n + 1}";
            string key = w[0].ToLowerInvariant();
            if (key == "shot")
            {
                shot = new Shot { Name = w.Length > 1 ? w[1] : "shot" + (script.Shots.Count + 1) };
                script.Shots.Add(shot);
                continue;
            }
            if (shot == null) { script.Errors.Add($"{where}: '{key}' before any 'shot'"); continue; }
            switch (key)
            {
                case "end": shot = null; break;
                case "room": if (w.Length > 1) shot.Room = w[1]; else script.Errors.Add($"{where}: room needs a name"); break;
                case "seconds": shot.Seconds = Num(w, 1, 4f, script, where); break;
                case "preroll": shot.Preroll = Num(w, 1, 1f, script, where); break;
                case "dragon": shot.Dragon = (int)Num(w, 1, 1f, script, where); break;
                case "zoom": shot.Zoom = Num(w, 1, 0f, script, where); break;
                case "hud": shot.Hud = w.Length < 2 || w[1] != "off"; break;
                case "face": shot.Facing = w.Length > 1 && w[1] == "left" ? -1f : 1f; break;
                case "ability": if (w.Length > 1) shot.Abilities.Add(w[1]); break;
                case "at":
                    if (w.Length >= 3 && !Actions.Contains(w[2].ToLowerInvariant()))
                    {
                        // "at X Y": the position (two numbers)
                        shot.HasPosition = true;
                        shot.PosX = Num(w, 1, 0f, script, where);
                        shot.PosY = Num(w, 2, 0f, script, where);
                        break;
                    }
                    if (w.Length < 3) { script.Errors.Add($"{where}: 'at' needs a time and an action, or x y"); break; }
                    var input = new Input { Time = Num(w, 1, 0f, script, where), Action = w[2].ToLowerInvariant() };
                    if (input.Action == "move") { input.X = Num(w, 3, 0f, script, where); input.Y = w.Length > 4 ? Num(w, 4, 0f, script, where) : 0f; }
                    if (input.Action == "release" && (w.Length < 4 || w[3] != "jump")) script.Errors.Add($"{where}: only 'release jump' is supported");
                    shot.Inputs.Add(input);
                    break;
                default: script.Errors.Add($"{where}: unknown '{key}'"); break;
            }
        }
        foreach (Shot s in script.Shots)
        {
            if (s.Room.Length == 0) script.Errors.Add($"shot {s.Name}: no room");
            s.Inputs.Sort((a, b) => a.Time.CompareTo(b.Time));
        }
        return script;
    }

    private static float Num(string[] w, int i, float fallback, ShowcaseScript script, string where)
    {
        if (i < w.Length && float.TryParse(w[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) return v;
        script.Errors.Add($"{where}: expected a number after '{w[0]}'");
        return fallback;
    }
}
