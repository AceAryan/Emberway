using UnityEngine;
using UnityEngine.Rendering.Universal;

// Fire-like flicker for a Light2D: intensity (and a little radius) wander on smooth noise.
[RequireComponent(typeof(Light2D))]
public class LightFlicker : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float _amount = 0.18f;
    [SerializeField] private float _speed = 3f;
    [SerializeField, Range(0f, 0.3f)] private float _radiusAmount = 0.06f;

    private Light2D _light;
    private float _baseIntensity, _baseRadius, _seed;

    public void Configure(float amount, float speed)
    {
        _amount = amount;
        _speed = speed;
    }

    private void Awake()
    {
        _light = GetComponent<Light2D>();
        _baseIntensity = _light.intensity;
        _baseRadius = _light.pointLightOuterRadius;
        _seed = Random.value * 100f;
    }

    private void Update()
    {
        float t = Time.time * _speed + _seed;
        float n = Mathf.PerlinNoise(t, _seed) * 2f - 1f;                      // slow wander
        float k = Mathf.PerlinNoise(t * 3.7f, _seed + 7f) * 2f - 1f;          // quick crackle
        _light.intensity = _baseIntensity * (1f + _amount * (0.7f * n + 0.3f * k));
        _light.pointLightOuterRadius = _baseRadius * (1f + _radiusAmount * n);
    }
}
