using System.Collections.Generic;

// Phase 8: where every room sits on the world map, worked out from the doors alone (pure, tested).
// Starting from one room, each neighbour is placed so the two door openings meet edge to edge:
//   right door -> neighbour to the right, bottoms of the openings level; top door -> neighbour above, left ends level...
// The builder bakes the result into Resources/WorldMap.asset; WorldTests checks that no two rooms overlap.
public static class WorldAtlas
{
    public struct Cell
    {
        public int X, Y, Width, Height;   // tiles; y grows upwards, (X, Y) = bottom-left
        public Cell(int x, int y, int w, int h) { X = x; Y = y; Width = w; Height = h; }
        public int XMax => X + Width;
        public int YMax => Y + Height;
        public bool Overlaps(Cell o) => X < o.XMax && o.X < XMax && Y < o.YMax && o.Y < YMax;
    }

    public static readonly (string prefix, string name)[] Regions =
    {
        ("Gloom", "Gloom Hollows"), ("Cinder", "Cinder Heights"), ("Gateway", "Realm Gateway"),
    };

    public static string RegionOf(string roomId)
    {
        if (string.IsNullOrEmpty(roomId)) return "Whispering Forest";
        foreach (var (prefix, name) in Regions)
            if (roomId.StartsWith(prefix)) return name;
        return "Whispering Forest";
    }

    // Rooms not reachable from `start` are listed in `problems` and left out.
    public static Dictionary<string, Cell> Layout(IReadOnlyDictionary<string, RoomLayout> rooms, string start, List<string> problems = null)
    {
        var placed = new Dictionary<string, Cell>();
        if (!rooms.TryGetValue(start, out RoomLayout first)) { problems?.Add($"start room '{start}' missing"); return placed; }
        placed[start] = new Cell(0, 0, first.Width, first.Height);
        var queue = new Queue<string>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            string id = queue.Dequeue();
            RoomLayout room = rooms[id];
            Cell at = placed[id];
            foreach (RoomLayout.Door d in room.Doors)
            {
                if (placed.ContainsKey(d.TargetRoom) || !rooms.TryGetValue(d.TargetRoom, out RoomLayout next)) continue;
                RoomLayout.Door back = next.FindDoor(d.TargetDoor);
                if (back == null) continue;
                placed[d.TargetRoom] = Neighbour(at, d, next, back);
                queue.Enqueue(d.TargetRoom);
            }
        }
        if (problems != null)
        {
            foreach (string id in rooms.Keys)
                if (!placed.ContainsKey(id)) problems.Add($"{id} can't be reached from {start}");
            var ids = new List<string>(placed.Keys);
            for (int i = 0; i < ids.Count; i++)
                for (int j = i + 1; j < ids.Count; j++)
                    if (placed[ids[i]].Overlaps(placed[ids[j]])) problems.Add($"{ids[i]} overlaps {ids[j]} on the map");
        }
        return placed;
    }

    private static Cell Neighbour(Cell at, RoomLayout.Door d, RoomLayout next, RoomLayout.Door back)
    {
        int w = next.Width, h = next.Height;
        switch (d.Edge)
        {
            case RoomLayout.Edge.Right: return new Cell(at.XMax, at.Y + d.MinY - back.MinY, w, h);
            case RoomLayout.Edge.Left: return new Cell(at.X - w, at.Y + d.MinY - back.MinY, w, h);
            case RoomLayout.Edge.Top: return new Cell(at.X + d.MinX - back.MinX, at.YMax, w, h);
            default: return new Cell(at.X + d.MinX - back.MinX, at.Y - h, w, h);
        }
    }
}
