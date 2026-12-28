using UnityEngine;

// Recipes for ambient particle systems (fireflies, falling leaves, cave dust, hearth embers).
// The room builder calls these in the editor so the systems are saved into the room scenes; they only
// use the ParticleSystem API, so they'd work at runtime too. Sprites come from Tools/ArtGen/backdrop.py.
public static class AtmosphereFx
{
    public const int FireflyOrder = 6, LeafOrder = 7, DustOrder = 6, EmberOrder = 3;

    // Drifting, softly blinking lights near the ground.
    public static void Fireflies(ParticleSystem ps, Vector2 areaSize, Sprite sprite, Material material)
    {
        float area = areaSize.x * areaSize.y;
        Base(ps, sprite, material, FireflyOrder, Mathf.Clamp(area / 25f, 4f, 30f), 900);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
        main.startColor = Color.white;
        var emission = ps.emission;
        emission.rateOverTime = Mathf.Clamp(area / 60f, 1f, 8f);
        Box(ps, areaSize);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.25f;
        noise.scrollSpeed = 0.15f;

        // fade in, blink a few times, fade out
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.2f, 0.3f),
                          new GradientAlphaKey(1f, 0.45f), new GradientAlphaKey(0.3f, 0.65f), new GradientAlphaKey(1f, 0.8f),
                          new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    // Leaves tumbling down from the canopy.
    public static void Leaves(ParticleSystem ps, Vector2 areaSize, Sprite[] sprites, Material material)
    {
        Base(ps, sprites[0], material, LeafOrder, 25f, 901);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.32f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.02f;
        var emission = ps.emission;
        emission.rateOverTime = Mathf.Clamp(areaSize.x / 14f, 0.5f, 3f);
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(areaSize.x, 0.5f, 1f);
        shape.position = new Vector3(0f, areaSize.y * 0.5f, 0f);   // from the top edge

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.5f);       // a light breeze
        vel.y = new ParticleSystem.MinMaxCurve(-0.45f, -0.25f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 0.4f;
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
        FadeInOut(ps, 0.1f, 0.85f);

        var sheet = ps.textureSheetAnimation;
        for (int i = 1; i < sprites.Length; i++) sheet.AddSprite(sprites[i]);
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);                       // no flipbook...
        sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);                   // ...a random leaf each (normalised)
    }

    // Slow motes hanging in the cave air.
    public static void Dust(ParticleSystem ps, Vector2 areaSize, Sprite sprite, Material material)
    {
        float area = areaSize.x * areaSize.y;
        Base(ps, sprite, material, DustOrder, Mathf.Clamp(area / 8f, 10f, 90f), 902);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
        var emission = ps.emission;
        emission.rateOverTime = Mathf.Clamp(area / 18f, 2f, 10f);
        Box(ps, areaSize);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.12f;
        noise.frequency = 0.2f;
        FadeInOut(ps, 0.2f, 0.75f);
    }

    // Sparks rising from a fire.
    public static void Embers(ParticleSystem ps, Sprite sprite, Material material)
    {
        Base(ps, sprite, material, EmberOrder, 20f, 903);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
        var emission = ps.emission;
        emission.rateOverTime = 7f;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.15f;
        shape.rotation = new Vector3(-90f, 0f, 0f);   // cone points up (+Y)
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.5f;
        noise.frequency = 1.2f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        FadeInOut(ps, 0.05f, 0.6f);
    }

    // Cinder Heights (Phase 7): embers drifting up across the whole room from the bottom edge.
    public static void Embers(ParticleSystem ps, Sprite sprite, Material material, Vector2 areaSize)
    {
        Base(ps, sprite, material, FireflyOrder, Mathf.Clamp(areaSize.x * 1.5f, 15f, 70f), 904);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.2f);
        var emission = ps.emission;
        emission.rateOverTime = Mathf.Clamp(areaSize.x / 4f, 3f, 14f);
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(areaSize.x, 0.5f, 1f);
        shape.rotation = new Vector3(-90f, 0f, 0f);   // emit up (+Y)
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 0.5f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        FadeInOut(ps, 0.1f, 0.7f);
    }

    // ---------------------------------------------------------------- shared

    private static void Base(ParticleSystem ps, Sprite sprite, Material material, int order, float maxParticles, uint seed)
    {
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;                                        // the room is already "alive" when you enter
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.CeilToInt(maxParticles);
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        ps.useAutoRandomSeed = false;
        ps.randomSeed = seed;

        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Sprites;
        while (sheet.spriteCount > 0) sheet.RemoveSprite(0);
        sheet.AddSprite(sprite);

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = material;
        r.sortingOrder = order;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.alignment = ParticleSystemRenderSpace.View;
    }

    private static void Box(ParticleSystem ps, Vector2 areaSize)
    {
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(areaSize.x, areaSize.y, 0.1f);
    }

    private static void FadeInOut(ParticleSystem ps, float inAt, float outFrom)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inAt), new GradientAlphaKey(1f, outFrom),
                          new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }
}
