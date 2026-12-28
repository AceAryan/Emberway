using UnityEngine;

// Developer shortcuts (pause menu > Dev: Cutscenes / Dev: Teleport). On in the Editor and in development builds;
// in a release build F10 on the pause menu turns it on or off (remembered in PlayerPrefs).
public static class DevMode
{
    private const string Key = "Emberway.DevMode";

    public static bool Enabled => Application.isEditor || Debug.isDebugBuild || PlayerPrefs.GetInt(Key, 0) == 1;

    // Release builds only: the Editor and dev builds are always on.
    public static bool Toggle()
    {
        bool on = PlayerPrefs.GetInt(Key, 0) != 1;
        PlayerPrefs.SetInt(Key, on ? 1 : 0);
        PlayerPrefs.Save();
        return Enabled;
    }

    // Every cutscene script in Resources/Cutscenes, by id, in story order where known.
    public static string[] CutsceneIds()
    {
        TextAsset[] all = Resources.LoadAll<TextAsset>("Cutscenes");
        var ids = new System.Collections.Generic.List<string>();
        foreach (TextAsset t in all) ids.Add(t.name);
        string[] order = { "prologue", "hunters", "freed", "evolve2", "evolve3", "peak", "finale", "finale_ng" };
        ids.Sort((a, b) =>
        {
            int ia = System.Array.IndexOf(order, a), ib = System.Array.IndexOf(order, b);
            if (ia < 0) ia = 100;
            if (ib < 0) ib = 100;
            return ia != ib ? ia.CompareTo(ib) : string.CompareOrdinal(a, b);
        });
        return ids.ToArray();
    }
}
