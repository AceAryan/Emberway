using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Phase 9: the ending, started by the RealmGate.
//   the gate flares -> conversation at the gate (finale_gate) -> cutscene (finale, or finale_ng in New Game+)
//   -> flags game_complete / dragon_home / memento, the save moves to the Hut -> credits -> title screen.
public class Finale : MonoBehaviour
{
    public static bool Running { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Running = false;

    public static void Begin(RealmGate gate)
    {
        if (Running) return;
        Running = true;
        var go = new GameObject("Finale");
        DontDestroyOnLoad(go);
        go.AddComponent<Finale>().StartCoroutine(go.GetComponent<Finale>().Run(gate));
    }

    private IEnumerator Run(RealmGate gate)
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null) player.SetControlLocked(true);
        AudioManager.Instance?.SetMusic("", 2f);
        yield return new WaitForSecondsRealtime(0.8f);

        // the gate wakes
        Sfx.UI("gate_open");
        CameraShake.Shake(1.2f, 0.18f);
        Light2D light = gate != null ? gate.GetComponentInChildren<Light2D>() : null;
        float start = light != null ? light.intensity : 0f;
        for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime)
        {
            if (light != null) light.intensity = Mathf.Lerp(start, start * 3f, t / 1.5f);
            yield return null;
        }
        AudioManager.Instance?.SetMusic("mus_gateway", 2f);

        yield return DialogueBox.PlayAndWait("finale_gate");

        SaveData data = Progress.Data;
        string cut = data.NewGamePlus > 0 && CutsceneExists("finale_ng") ? "finale_ng" : "finale";
        bool done = false;
        if (!CutscenePlayer.Play(cut, () => done = true)) done = true;
        while (!done) yield return null;

        // the save: the story is told; Mira wakes at home with the scale on the shelf
        Progress.SetFlag(WorldFlags.GameComplete);
        Progress.SetFlag(WorldFlags.DragonHome);
        Progress.SetFlag(WorldFlags.Memento);
        data.RestAt("Hut", "hut_hearth");
        GameSession.Instance?.Save();
        EventBus<GameCompletedEvent>.Publish(new GameCompletedEvent());
        GameManager.Instance?.TransitionTo(GameState.GameCompleted);

        AudioManager.Instance?.SetMusic("mus_title", 2f);
        done = false;
        Credits.Show(data, () => done = true);
        while (!done) yield return null;

        Running = false;
        Destroy(gameObject);
        PauseMenu.QuitToTitle();
    }

    private static bool CutsceneExists(string id) => Resources.Load<TextAsset>("Cutscenes/" + id) != null;

    private void OnDestroy() => Running = false;
}
