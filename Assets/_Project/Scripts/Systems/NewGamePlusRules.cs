using System.Collections.Generic;

// Phase 10: New Game+ (pure C#, tested in NewGamePlusTests).
// After the ending, breaking the memento in the hut starts the journey again:
//   kept  : skills, sparks, heart shards, play time
//   reset : the world (rooms, hearths, flags, pickups), the dragon (back in the net, stage 1), its abilities
//   harder: enemies hit x1.5, have x1.3 posture and x1.25 health; extra "remix" enemies appear (layout '?')
public static class NewGamePlusRules
{
    public static bool CanBegin(SaveData d) =>
        d != null && d.HasFlag(WorldFlags.GameComplete) && d.HasFlag(WorldFlags.Memento);

    public static SaveData Next(SaveData done)
    {
        var d = new SaveData
        {
            NewGamePlus = done.NewGamePlus + 1,
            Sparks = done.Sparks,
            PlayTime = done.PlayTime,
            Skills = new List<string>(done.Skills),
        };
        foreach (string c in done.Collected)
            if (c.StartsWith(SaveData.ShardPrefix)) d.Collected.Add(c);
        return d;
    }

    // NG+1 = x1.5; every further cycle adds a little, capped.
    public static float DamageMultiplier(int level) => level <= 0 ? 1f : System.Math.Min(2.5f, 1.5f + 0.25f * (level - 1));
    public static float PostureMultiplier(int level) => level <= 0 ? 1f : System.Math.Min(2f, 1.3f + 0.15f * (level - 1));
    public static float HealthMultiplier(int level) => level <= 0 ? 1f : System.Math.Min(2f, 1.25f + 0.15f * (level - 1));

    public static int ScaleHealth(int health, int level) =>
        level <= 0 ? health : System.Math.Max(health, (int)System.Math.Round(health * HealthMultiplier(level)));
}

// Scales integer damage by a fractional multiplier without losing the fraction:
// at x1.5, hits of 1 deal 1, 2, 1, 2... (the remainder carries to the next hit).
public class DamageScaler
{
    private float _carry;

    public int Scale(int amount, float multiplier)
    {
        if (amount <= 0 || multiplier <= 1f) return amount;
        float exact = amount * multiplier + _carry;
        int whole = (int)exact;
        _carry = exact - whole;
        return System.Math.Max(amount, whole);
    }

    public void Reset() => _carry = 0f;
}
