using System;

// Boss rules (Phase 7). Pure C#, tested in BossTests.

// A boss fight in phases, by remaining health. Thresholds are health fractions, highest first:
// { 0.6, 0.3 } = phase 0 above 60 %, phase 1 down to 30 %, phase 2 below. Phases never go back.
public class BossPhases
{
    private readonly float[] _thresholds;

    public int Phase { get; private set; }
    public int Count => _thresholds.Length + 1;

    public BossPhases(params float[] thresholds)
    {
        _thresholds = (float[])(thresholds ?? new float[0]).Clone();
        Array.Sort(_thresholds);
        Array.Reverse(_thresholds);
    }

    // Returns true when the fight entered a new (later) phase.
    public bool Update(float healthFraction)
    {
        int p = 0;
        while (p < _thresholds.Length && healthFraction <= _thresholds[p]) p++;
        if (p <= Phase) return false;
        Phase = p;
        return true;
    }

    public void Reset() => Phase = 0;
}

public class BossDef
{
    public string Id;
    public string Title;
    public string Subtitle;
    public int EvolvesDragonTo;          // 0 = no evolution
    public Ability? Grants;
    public int Sparks;
    public string VictoryLine;
}

public static class BossCatalog
{
    public const string Hunters = "hunters";
    public const string Gloom = "gloom";
    public const string Cinder = "cinder";

    public static readonly BossDef[] All =
    {
        new BossDef
        {
            Id = Hunters, Title = "The Hunters", Subtitle = "They want their prize back",
            EvolvesDragonTo = 2, Grants = Ability.Fireball, Sparks = 80,
            VictoryLine = "The hunters flee into the trees. The little dragon glows... and grows.",
        },
        new BossDef
        {
            Id = Gloom, Title = "Gloomwing", Subtitle = "Mother of the Hollows",
            EvolvesDragonTo = 3, Grants = Ability.EmberWings, Sparks = 140,
            VictoryLine = "Light returns to the Hollows. The dragon's wings unfurl.",
        },
        new BossDef
        {
            Id = Cinder, Title = "The Ashen Warden", Subtitle = "Keeper of the Heights",
            EvolvesDragonTo = 0, Grants = null, Sparks = 200,
            VictoryLine = "The Warden kneels. Beyond it, the old gateway hums awake.",
        },
    };

    public static BossDef Find(string id) => Array.Find(All, b => b.Id == id);
}
