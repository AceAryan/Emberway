using UnityEngine;

// The running game's save data (Core scene). Loads the save on startup and writes it when asked
// (resting at a hearth, story moments). One slot for now; slots come with the main menu (Phase 8).
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    [SerializeField] private int _slot;

    private SaveStore _store;

    public SaveData Data { get; private set; } = new SaveData();
    public bool LoadedFromDisk { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _store = new SaveStore(Application.persistentDataPath);
        SaveData loaded = _store.Read(_slot);
        LoadedFromDisk = loaded != null;
        Data = loaded ?? new SaveData();
        Debug.Log(LoadedFromDisk ? $"[GameSession] Loaded {_store.PathFor(_slot)}" : "[GameSession] No save: new game.");
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Time.timeScale > 0f) Data.PlayTime += Time.unscaledDeltaTime;
    }

    public void Save()
    {
        try
        {
            _store.Write(_slot, Data);
            EventBus<GameSavedEvent>.Publish(new GameSavedEvent());
        }
        catch (System.Exception e)   // a full disk must never crash the game
        {
            Debug.LogError($"[GameSession] Save failed: {e.Message}");
        }
    }

    public bool HasFlag(string flag) => Data.HasFlag(flag);

    // Story beats are saved right away (Hollow Knight saves on key moments too).
    public void SetFlag(string flag, bool saveNow = true)
    {
        if (Data.SetFlag(flag) && saveNow) Save();
    }

    public void DeleteSave()
    {
        _store.Delete(_slot);
        Data = new SaveData();
    }

    public static string SaveFolder => Application.persistentDataPath;
}
