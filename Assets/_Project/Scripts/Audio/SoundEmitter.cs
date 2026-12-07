using UnityEngine;

// A looping positional sound attached to an object (hearth crackle, a waterfall...). Plays while enabled.
public class SoundEmitter : MonoBehaviour
{
    [SerializeField] private string _clip = "hearth_loop";
    [SerializeField, Range(0f, 2f)] private float _volume = 1f;
    [SerializeField] private float _pitch = 1f;

    private AudioSource _source;

    public static SoundEmitter Attach(GameObject target, string clip, float volume = 1f, float pitch = 1f)
    {
        var e = target.AddComponent<SoundEmitter>();
        e._clip = clip;
        e._volume = volume;
        e._pitch = pitch;
        if (e.isActiveAndEnabled) e.StartLoop();   // OnEnable ran before the fields were set
        return e;
    }

    private void OnEnable()
    {
        if (!string.IsNullOrEmpty(_clip)) StartLoop();
    }

    private void StartLoop()
    {
        StopLoop();
        _source = AudioManager.Ensure().Play(_clip, null, transform, _volume, _pitch, true);
        if (_source != null && _source.clip != null) _source.time = Random.Range(0f, _source.clip.length);
    }

    private void OnDisable() => StopLoop();

    private void StopLoop()
    {
        if (_source != null && AudioManager.Instance != null) AudioManager.Instance.Release(_source);
        _source = null;
    }
}
