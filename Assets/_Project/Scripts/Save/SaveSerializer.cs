using UnityEngine;

// SaveData <-> JSON text. Pure (no files), so it is unit-tested.
public static class SaveSerializer
{
    public static string ToJson(SaveData data, bool pretty = true) => JsonUtility.ToJson(data, pretty);

    // Returns null for empty/corrupt text or a save from a NEWER game version (never guess at those).
    public static SaveData FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        SaveData data;
        try
        {
            data = JsonUtility.FromJson<SaveData>(json);
        }
        catch (System.ArgumentException)   // malformed JSON
        {
            return null;
        }
        if (data == null || data.Version < 1 || data.Version > SaveData.CurrentVersion) return null;
        Migrate(data);
        Repair(data);
        return data;
    }

    // Upgrade old versions step by step: if (data.Version == 1) { ...; data.Version = 2; } and so on.
    private static void Migrate(SaveData data)
    {
        if (data.Version == 1)
        {
            // v2 added progression (sparks, abilities, skills, pickups). Old saves start with none of it,
            // at dragon stage 1 (JsonUtility leaves a missing int at 0).
            if (data.DragonStage < 1) data.DragonStage = 1;
            data.Version = 2;
        }
        data.Version = SaveData.CurrentVersion;
    }

    // Fields missing from the file come back null for lists in some cases: never hand out nulls.
    private static void Repair(SaveData data)
    {
        if (data.LitHearths == null) data.LitHearths = new System.Collections.Generic.List<string>();
        if (data.VisitedRooms == null) data.VisitedRooms = new System.Collections.Generic.List<string>();
        if (data.Flags == null) data.Flags = new System.Collections.Generic.List<string>();
        if (data.Abilities == null) data.Abilities = new System.Collections.Generic.List<string>();
        if (data.Skills == null) data.Skills = new System.Collections.Generic.List<string>();
        if (data.Collected == null) data.Collected = new System.Collections.Generic.List<string>();
        if (data.DragonStage < 1) data.DragonStage = 1;
        if (data.Sparks < 0) data.Sparks = 0;
        if (data.HearthRoom == null) data.HearthRoom = "";
        if (data.HearthId == null) data.HearthId = "";
    }
}
