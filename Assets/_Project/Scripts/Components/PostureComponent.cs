using System;
using UnityEngine;

// Unity wrapper around PostureMeter: Inspector settings, ticking every frame, and an optional bar.
// Enemies add this automatically if it's missing (Enemy.Awake), so existing scene enemies work as-is.
public class PostureComponent : MonoBehaviour
{
    [SerializeField] private float _maxPosture = 100f;
    [Tooltip("Seconds without posture damage before posture starts to recover.")]
    [SerializeField] private float _decayDelay = 1.5f;
    [Tooltip("Posture recovered per second after the delay.")]
    [SerializeField] private float _decayRate = 25f;
    [Tooltip("How long a posture break (stagger) lasts.")]
    [SerializeField] private float _breakDuration = 2f;
    [SerializeField] private bool _showBar = true;
    [Tooltip("Height of the posture bar above the pivot.")]
    [SerializeField] private float _barHeight = 0.8f;

    public PostureMeter Meter { get; private set; }
    public bool IsBroken => Meter != null && Meter.IsBroken;

    public event Action Broken;
    public event Action Recovered;

    private void Awake() => Init();

    // Public for tests / components added at runtime.
    public void Init()
    {
        if (Meter != null) return;
        Meter = new PostureMeter(_maxPosture, _decayDelay, _decayRate, _breakDuration);
        Meter.Broken += () => Broken?.Invoke();
        Meter.Recovered += () => Recovered?.Invoke();
        if (_showBar) PostureBar.Create(this, _barHeight);
    }

    private void Update() => Meter.Tick(Time.deltaTime);

    public void Add(float amount)
    {
        Init();
        Meter.Add(amount);
    }

    public void EndBreak() => Meter?.EndBreak();
}
