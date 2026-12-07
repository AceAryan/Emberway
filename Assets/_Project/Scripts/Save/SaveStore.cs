using System.IO;

// Save files on disk: <directory>/save_<slot>.json (+ .bak of the previous save).
// The directory is passed in (Application.persistentDataPath in the game, a temp folder in tests).
//
// Writes are ATOMIC: write a .tmp file first, then swap it in. If the game crashes or power dies
// mid-write, the old save is still intact instead of a half-written, unreadable file.
public class SaveStore
{
    private readonly string _directory;

    public SaveStore(string directory)
    {
        _directory = directory;
    }

    public string PathFor(int slot) => Path.Combine(_directory, $"save_{slot}.json");
    private string BackupFor(int slot) => PathFor(slot) + ".bak";

    public bool Exists(int slot) => File.Exists(PathFor(slot));

    public void Write(int slot, SaveData data)
    {
        Directory.CreateDirectory(_directory);
        string path = PathFor(slot);
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, SaveSerializer.ToJson(data));
        if (File.Exists(path))
            File.Replace(tmp, path, BackupFor(slot));   // swap in, keep the previous save as .bak
        else
            File.Move(tmp, path);
    }

    // The save, or the backup if the save is corrupt, or null if there's nothing usable.
    public SaveData Read(int slot)
    {
        return TryRead(PathFor(slot)) ?? TryRead(BackupFor(slot));
    }

    public void Delete(int slot)
    {
        foreach (string p in new[] { PathFor(slot), BackupFor(slot), PathFor(slot) + ".tmp" })
            if (File.Exists(p)) File.Delete(p);
    }

    private static SaveData TryRead(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            return SaveSerializer.FromJson(File.ReadAllText(path));
        }
        catch (IOException)
        {
            return null;
        }
    }
}
