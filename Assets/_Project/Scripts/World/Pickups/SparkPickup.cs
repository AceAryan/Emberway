using UnityEngine;

// A spark (currency, Phase 6): bursts out of a defeated enemy or a broken cache, bounces for a moment,
// then flies to Mira. Created from code; one GameObject per spark (only a handful at a time).
public class SparkPickup : MonoBehaviour
{
    private const float MagnetDelay = 0.45f, MagnetSpeed = 14f, CollectDistance = 0.4f, Life = 12f;

    private Vector2 _velocity;
    private float _age;
    private Transform _target;
    private Sprite[] _frames;
    private SpriteRenderer _sr;

    // Throw `count` sparks out from `position`. Big amounts are grouped into fewer, worth-more orbs.
    public static void Burst(Vector2 position, int count)
    {
        if (count <= 0) return;
        int orbs = Mathf.Min(count, 10);
        int each = count / orbs, extra = count % orbs;
        for (int i = 0; i < orbs; i++)
            Spawn(position, each + (i < extra ? 1 : 0), Random.Range(-60f, 60f));
    }

    private static void Spawn(Vector2 position, int value, float angle)
    {
        var go = new GameObject("Spark");
        go.transform.position = position + Vector2.up * 0.3f;
        var p = go.AddComponent<SparkPickup>();
        p._value = value;
        float a = (90f + angle) * Mathf.Deg2Rad;
        p._velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(4f, 7f);
        ProgressionArt art = ProgressionArt.Instance;
        p._frames = art != null ? art.Spark : null;
        p._sr = go.AddComponent<SpriteRenderer>();
        p._sr.sortingOrder = 31;
        if (p._frames != null && p._frames.Length > 0) p._sr.sprite = p._frames[0];
        var player = GameObject.FindGameObjectWithTag("Player");
        p._target = player != null ? player.transform : null;
    }

    private int _value;

    private void Update()
    {
        _age += Time.deltaTime;
        if (_frames != null && _frames.Length > 0)
            _sr.sprite = _frames[SpriteAnimationClock.FrameIndex(_age, 10f, _frames.Length, true)];
        if (_age > Life || _target == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 pos = transform.position;
        if (_age < MagnetDelay)
        {
            _velocity += Vector2.down * 18f * Time.deltaTime;     // pop out and arc
            _velocity *= 1f - 2f * Time.deltaTime;
        }
        else
        {
            Vector2 to = (Vector2)_target.position + Vector2.up * 0.2f - pos;
            if (to.magnitude < CollectDistance)
            {
                Progress.AddSparks(_value);
                Sfx.Play("spark_pickup", pos, 0.55f, 1f + Random.Range(-0.05f, 0.12f), 0f);
                Destroy(gameObject);
                return;
            }
            float speed = MagnetSpeed * Mathf.Min(1f, (_age - MagnetDelay) * 3f + 0.3f);
            _velocity = Vector2.Lerp(_velocity, to.normalized * speed, 8f * Time.deltaTime);
        }
        transform.position = pos + _velocity * Time.deltaTime;
    }
}
