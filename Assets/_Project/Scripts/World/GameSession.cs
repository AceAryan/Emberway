using UnityEngine;

// The running game's save data (Core scene). Loads the save on startup and writes it when asked
// (resting at a hearth, story moments). Phase 8: three slots; the title screen picks one (StartSlot) and then
// loads Core. Playing Core or a room straight from the Editor uses the last slot played.
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    public const string LastSlotKey = "Emberway.LastSlot";
    private static int _requestedSlot = -1;

    private int _slot;
    private SaveStore _store;

    public int Slot => _slot;
    public static SaveStore Store => new SaveStore(Application.persistentDataPath);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _requestedSlot = -1;

    // Title screen: play this slot next (a new game wipes it first). The caller then loads the Core scene.
    public static void StartSlot(int slot, bool newGame)
    {
        _requestedSlot = Mathf.Clamp(slot, 0, SlotSummary.Slots - 1);
        if (newGame) Store.Delete(_requestedSlot);
        PlayerPrefs.SetInt(LastSlotKey, _requestedSlot);
        PlayerPrefs.Save();
    }

    public static int LastSlot => Mathf.Clamp(PlayerPrefs.GetInt(LastSlotKey, 0), 0, SlotSummary.Slots - 1);

    public SaveData Data { get; private set; } = new SaveData();

    // Trailer capture: a throwaway session that starts empty and never touches the save files.
    public static bool Ephemeral;
    public bool LoadedFromDisk { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _slot = _requestedSlot >= 0 ? _requestedSlot : LastSlot;
        _store = Store;
        SaveData loaded = Ephemeral ? null : _store.Read(_slot);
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
        if (Ephemeral) return;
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

    // Phase 10: the memento was broken. The finished save becomes a fresh NG+ save (skills, sparks, shards kept).
    public void BeginNewGamePlus()
    {
        if (!NewGamePlusRules.CanBegin(Data)) return;
        Data = NewGamePlusRules.Next(Data);
        Save();
        Debug.Log($"[GameSession] New Game+ {Data.NewGamePlus} begins in slot {_slot}.");
    }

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
