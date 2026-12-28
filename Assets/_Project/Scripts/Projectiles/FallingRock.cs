using System.Collections;
using UnityEngine;

// A rock that falls from the top of a boss arena (Phase 7): a red warning glow appears on the floor
// first, then the rock drops (unblockable: get out from under it).
public static class FallingRock
{
    private const float WarningTime = 0.9f;

    public static void Drop(Enemy owner, BossArt art, Vector2 top, float floorY, float delay, int damage, float knockback)
    {
        var host = new GameObject("FallingRock");
        host.AddComponent<Runner>().StartCoroutine(Run(host, owner, art, top, floorY, delay, damage, knockback));
    }

    private static IEnumerator Run(GameObject host, Enemy owner, BossArt art, Vector2 top, float floorY, float delay,
                                   int damage, float knockback)
    {
        yield return new WaitForSeconds(delay);
        // warning marker on the floor below
        var mark = new GameObject("Warning");
        mark.transform.position = new Vector3(top.x, floorY + 0.15f, 0f);
        var sr = mark.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 29;
        sr.color = new Color(1f, 0.35f, 0.25f, 0.9f);
        if (art.Warning != null && art.Warning.Length > 0) sr.sprite = art.Warning[0];
        float t = 0f;
        while (t < WarningTime)
        {
            t += Time.deltaTime;
            if (art.Warning != null && art.Warning.Length > 0) sr.sprite = art.Warning[(int)(t * 10f) % art.Warning.Length];
            yield return null;
        }
        Object.Destroy(mark);
        if (owner != null)
        {
            var rock = Projectile.Spawn<Projectile>(art.Rock, top, 0.3f, 8f, true);
            rock.Launch(owner, Vector2.down * 4f, Vector2.down * 30f, damage, knockback, 3f, 0f);
            rock.Unblockable = true;
            Sfx.Play("rock_fall", top, 0.8f);
        }
        Object.Destroy(host);
    }

    private class Runner : MonoBehaviour { }
}
