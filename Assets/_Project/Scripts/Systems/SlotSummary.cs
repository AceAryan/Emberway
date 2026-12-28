// Phase 8: what a save slot shows on the title screen (pure, tested).
public static class SlotSummary
{
    public const int Slots = 3;

    public static string Title(SaveData d)
    {
        if (d == null) return "Empty";
        string where = WorldAtlas.RegionOf(d.HasHearth ? d.HearthRoom : "");
        return d.NewGamePlus > 0 ? $"{where}  (NG+{(d.NewGamePlus > 1 ? d.NewGamePlus.ToString() : "")})" : where;
    }

    public static string Detail(SaveData d)
    {
        if (d == null) return "Start a new journey";
        return $"{FormatTime(d.PlayTime)}   ·   Dragon stage {d.DragonStage}   ·   {d.Abilities.Count} abilities   ·   {d.LitHearths.Count} hearths";
    }

    public static string FormatTime(float seconds)
    {
        if (seconds < 0f || float.IsNaN(seconds)) seconds = 0f;
        int total = (int)(seconds / 60f);
        int h = total / 60, m = total % 60;
        return h > 0 ? $"{h}h {m:00}m" : $"{m}m";
    }
}
