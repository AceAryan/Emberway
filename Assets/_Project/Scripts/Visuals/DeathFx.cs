using UnityEngine;

// 5.6 Polish: enemies don't just vanish. Their body is copied into a "corpse" that is knocked away,
// burns down to ash and crumbles into falling ash and rising embers. Bosses smoulder longer, crack with
// ember bursts, then collapse. Runs on its own object, so the enemy itself can be destroyed at once.
public static class DeathFx
{
    public static readonly Color Ash = new Color(0.24f, 0.2f, 0.22f, 1f);

    public static void Crumble(SpriteRenderer source, Vector2 knockDirection, bool big)
    {
        if (source == null || source.sprite == null) return;
        var go = new GameObject(big ? "Boss Remains" : "Remains");
        go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        go.transform.localScale = source.transform.lossyScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.flipY = source.flipY;
        sr.sharedMaterial = source.sharedMaterial;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder;
        sr.color = Color.white;
        go.AddComponent<Remains>().Begin(knockDirection.x >= 0f ? 1f : -1f, big);
    }

    // A one-shot burst of ash (falls) and embers (rise) over an area.
    public static void Burst(Vector3 center, Vector2 area, int count, bool unscaled)
    {
        Particles(center, area, count, unscaled, ash: true);
        Particles(center, area, Mathf.Max(4, count / 2), unscaled, ash: false);
    }

    private static void Particles(Vector3 center, Vector2 area, int count, bool unscaled, bool ash)
    {
        var go = new GameObject(ash ? "FX Ash" : "FX Embers");
        go.transform.position = center;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.useUnscaledTime = unscaled;
        main.startLifetime = ash ? new ParticleSystem.MinMaxCurve(0.5f, 1.1f) : new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.startSpeed = ash ? new ParticleSystem.MinMaxCurve(0.3f, 1.6f) : new ParticleSystem.MinMaxCurve(0.8f, 2.6f);
        main.startSize = ash ? new ParticleSystem.MinMaxCurve(0.06f, 0.14f) : new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = ash
            ? new ParticleSystem.MinMaxGradient(new Color(0.32f, 0.28f, 0.3f), new Color(0.16f, 0.13f, 0.15f))
            : new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.45f), new Color(1f, 0.4f, 0.12f));
        main.gravityModifier = ash ? 0.45f : -0.12f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(Mathf.Max(0.1f, area.x), Mathf.Max(0.1f, area.y), 0.1f);
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(ash ? Color.white : new Color(1f, 0.4f, 0.1f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sortingOrder = ash ? 21 : 40;
        r.sharedMaterial = SharedMaterial;
        ps.Play();
    }

    private static Material _material;
    private static Material SharedMaterial => _material != null ? _material
        : _material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default"));

    // Pop -> burn to ash -> crumble. Bosses use unscaled time (the victory slow-motion would drag it out).
    private class Remains : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private bool _big;
        private float _dir, _t, _floorY, _height;
        private Vector2 _velocity;
        private Vector3 _baseScale;
        private int _cracks;
        private bool _crumbled, _landed;
        private float _crumbleY, _crumbleT;

        private float Burn => _big ? 1.4f : 0.28f;
        private float Fall => _big ? 0.9f : 0.4f;

        public void Begin(float dir, bool big)
        {
            _sr = GetComponent<SpriteRenderer>();
            _dir = dir;
            _big = big;
            _height = _sr.bounds.size.y;
            // the remains rest on the ground below (flyers drop out of the air); sprites pivot at their centre
            _floorY = transform.position.y;
            RaycastHit2D hit = Physics2D.Raycast(_sr.bounds.center, Vector2.down, 30f, LayerMask.GetMask("Ground"));
            if (hit.collider != null) _floorY = Mathf.Min(_floorY, hit.point.y + _height * 0.5f);
            _baseScale = transform.localScale;
            _velocity = big ? Vector2.zero : new Vector2(dir * 3.2f, 4.5f);
        }

        private void Update()
        {
            float dt = _big ? Time.unscaledDeltaTime : Time.deltaTime;
            _t += dt;

            // the knock: a little hop away from the blow (bosses just drop), then rest on the ground
            if (!_crumbled)
            {
                _velocity.y -= 22f * dt;
                Vector3 p = transform.position + (Vector3)(_velocity * dt);
                if (p.y <= _floorY && _velocity.y <= 0f) { p.y = _floorY; _velocity = new Vector2(_velocity.x * 0.4f, 0f); _landed = true; }
                transform.position = p;
                transform.rotation = _big
                    ? Quaternion.Euler(0f, 0f, Random.Range(-2.5f, 2.5f))                       // smouldering shudder
                    : Quaternion.Euler(0f, 0f, -_dir * Mathf.Min(1f, _t / Burn) * 18f);       // tipping over
            }

            if (_t < Burn || (!_landed && _t < Burn + 1.5f))   // still falling: keep burning until it lands
            {
                // white-hot for a blink, then it chars down to ash
                float k = Mathf.Min(1f, _t / Burn);
                _sr.color = k < 0.15f ? Color.Lerp(new Color(1f, 0.7f, 0.5f), Color.white, k / 0.15f)
                                      : Color.Lerp(new Color(1f, 0.55f, 0.35f), Ash, (k - 0.15f) / 0.85f);
                if (_big)
                {
                    // smouldering: the body cracks open with embers
                    if (_t > _cracks * 0.32f && _cracks < 4)
                    {
                        _cracks++;
                        Vector2 at = (Vector2)_sr.bounds.center + Vector2.Scale(Random.insideUnitCircle * 0.5f, _sr.bounds.size);
                        Particles(at, Vector2.one * 0.4f, 14, true, ash: false);
                        Sfx.Play("poof", at, 0.5f, 0.7f);
                        CameraShake.Shake(0.15f, 0.12f);
                    }
                }
                return;
            }

            if (!_crumbled)
            {
                _crumbled = true;
                _crumbleT = _t;
                _crumbleY = transform.position.y;
                Bounds b = _sr.bounds;
                Burst(b.center, b.size, _big ? 90 : 26, _big);
                if (_big) CameraShake.Shake(0.5f, 0.3f);
            }
            float f = Mathf.Clamp01((_t - _crumbleT) / Fall);
            // collapse from the top down, keeping the feet on the ground
            transform.localScale = new Vector3(_baseScale.x * (1f + 0.15f * f), _baseScale.y * (1f - f), _baseScale.z);
            if (_big) transform.rotation = Quaternion.identity;
            Vector3 pos = transform.position;
            pos.y = _crumbleY - _height * 0.5f * f;
            transform.position = pos;
            Color c = Ash;
            c.a = 1f - f * f;
            _sr.color = c;
            if (f >= 1f) Destroy(gameObject);
        }
    }
}
