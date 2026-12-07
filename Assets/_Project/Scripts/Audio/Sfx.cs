using UnityEngine;

// The one-line way to make a sound:  Sfx.Play("hit", transform.position);
// Ids are clip names in Resources/Audio/Sfx without the variant number (see AudioManager).
public static class Sfx
{
    // Positional: panned / faded / muffled by distance from the camera.
    public static void Play(string id, Vector2 position, float volume = 1f, float pitch = 1f, float pitchJitter = 0.05f)
    {
        AudioManager m = AudioManager.Ensure();
        m.Play(id, position, null, volume, Jitter(pitch, pitchJitter));
    }

    // Positional and moving with `follow` (a voice line from a walking hunter).
    public static void Follow(string id, Transform follow, float volume = 1f, float pitch = 1f, float pitchJitter = 0.05f)
    {
        if (follow == null) return;
        AudioManager.Ensure().Play(id, null, follow, volume, Jitter(pitch, pitchJitter));
    }

    // Not in the world: UI, notices, the player's own "in your head" feedback.
    public static void UI(string id, float volume = 1f, float pitch = 1f)
    {
        AudioManager.Ensure().Play(id, null, null, volume, pitch);
    }

    private static float Jitter(float pitch, float amount) => pitch * (1f + Random.Range(-amount, amount));
}
