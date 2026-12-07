using System;
using System.Collections.Generic;

// Everything that survives quitting the game. Plain C# + [Serializable] so JsonUtility can write it.
// JsonUtility rules: public fields (or [SerializeField]), List<T> and arrays OK, NO Dictionary, no properties.
// Bump Version when the layout changes and teach SaveSerializer.Migrate how to upgrade old files.
[Serializable]
public class SaveData
{
    public const int CurrentVersion = 1;

    public int Version = CurrentVersion;

    // Where Mira respawns / continues: the last hearth she rested at (empty = new game start).
    public string HearthRoom = "";
    public string HearthId = "";

    public List<string> LitHearths = new List<string>();
    public List<string> VisitedRooms = new List<string>();
    public List<string> Flags = new List<string>();   // story/world state, e.g. "dragon_rescued" (WorldFlags)

    public float PlayTime;          // seconds
    public int NewGamePlus;         // 0 = first playthrough (Story.md: NG+ after the ending)

    public bool HasHearth => !string.IsNullOrEmpty(HearthRoom) && !string.IsNullOrEmpty(HearthId);

    public bool HasFlag(string flag) => Flags.Contains(flag);

    // Returns true if the flag was new.
    public bool SetFlag(string flag) => AddUnique(Flags, flag);

    public bool IsHearthLit(string hearthId) => LitHearths.Contains(hearthId);

    public void RestAt(string room, string hearthId)
    {
        HearthRoom = room;
        HearthId = hearthId;
        AddUnique(LitHearths, hearthId);
    }

    public bool MarkVisited(string room) => AddUnique(VisitedRooms, room);

    private static bool AddUnique(List<string> list, string value)
    {
        if (string.IsNullOrEmpty(value) || list.Contains(value)) return false;
        list.Add(value);
        return true;
    }
}

// Names of world flags, in one place so a typo can't silently create a new flag.
public static class WorldFlags
{
    public const string DragonRescued = "dragon_rescued";
}
