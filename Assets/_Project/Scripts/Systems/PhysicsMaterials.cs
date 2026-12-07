using UnityEngine;

// Shared physics materials created from code.
public static class PhysicsMaterials
{
    private static PhysicsMaterial2D _frictionless;

    // Zero friction. Characters set their own velocity every physics step, so they don't need
    // friction to stop. With the default friction (0.4), pushing into a wall mid-air pins the body
    // against it: the push presses into the wall, friction holds it up and gravity can't pull it down.
    public static PhysicsMaterial2D Frictionless
    {
        get
        {
            if (_frictionless == null)
                _frictionless = new PhysicsMaterial2D("Frictionless (runtime)") { friction = 0f, bounciness = 0f };
            return _frictionless;
        }
    }

    // Applies to every collider on the body that doesn't have its own material.
    public static void MakeFrictionless(Rigidbody2D body)
    {
        if (body != null) body.sharedMaterial = Frictionless;
    }
}
