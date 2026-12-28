using System;
using System.Collections.Generic;

// Everything that survives quitting the game. Plain C# + [Serializable] so JsonUtility can write it.
// JsonUtility rules: public fields (or [SerializeField]), List<T> and arrays OK, NO Dictionary, no properties.
// Bump Version when the layout changes and teach SaveSerializer.Migrate how to upgrade old files.
[Serializable]
public class SaveData
{
    public const int CurrentVersion = 2;

    public int Version = CurrentVersion;

    // Where Mira respawns / continues: the last hearth she rested at (empty = new game start).
    public string HearthRoom = "";
    public string HearthId = "";

    public List<string> LitHearths = new List<string>();
    public List<string> VisitedRooms = new List<string>();
    public List<string> Flags = new List<string>();   // story/world state, e.g. "dragon_rescued" (WorldFlags)

    // ---- Phase 6: progression ----
    public int Sparks;                                         // currency, spent on skills at hearths
    public int DragonStage = 1;                                // 1 walk, 2 hop, 3 flutter
    public List<string> Abilities = new List<string>();        // AbilityIds: "fireball", "light", "wings"
    public List<string> Skills = new List<string>();           // SkillCatalog ids bought
    public List<string> Collected = new List<string>();        // one-time pickups / burned brambles ("<room>/<id>")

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

    public bool HasAbility(Ability ability) => Abilities.Contains(AbilityIds.Of(ability));
    public bool GrantAbility(Ability ability) => AddUnique(Abilities, AbilityIds.Of(ability));
    public bool HasSkill(string id) => Skills.Contains(id);
    public bool IsCollected(string id) => Collected.Contains(id);
    public bool Collect(string id) => AddUnique(Collected, id);

    // Heart shards are "Collected" entries starting with this prefix (4 shards = +1 heart).
    public const string ShardPrefix = "shard:";
    public int HeartShards
    {
        get
        {
            int n = 0;
            foreach (string c in Collected) if (c.StartsWith(ShardPrefix)) n++;
            return n;
        }
    }

    public void AddSparks(int amount)
    {
        if (amount > 0) Sparks += amount;
    }

    public bool TrySpendSparks(int amount)
    {
        if (amount < 0 || Sparks < amount) return false;
        Sparks -= amount;
        return true;
    }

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
    public static string BossDefeated(string bossId) => "boss_" + bossId;   // Phase 7
    public const string GameComplete = "game_complete";   // Phase 9: the finale has played
    public const string DragonHome = "dragon_home";       // the little dragon went home with its parents
    public const string Memento = "memento";              // the glowing scale waits in the hut (Phase 10: NG+)
}
