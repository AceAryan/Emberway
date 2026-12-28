using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Plays every sound in the game (see Docs/Systems/Audio.md). Creates itself on boot, survives scene loads.
//
//   Clips      Resources/Audio/Sfx/*.wav (synthesized by Tools/AudioGen). "step_1".."step_4" are variants of
//              "step": Sfx.Play("step") picks one at random, never the same one twice in a row.
//   Voices     a pool of AudioSources, each with a low-pass filter. Positional voices are re-mixed every frame
//              from the camera's position (AudioSpatial): pan, distance fade, distance muffling.
//   Ambience   one looping bed per room (Resources/Audio/Ambience), crossfaded on room change.
//   Music      Phase 8: one loop per biome + boss and title themes (Resources/Audio/Music), crossfaded.
public class AudioManager : MonoBehaviour
{
    private const int PoolSize = 28;
    private const float AmbienceFade = 1.5f;

    public static AudioManager Instance { get; private set; }

    [Range(0f, 1f)] public float SfxVolume = 0.9f;
    [Range(0f, 1f)] public float AmbienceVolume = 0.5f;
    [Range(0f, 1f)] public float MusicVolume = 0.7f;
    private const float MusicFade = 2f;

    private class Voice
    {
        public AudioSource Source;
        public AudioLowPassFilter Filter;
        public bool Positional;
        public Vector2 Position;
        public Transform Follow;
        public float Volume;
        public bool Loop;
        public bool Owned;   // a looping emitter holds it; don't steal
    }

    private readonly Dictionary<string, AudioClip[]> _clips = new Dictionary<string, AudioClip[]>();
    private readonly Dictionary<string, int> _lastVariant = new Dictionary<string, int>();
    private readonly HashSet<string> _warned = new HashSet<string>();
    private readonly List<Voice> _voices = new List<Voice>();
    private AudioSource _ambA, _ambB;
    private string _ambience;
    private Coroutine _ambFade;
    private AudioSource _musA, _musB;
    private string _music, _roomMusic;
    private Coroutine _musFade;
    private bool _bossMusic;
    private Transform _listener;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() => Ensure();

    public static AudioManager Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        return go.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        Instance = this;
        LoadClips();
        for (int i = 0; i < PoolSize; i++) _voices.Add(NewVoice($"Voice {i}"));
        _ambA = NewAmbienceSource("Ambience A");
        _ambB = NewAmbienceSource("Ambience B");
        _musA = NewAmbienceSource("Music A");
        _musB = NewAmbienceSource("Music B");
        _musA.ignoreListenerPause = _musB.ignoreListenerPause = true;
        if (FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
    }

    private void OnEnable()
    {
        EventBus<RoomEnteredEvent>.Subscribe(OnRoomEntered);
        EventBus<BossEngagedEvent>.Subscribe(OnBossEngaged);
        EventBus<BossDefeatedEvent>.Subscribe(OnBossDefeated);
    }

    private void OnDisable()
    {
        EventBus<RoomEnteredEvent>.Unsubscribe(OnRoomEntered);
        EventBus<BossEngagedEvent>.Unsubscribe(OnBossEngaged);
        EventBus<BossDefeatedEvent>.Unsubscribe(OnBossDefeated);
    }
    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void Start()
    {
        Settings.Apply();
        if (Room.Current == null && WorldManager.Instance == null && FindFirstObjectByType<TitleScreen>() == null)
            SetAmbience("amb_forest");   // test scenes without the world
    }

    public void SetVolumes(float music, float sfx, float ambience)
    {
        MusicVolume = music;
        SfxVolume = sfx;
        AmbienceVolume = ambience;
        if (_ambFade == null)
            foreach (AudioSource a in new[] { _ambA, _ambB }) if (a.isPlaying) a.volume = AmbienceVolume;
        if (_musFade == null)
            foreach (AudioSource m in new[] { _musA, _musB }) if (m.isPlaying) m.volume = MusicVolume;
    }

    private void LoadClips()
    {
        var groups = new Dictionary<string, List<AudioClip>>();
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Audio/Sfx"))
        {
            string id = clip.name;
            int us = id.LastIndexOf('_');
            if (us > 0 && int.TryParse(id.Substring(us + 1), out _)) id = id.Substring(0, us);   // step_3 -> step
            if (!groups.TryGetValue(id, out var list)) groups[id] = list = new List<AudioClip>();
            list.Add(clip);
        }
        foreach (var kv in groups)
        {
            kv.Value.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            _clips[kv.Key] = kv.Value.ToArray();
        }
    }

    // ---------------------------------------------------------------- playing

    public bool Has(string id) => id != null && _clips.ContainsKey(id);

    // position == null: a UI / "in your head" sound (centred, never muffled).
    public AudioSource Play(string id, Vector2? position, Transform follow, float volume, float pitch, bool loop = false)
    {
        AudioClip clip = Pick(id);
        if (clip == null) return null;
        Voice v = FreeVoice();
        if (v == null) return null;
        v.Positional = position.HasValue || follow != null;
        v.Position = position ?? Vector2.zero;
        v.Follow = follow;
        v.Volume = volume;
        v.Loop = loop;
        v.Owned = loop;
        AudioSource s = v.Source;
        s.clip = clip;
        s.loop = loop;
        s.pitch = pitch;
        Spatialize(v);
        s.Play();
        return s;
    }

    public void Release(AudioSource source)
    {
        foreach (Voice v in _voices)
            if (v.Source == source)
            {
                v.Source.Stop();
                v.Owned = false;
                v.Follow = null;
            }
    }

    private AudioClip Pick(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (!_clips.TryGetValue(id, out AudioClip[] variants))
        {
            if (_warned.Add(id)) Debug.LogWarning($"[Audio] No clip '{id}' in Resources/Audio/Sfx.");
            return null;
        }
        if (variants.Length == 1) return variants[0];
        _lastVariant.TryGetValue(id, out int last);
        int i = Random.Range(0, variants.Length - 1);
        if (i >= last) i++;                            // never the same variant twice in a row
        _lastVariant[id] = i;
        return variants[i];
    }

    private Voice FreeVoice()
    {
        Voice quietest = null;
        foreach (Voice v in _voices)
        {
            if (v.Owned) continue;
            if (!v.Source.isPlaying) return v;
            if (quietest == null || v.Source.volume < quietest.Source.volume) quietest = v;
        }
        return quietest;   // all busy: steal the quietest one-shot
    }

    private void LateUpdate()
    {
        if (_listener == null && Camera.main != null) _listener = Camera.main.transform;
        foreach (Voice v in _voices)
            if (v.Source.isPlaying) Spatialize(v);
    }

    private void Spatialize(Voice v)
    {
        if (!v.Positional)
        {
            v.Source.panStereo = 0f;
            v.Source.volume = v.Volume * SfxVolume;
            v.Filter.cutoffFrequency = AudioSpatial.OpenCutoff;
            return;
        }
        if (v.Follow != null) v.Position = v.Follow.position;
        Vector2 listener = _listener != null ? (Vector2)_listener.position : v.Position;
        SpatialMix m = AudioSpatial.Compute(v.Position - listener);
        v.Source.panStereo = m.Pan;
        v.Source.volume = v.Volume * m.Gain * SfxVolume;
        v.Filter.cutoffFrequency = m.Cutoff;
    }

    // ---------------------------------------------------------------- ambience

    private void OnRoomEntered(RoomEnteredEvent e)
    {
        string bed = Room.Current != null ? Room.Current.Ambience : "";
        SetAmbience(string.IsNullOrEmpty(bed) ? "amb_forest" : "amb_" + bed);
        _bossMusic = false;
        string music = Room.Current != null ? Room.Current.Music : "";
        if (!string.IsNullOrEmpty(music)) _roomMusic = music;
        if (!string.IsNullOrEmpty(_roomMusic)) SetMusic(_roomMusic);
    }

    private void OnBossEngaged(BossEngagedEvent e)
    {
        _bossMusic = true;
        SetMusic("mus_boss");
    }

    private void OnBossDefeated(BossDefeatedEvent e)
    {
        _bossMusic = false;
        SetMusic("");                                   // silence for the victory moment...
        StartCoroutine(ResumeRoomMusic(5f));            // ...then the region's theme again
    }

    private IEnumerator ResumeRoomMusic(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (!_bossMusic && string.IsNullOrEmpty(_music) && !string.IsNullOrEmpty(_roomMusic)) SetMusic(_roomMusic);
    }

    // ---------------------------------------------------------------- music

    // "" fades the music out.
    public void SetMusic(string id, float fade = MusicFade)
    {
        id ??= "";
        if (id == _music) return;
        _music = id;
        AudioClip clip = id.Length > 0 ? Resources.Load<AudioClip>("Audio/Music/" + id) : null;
        if (clip == null && id.Length > 0) Debug.LogWarning($"[Audio] No music '{id}'.");
        if (_musFade != null) StopCoroutine(_musFade);
        _musFade = StartCoroutine(CrossfadeMusic(clip, fade));
    }

    private IEnumerator CrossfadeMusic(AudioClip clip, float fade)
    {
        AudioSource from = _musA.isPlaying && _musA.volume >= _musB.volume ? _musA : _musB;
        AudioSource to = from == _musA ? _musB : _musA;
        if (clip != null)
        {
            to.clip = clip;
            to.volume = 0f;
            to.time = 0f;
            to.Play();
        }
        float fromStart = from.volume;
        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            float k = t / fade;
            from.volume = fromStart * (1f - k);
            if (clip != null) to.volume = MusicVolume * k;
            yield return null;
        }
        from.Stop();
        if (clip != null) to.volume = MusicVolume;
        _musFade = null;
    }

    public void SetAmbience(string id)
    {
        if (id == _ambience) return;
        _ambience = id;
        AudioClip clip = Resources.Load<AudioClip>("Audio/Ambience/" + id);
        if (clip == null && !string.IsNullOrEmpty(id)) Debug.LogWarning($"[Audio] No ambience '{id}'.");
        if (_ambFade != null) StopCoroutine(_ambFade);
        _ambFade = StartCoroutine(CrossfadeAmbience(clip));
    }

    private IEnumerator CrossfadeAmbience(AudioClip clip)
    {
        AudioSource from = _ambA.isPlaying && _ambA.volume >= _ambB.volume ? _ambA : _ambB;
        AudioSource to = from == _ambA ? _ambB : _ambA;
        if (clip != null)
        {
            to.clip = clip;
            to.volume = 0f;
            to.time = Random.Range(0f, clip.length);   // don't always start at the same bird
            to.Play();
        }
        float fromStart = from.volume;
        for (float t = 0f; t < AmbienceFade; t += Time.unscaledDeltaTime)
        {
            float k = t / AmbienceFade;
            from.volume = fromStart * (1f - k);
            if (clip != null) to.volume = AmbienceVolume * k;
            yield return null;
        }
        from.Stop();
        if (clip != null) to.volume = AmbienceVolume;
        _ambFade = null;
    }

    // ---------------------------------------------------------------- setup

    private Voice NewVoice(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f;          // we pan by hand (AudioSpatial)
        s.ignoreListenerPause = false;
        var f = go.AddComponent<AudioLowPassFilter>();
        f.cutoffFrequency = AudioSpatial.OpenCutoff;
        f.lowpassResonanceQ = 1f;
        return new Voice { Source = s, Filter = f };
    }

    private AudioSource NewAmbienceSource(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = true;
        s.spatialBlend = 0f;
        s.volume = 0f;
        return s;
    }
}
