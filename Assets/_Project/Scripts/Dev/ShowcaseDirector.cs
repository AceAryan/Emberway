using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

// Trailer capture ("showcase mode"), the way studios film in-engine footage: a dev build plays a shot list with
// scripted input, a perfect-parry assist and god mode, and writes every frame to disk at a fixed 30 fps.
//
//   Emberway.exe -showcase Tools/Trailer/shots.txt -captureDir Builds/Capture [-shot name] -screen-width 1920 -screen-height 1080
//
// Output per shot: <captureDir>/<shot>/f_00001.jpg ... plus <captureDir>/<shot>/sounds.csv (frame, sound id,
// volume, pitch, pan) so Tools/Trailer/trailer.py can lay the game's own sound effects under the footage.
// Works in any build (it only starts with -showcase on the command line), so footage can come from the release
// build: no "Development Build" watermark or console. Notices, dialogue, cutscenes and saving are off meanwhile.
// Zooms that keep pixels square at 1080p (32 px per unit): 3.375 (5x), 4.21875 (4x), 5.625 (3x).
public class ShowcaseDirector : MonoBehaviour
{
    public const int Fps = 30;

    public static bool Active { get; private set; }
    public static bool AutoParry { get; private set; }
    public static bool GodMode { get; private set; }

    private static ShowcaseDirector _instance;
    private ShowcaseScript _script;
    private string _outDir, _only;
    private bool _recording;
    private int _frame;
    private StringBuilder _sounds;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Active = AutoParry = GodMode = false; _instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        string file = Arg("-showcase");
        if (string.IsNullOrEmpty(file) || _instance != null) return;
        if (!File.Exists(file)) { Debug.LogError($"[Showcase] No shot list at {Path.GetFullPath(file)}"); Application.Quit(1); return; }
        ShowcaseScript script = ShowcaseScript.Parse(File.ReadAllText(file));
        if (!script.IsValid) { Debug.LogError("[Showcase] " + string.Join("; ", script.Errors)); Application.Quit(1); return; }

        Active = AutoParry = GodMode = true;
        Application.runInBackground = true;   // release builds pause when unfocused; capture must not
        GameSession.Ephemeral = true;
        var go = new GameObject("ShowcaseDirector");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<ShowcaseDirector>();
        _instance._script = script;
        _instance._outDir = Arg("-captureDir") ?? "Builds/Capture";
        _instance._only = Arg("-shot");
    }

    private static string Arg(string name)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
        return null;
    }

    public static void LogSound(string id, Vector2? position, float volume, float pitch)
    {
        if (_instance == null || !_instance._recording) return;
        float pan = 0f;
        Camera cam = Camera.main;
        if (position.HasValue && cam != null)
        {
            float half = cam.orthographicSize * cam.aspect;
            pan = Mathf.Clamp((position.Value.x - cam.transform.position.x) / Mathf.Max(1f, half), -1f, 1f);
        }
        _instance._sounds.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2:0.###},{3:0.###},{4:0.##}",
                                                   _instance._frame, id, volume, pitch, pan));
    }

    private void Update() => Debug.developerConsoleVisible = false;

    private IEnumerator Start()
    {
        Cursor.visible = false;
        if (SceneManager.GetActiveScene().name != "Core") SceneManager.LoadScene("Core");
        while (WorldManager.Instance == null || WorldManager.Instance.IsBusy || Room.Current == null) yield return null;
        yield return new WaitForSecondsRealtime(0.5f);

        GameSession.Instance.Data.SetFlag(WorldFlags.DragonRescued);
        int done = 0;
        foreach (ShowcaseScript.Shot shot in _script.Shots)
        {
            if (!string.IsNullOrEmpty(_only) && shot.Name != _only) continue;
            yield return Film(shot);
            done++;
        }
        Debug.Log($"[Showcase] Captured {done} shot(s) into {Path.GetFullPath(_outDir)}");
        Application.Quit(0);
    }

    private IEnumerator Film(ShowcaseScript.Shot shot)
    {
        Debug.Log($"[Showcase] {shot.Name}: {shot.Room}, {shot.Seconds}s");
        SaveData data = GameSession.Instance.Data;
        foreach (string a in shot.Abilities)
            foreach (Ability ab in System.Enum.GetValues(typeof(Ability)))
                if (AbilityIds.Of(ab) == a) data.GrantAbility(ab);
        Progress.Changed();

        PlayerController player = FindFirstObjectByType<PlayerController>();
        player.MoveInput(Vector2.zero);
        player.JumpInput(false);
        yield return WorldManager.Instance.ShowcaseGoTo(shot.Room, shot.HasPosition ? new Vector2(shot.PosX, shot.PosY) : (Vector2?)null, shot.Facing);

        // the dragon: present (and at the right stage) or away
        DragonCompanion dragon = DragonCompanion.Active;
        if (dragon != null)
        {
            dragon.gameObject.SetActive(shot.Dragon > 0);
            if (shot.Dragon > 0 && data.DragonStage != shot.Dragon)
            {
                data.DragonStage = shot.Dragon;
                EventBus<DragonEvolvedEvent>.Publish(new DragonEvolvedEvent { Stage = shot.Dragon });
            }
        }

        player.GetComponent<HealthComponent>().ResetHealth();
        CinemachineCamera[] vcams = FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None);
        var oldZoom = new float[vcams.Length];
        for (int i = 0; i < vcams.Length; i++)
        {
            oldZoom[i] = vcams[i].Lens.OrthographicSize;
            if (shot.Zoom > 0f) { LensSettings lens = vcams[i].Lens; lens.OrthographicSize = shot.Zoom; vcams[i].Lens = lens; }
        }
        var hidden = new List<Canvas>();
        if (!shot.Hud)
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.enabled && c.sortingOrder < 900) { c.enabled = false; hidden.Add(c); }

        yield return new WaitForSecondsRealtime(shot.Preroll);   // settle: fade, camera, dragon catches up
        Debug.Log($"[Showcase] {shot.Name}: {vcams.Length} vcam(s), camera size {(Camera.main != null ? Camera.main.orthographicSize : -1f)}");

        string dir = Path.Combine(_outDir, shot.Name);
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        _sounds = new StringBuilder("frame,id,volume,pitch,pan\n");
        _frame = 0;
        _recording = true;
        Time.captureFramerate = Fps;
        int frames = Mathf.RoundToInt(shot.Seconds * Fps);
        int next = 0;
        for (_frame = 0; _frame < frames; _frame++)
        {
            float t = _frame / (float)Fps;
            while (next < shot.Inputs.Count && shot.Inputs[next].Time <= t) Apply(player, shot.Inputs[next++]);
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, $"f_{_frame + 1:00000}.jpg"), tex.EncodeToJPG(92));
            Destroy(tex);
        }
        _recording = false;
        Time.captureFramerate = 0;
        File.WriteAllText(Path.Combine(dir, "sounds.csv"), _sounds.ToString());

        player.MoveInput(Vector2.zero);
        player.JumpInput(false);
        foreach (Canvas c in hidden) if (c != null) c.enabled = true;
        for (int i = 0; i < vcams.Length; i++) if (vcams[i] != null) { LensSettings lens = vcams[i].Lens; lens.OrthographicSize = oldZoom[i]; vcams[i].Lens = lens; }
    }

    private static void Apply(PlayerController p, ShowcaseScript.Input input)
    {
        switch (input.Action)
        {
            case "move": p.MoveInput(new Vector2(input.X, input.Y)); break;
            case "jump": p.JumpInput(true); break;
            case "release": p.JumpInput(false); break;
            case "attack": p.AttackInput(true); p.AttackInput(false); break;
            case "parry": p.ParryInput(true); p.ParryInput(false); break;
            case "dash": p.DashInput(true); p.DashInput(false); break;
            case "fireball": p.FireballInput(true); p.FireballInput(false); break;
        }
    }
}
