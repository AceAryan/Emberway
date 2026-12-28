using System;
using System.Collections.Generic;
using System.Globalization;

// A room described as text (Assets/_Project/World/Rooms/*.txt). Parsed here (pure C#, tested),
// turned into a scene by the editor's WorldBuilder.
//
//   # comment
//   name: Forest_01
//   background: 1b2b28              (optional camera colour, hex)
//   ambience: cave                  (optional sound bed, Resources/Audio/Ambience/amb_<name>; default forest)
//   light: c3d9f5 0.85              (optional global light colour + intensity; default per ambience)
//   door A: Hut B                   (letter A in the grid = door to room "Hut", arriving at its door B)
//   sign 1: Hold JUMP to jump higher      (digit 1 in the grid = a signpost with this text)
//   notice 2: Hunters!                    (digit 2 = an invisible zone: walking in shows an on-screen notice)
//   dark: yes                       (Phase 6: nearly black room; needs the dragon's Candle Light)
//   gate A: light                   (Phase 6: door A only opens with an ability (fireball/light/wings) or flag:<name>)
//   shrine: light                   (Phase 6: the ability the room's '$' shrine teaches)
//   biome: gloom                    (Phase 7: forest | gloom | cinder | gateway: tiles, backdrop, default ambience)
//   boss: hunters                   (Phase 7: boss arena; 'x' cells = where its fighters stand)
//   remix: t g h                    (Phase 10: the '?' cells, in reading order, hold these enemies in New Game+ only)
//   talk 3: gloom_enter             (Phase 9: digit 3 = an invisible zone that plays Resources/Dialogue/gloom_enter once per save)
//   ---
//   <grid, one character per 1x1 tile, top row first>
//
// Grid legend (see Docs/Systems/World.md):
//   . or space  air          #  ground            -  wooden platform      ^  thorns (hazard)
//   @  default spawn         *  hearth            &  captive-dragon spot  u  hut
//   |  tree                  !  far tree          b  bush                 1-9 sign / notice
//   h  hound                 t  trapper           g  gunner
//   %  bramble (burnable)    +  heart shard       $  ember shrine         o  spark jar
//   x  boss fighter          s  shellback beetle  v  cave bat             c  cinder spitter
//   =  the realm gate (Phase 9 finale)   m  the memento (Phase 10)   ?  New Game+ enemy (see remix:)
//   A-Z door cells (must be declared with "door X:" and touch the room's edge)
public class RoomLayout
{
    public enum Edge { Left, Right, Bottom, Top }

    public class Door
    {
        public char Letter;
        public string TargetRoom;
        public char TargetDoor;
        public Edge Edge;
        public int MinX, MinY, MaxX, MaxY;   // cells, y = 0 is the BOTTOM row
        public string Requires = "";         // "" = always open; ability id or "flag:<name>"
    }

    public string Name = "";
    public string Background = "";
    public string Ambience = "forest";
    public string Light = "";            // ambient light colour (hex); empty = the ambience's default
    public float LightIntensity = -1f;
    public bool Dark;
    public string Biome = "forest";
    public string Boss = "";
    public readonly List<char> Remix = new List<char>();          // Phase 10: enemy kinds for the '?' cells
    public const string RemixKinds = "htgsvc";                                     // boss id (BossCatalog), "" = none
    private bool _ambienceSet;
    public string Shrine = "";                                   // ability id taught by '$'
    public readonly Dictionary<char, string> Gates = new Dictionary<char, string>();   // door letter -> requirement
    public int Width, Height;
    public readonly List<Door> Doors = new List<Door>();
    public readonly Dictionary<char, string> Signs = new Dictionary<char, string>();
    public readonly Dictionary<char, string> Notices = new Dictionary<char, string>();
    public readonly Dictionary<char, string> Talks = new Dictionary<char, string>();   // digit -> dialogue id
    public readonly List<string> Errors = new List<string>();

    private char[,] _cells;

    public bool IsValid => Errors.Count == 0;

    // x from the left, y from the BOTTOM (Unity's world y goes up). Outside the grid = air.
    public char At(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height ? _cells[x, y] : '.';

    public bool IsSolid(int x, int y) => At(x, y) == '#';

    public Door FindDoor(char letter) => Doors.Find(d => d.Letter == letter);

    // Autotile mask for a ground cell: which sides are open (air). Bits: 1 top, 2 left, 4 right, 8 bottom.
    // Outside the room counts as solid, so ground running into the room's border has no edge drawn there.
    public int GroundMask(int x, int y)
    {
        int mask = 0;
        if (!SolidOrOutside(x, y + 1)) mask |= 1;
        if (!SolidOrOutside(x - 1, y)) mask |= 2;
        if (!SolidOrOutside(x + 1, y)) mask |= 4;
        if (!SolidOrOutside(x, y - 1)) mask |= 8;
        return mask;
    }

    private bool SolidOrOutside(int x, int y) => x < 0 || y < 0 || x >= Width || y >= Height || _cells[x, y] == '#';

    public static RoomLayout Parse(string text)
    {
        var layout = new RoomLayout();
        string[] lines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        int sep = Array.FindIndex(lines, l => l.Trim() == "---");
        if (sep < 0)
        {
            layout.Errors.Add("missing '---' line between header and grid");
            return layout;
        }

        var doorTargets = new Dictionary<char, (string room, char door)>();
        for (int i = 0; i < sep; i++)
            layout.ParseHeaderLine(lines[i].Trim(), i + 1, doorTargets);
        if (layout.Name.Length == 0) layout.Errors.Add("missing 'name:'");

        var rows = new List<string>();
        for (int i = sep + 1; i < lines.Length; i++) rows.Add(lines[i].TrimEnd());
        while (rows.Count > 0 && rows[rows.Count - 1].Length == 0) rows.RemoveAt(rows.Count - 1);
        layout.BuildGrid(rows);
        layout.CollectDoors(doorTargets);
        layout.CheckDigits();
        layout.CheckShrine();
        layout.CheckBoss();
        layout.CheckRemix();
        if (!layout._ambienceSet) layout.Ambience = DefaultAmbience(layout.Biome);
        return layout;
    }

    private void ParseHeaderLine(string line, int lineNo, Dictionary<char, (string, char)> doorTargets)
    {
        if (line.Length == 0 || line.StartsWith("#")) return;
        int colon = line.IndexOf(':');
        if (colon < 0)
        {
            Errors.Add($"line {lineNo}: expected 'key: value'");
            return;
        }
        string key = line.Substring(0, colon).Trim();
        string value = line.Substring(colon + 1).Trim();

        if (key == "name") Name = value;
        else if (key == "background") Background = value.TrimStart('#');
        else if (key == "ambience") { Ambience = value; _ambienceSet = true; }
        else if (key == "biome")
        {
            string b = value.ToLowerInvariant();
            if (Array.IndexOf(Biomes, b) >= 0) Biome = b;
            else Errors.Add($"line {lineNo}: unknown biome '{value}' ({string.Join(", ", Biomes)})");
        }
        else if (key == "boss")
        {
            if (BossCatalog.Find(value.Trim().ToLowerInvariant()) != null) Boss = value.Trim().ToLowerInvariant();
            else Errors.Add($"line {lineNo}: unknown boss '{value}'");
        }
        else if (key == "remix")
        {
            foreach (string k in value.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
                if (k.Length == 1 && RemixKinds.IndexOf(k[0]) >= 0) Remix.Add(k[0]);
                else Errors.Add($"line {lineNo}: remix enemy '{k}' must be one of {RemixKinds}");
        }
        else if (key == "dark") Dark = value.ToLowerInvariant() is "yes" or "true" or "1";
        else if (key == "shrine")
        {
            if (AbilityIds.TryParse(value, out _)) Shrine = value.Trim().ToLowerInvariant();
            else Errors.Add($"line {lineNo}: unknown ability '{value}' (fireball, light, wings)");
        }
        else if (key.StartsWith("gate ") && key.Length == 6 && char.IsUpper(key[5]))
        {
            string req = value.Trim();
            if (req.StartsWith("flag:") && req.Length > 5 || AbilityIds.TryParse(req, out _)) Gates[key[5]] = req.ToLowerInvariant().StartsWith("flag:") ? req : req.ToLowerInvariant();
            else Errors.Add($"line {lineNo}: gate must be 'gate X: <fireball|light|wings|flag:name>'");
        }
        else if (key == "light")
        {
            string[] parts = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2 && TryParseHex(parts[0], out _, out _, out _)
                && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float k))
            {
                Light = parts[0];
                LightIntensity = k;
            }
            else Errors.Add($"line {lineNo}: light must be 'light: <hex colour> <intensity>'");
        }
        else if (key.StartsWith("door ") && key.Length == 6 && char.IsUpper(key[5]))
        {
            string[] parts = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 || parts[1].Length != 1 || !char.IsUpper(parts[1][0]))
                Errors.Add($"line {lineNo}: door must be 'door X: <Room> <Y>'");
            else
                doorTargets[key[5]] = (parts[0], parts[1][0]);
        }
        else if (key.StartsWith("sign ") && key.Length == 6 && char.IsDigit(key[5]) && key[5] != '0')
            Signs[key[5]] = value.Replace("\\n", "\n");
        else if (key.StartsWith("notice ") && key.Length == 8 && char.IsDigit(key[7]) && key[7] != '0')
            Notices[key[7]] = value.Replace("\\n", "\n");
        else if (key.StartsWith("talk ") && key.Length == 6 && char.IsDigit(key[5]) && key[5] != '0')
        {
            if (value.Length == 0 || value.IndexOf(' ') >= 0) Errors.Add($"line {lineNo}: talk must be 'talk N: <dialogue id>'");
            else Talks[key[5]] = value;
        }
        else
            Errors.Add($"line {lineNo}: unknown key '{key}'");
    }

    private const string Known = ".#-^@*&u|!bhtg%+$oxsvc=m?";

    public static readonly string[] Biomes = { "forest", "gloom", "cinder", "gateway" };

    public static string DefaultAmbience(string biome) => biome switch
    {
        "gloom" => "cave",
        "cinder" => "cinder",
        "gateway" => "gateway",
        _ => "forest",
    };

    // Cells marked 'x' (boss fighters), bottom row first, left to right.
    public List<(int x, int y)> BossCells()
    {
        var cells = new List<(int, int)>();
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (_cells[x, y] == 'x') cells.Add((x, y));
        return cells;
    }

    // Phase 10: '?' cells in reading order (top row first, left to right) paired with their remix enemy.
    public List<(int x, int y, char kind)> RemixCells()
    {
        var cells = new List<(int, int, char)>();
        int i = 0;
        for (int y = Height - 1; y >= 0; y--)
            for (int x = 0; x < Width; x++)
                if (_cells[x, y] == '?') cells.Add((x, y, i < Remix.Count ? Remix[i++] : 'h'));
        return cells;
    }

    private void CheckRemix()
    {
        int n = 0;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (_cells[x, y] == '?') n++;
        if (n != Remix.Count) Errors.Add($"{n} '?' cells but {Remix.Count} enemies in 'remix:'");
    }

    private void BuildGrid(List<string> rows)
    {
        Height = rows.Count;
        Width = 0;
        foreach (string r in rows) Width = Math.Max(Width, r.Length);
        _cells = new char[Width, Height];
        for (int row = 0; row < Height; row++)
        {
            int y = Height - 1 - row;   // first text row = top of the room
            for (int x = 0; x < Width; x++)
            {
                char ch = x < rows[row].Length ? rows[row][x] : '.';
                if (ch == ' ') ch = '.';
                bool known = Known.IndexOf(ch) >= 0 || char.IsUpper(ch) || (char.IsDigit(ch) && ch != '0');
                if (!known) Errors.Add($"grid ({x},{y}): unknown tile '{ch}'");
                _cells[x, y] = ch;
            }
        }
        if (Width == 0 || Height == 0) Errors.Add("empty grid");
    }

    // Every digit in the grid must be exactly one of: a sign, a notice.
    private void CheckDigits()
    {
        foreach (char d in Signs.Keys)
            if (Notices.ContainsKey(d) || Talks.ContainsKey(d)) Errors.Add($"{d} is declared twice (sign / notice / talk)");
        foreach (char d in Notices.Keys)
            if (Talks.ContainsKey(d)) Errors.Add($"{d} is declared twice (sign / notice / talk)");
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                char ch = _cells[x, y];
                if (char.IsDigit(ch) && !Signs.ContainsKey(ch) && !Notices.ContainsKey(ch) && !Talks.ContainsKey(ch))
                    Errors.Add($"grid ({x},{y}): '{ch}' has no 'sign {ch}:', 'notice {ch}:' or 'talk {ch}:' line");
            }
    }

    private void CheckShrine()
    {
        bool has = false;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (_cells[x, y] == '$') has = true;
        if (has && Shrine.Length == 0) Errors.Add("'$' shrine in the grid needs a 'shrine: <ability>' line");
    }

    private void CheckBoss()
    {
        int fighters = _cells == null ? 0 : BossCells().Count;
        if (fighters > 0 && Boss.Length == 0) Errors.Add("'x' boss cells need a 'boss: <id>' line");
        if (Boss.Length > 0 && fighters == 0) Errors.Add($"boss '{Boss}' needs at least one 'x' cell");
    }

    // Requirement check shared by doors and tests: "" = open, ability id, or "flag:<name>".
    public static bool IsMet(string requirement, SaveData data)
    {
        if (string.IsNullOrEmpty(requirement)) return true;
        if (data == null) return false;
        if (requirement.StartsWith("flag:")) return data.HasFlag(requirement.Substring(5));
        return AbilityIds.TryParse(requirement, out Ability a) && data.HasAbility(a);
    }

    private void CollectDoors(Dictionary<char, (string room, char door)> targets)
    {
        var seen = new Dictionary<char, Door>();
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                char ch = _cells[x, y];
                if (!char.IsUpper(ch)) continue;
                if (!seen.TryGetValue(ch, out Door d))
                {
                    d = new Door { Letter = ch, MinX = x, MinY = y, MaxX = x, MaxY = y };
                    seen[ch] = d;
                }
                d.MinX = Math.Min(d.MinX, x); d.MaxX = Math.Max(d.MaxX, x);
                d.MinY = Math.Min(d.MinY, y); d.MaxY = Math.Max(d.MaxY, y);
            }

        foreach (Door d in seen.Values)
        {
            if (!targets.TryGetValue(d.Letter, out var target))
            {
                Errors.Add($"door {d.Letter} is in the grid but has no 'door {d.Letter}:' line");
                continue;
            }
            d.TargetRoom = target.room;
            d.TargetDoor = target.door;
            if (Gates.TryGetValue(d.Letter, out string req)) d.Requires = req;
            if (d.MinX == 0 && d.MaxX == 0) d.Edge = Edge.Left;
            else if (d.MinX == Width - 1 && d.MaxX == Width - 1) d.Edge = Edge.Right;
            else if (d.MinY == 0 && d.MaxY == 0) d.Edge = Edge.Bottom;
            else if (d.MinY == Height - 1 && d.MaxY == Height - 1) d.Edge = Edge.Top;
            else
            {
                Errors.Add($"door {d.Letter} must be a straight line on the room's edge");
                continue;
            }
            Doors.Add(d);
        }
        foreach (char letter in targets.Keys)
            if (!seen.ContainsKey(letter)) Errors.Add($"door {letter} is declared but not in the grid");
        foreach (char letter in Gates.Keys)
            if (!targets.ContainsKey(letter)) Errors.Add($"gate {letter} has no 'door {letter}:' line");
        Doors.Sort((a, b) => a.Letter.CompareTo(b.Letter));
    }

    // "1b2b28" -> (r, g, b) in 0..1, or false if not a 6-digit hex colour.
    public static bool TryParseHex(string hex, out float r, out float g, out float b)
    {
        r = g = b = 0f;
        if (hex == null || hex.Length != 6) return false;
        if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v)) return false;
        r = ((v >> 16) & 0xFF) / 255f;
        g = ((v >> 8) & 0xFF) / 255f;
        b = (v & 0xFF) / 255f;
        return true;
    }
}
