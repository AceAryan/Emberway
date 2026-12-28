using System.Collections;
using UnityEngine;

// Phase 8 game feel for Mira:
//   DashTrail   fading afterimages while she dashes (copies of her current sprite, tinted ember)
//   DeathBurst  she breaks into embers when she falls; they gather again when she respawns
public static class PlayerFx
{
    private static readonly Color TrailTint = new Color(1f, 0.55f, 0.25f, 0.55f);

    public static void Afterimage(SpriteRenderer source)
    {
        if (source == null || source.sprite == null) return;
        var go = new GameObject("Afterimage");
        go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        go.transform.localScale = source.transform.lossyScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.sharedMaterial = source.sharedMaterial;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder - 1;
        sr.color = TrailTint;
        go.AddComponent<Fader>().Begin(0.22f);
    }

    public static void DeathBurst(Vector3 position) => Embers(position, 46, false);

    public static void Gather(Vector3 position) => Embers(position, 30, true);

    private static void Embers(Vector3 position, int count, bool inward)
    {
        var go = new GameObject(inward ? "FX Gather" : "FX Death");
        go.transform.position = position;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.useUnscaledTime = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        main.startSpeed = inward ? new ParticleSystem.MinMaxCurve(-3.5f, -2f) : new ParticleSystem.MinMaxCurve(1.5f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.45f), new Color(1f, 0.45f, 0.15f));
        main.gravityModifier = inward ? 0f : -0.15f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = inward ? 1.6f : 0.35f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sortingOrder = 41;
        r.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default"));
        ProgressionArt art = ProgressionArt.Instance;
        if (art != null && art.Spark != null && art.Spark.Length > 0)
        {
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Sprites;
            tsa.SetSprite(0, art.Spark[0]);
        }
        ps.Play();
    }

    private class Fader : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _time, _left;
        private Color _start;

        public void Begin(float time)
        {
            _sr = GetComponent<SpriteRenderer>();
            _start = _sr.color;
            _time = _left = time;
        }

        private void Update()
        {
            _left -= Time.deltaTime;
            if (_left <= 0f) { Destroy(gameObject); return; }
            _sr.color = new Color(_start.r, _start.g, _start.b, _start.a * (_left / _time));
        }
    }
}
