using System;
using System.Collections.Generic;

// Phase 6 progression rules (pure C#, tested in ProgressionTests). See Docs/Systems/Progression.md.
//
//   Abilities  - granted by the dragon as it grows (bosses) or at ember shrines; gate parts of the world
//   Sparks     - currency dropped by enemies, spent on skills at hearths
//   Skills     - SkillCatalog: small passive upgrades, some need an earlier skill or an ability
//   Heart shards - 4 = one more heart
//   PlayerStats  - everything above turned into numbers the player/dragon use

public enum Ability { Fireball, CandleLight, EmberWings }

public static class AbilityIds
{
    public const string Fireball = "fireball", CandleLight = "light", EmberWings = "wings";

    public static string Of(Ability a) => a switch
    {
        Ability.Fireball => Fireball,
        Ability.CandleLight => CandleLight,
        _ => EmberWings,
    };

    public static bool TryParse(string id, out Ability ability)
    {
        switch ((id ?? "").Trim().ToLowerInvariant())
        {
            case Fireball: ability = Ability.Fireball; return true;
            case CandleLight: case "candle": ability = Ability.CandleLight; return true;
            case EmberWings: case "doublejump": ability = Ability.EmberWings; return true;
            default: ability = Ability.Fireball; return false;
        }
    }

    public static string DisplayName(Ability a) => a switch
    {
        Ability.Fireball => "Fireball",
        Ability.CandleLight => "Candle Light",
        _ => "Ember Wings",
    };

    public static string HowTo(Ability a) => a switch
    {
        Ability.Fireball => "Press F (or RT) to hurl a fireball. It costs one ember and burns thorny bramble.",
        Ability.CandleLight => "The little dragon glows brighter. You can now find your way through dark caves.",
        _ => "Press JUMP again in mid-air to jump a second time.",
    };
}

// 5.6: three skill TREES (Spider-Man-style): each is 4 tiers deep with two or three paths that cross,
// so there are several routes to its capstone. A skill needs ANY ONE of its parents (`Parents`), plus:
//   - StageGate: the dragon must have grown this far (tier 3 = stage 2, capstones = stage 3);
//   - TreeGate:  this many skills already learned in the same tree (capstones: 4);
//   - RequiresAbility: e.g. fireball upgrades need the Fireball.
// Respec is free at a hearth: a whole tree (or everything) is refunded in sparks (SkillTree.Refund).
// Old saves keep working: every Phase 6 skill id still exists.
public enum SkillBranch { Blade, Guard, Kindred }

public class SkillDef
{
    public string Id, Name, Description;
    public SkillBranch Branch;
    public int Tier;                       // 0..3 (row in its tree)
    public int Column;                     // 0..2 (path in its tree)
    public int Cost;
    public string[] Parents;               // needs ANY one of these (null = a root)
    public Ability? RequiresAbility;
    public int StageGate;                  // min dragon stage (0 = none)
    public int TreeGate;                   // min skills already learned in this tree
    public bool Capstone => TreeGate > 0;

    // The first parent (kept for callers that show one requirement).
    public string Requires => Parents != null && Parents.Length > 0 ? Parents[0] : null;
}

public static class SkillCatalog
{
    private static SkillDef S(string id, string name, SkillBranch b, int tier, int col, int cost, string desc,
                              string[] parents = null, Ability? ability = null, int stage = 0, int tree = 0) =>
        new SkillDef { Id = id, Name = name, Branch = b, Tier = tier, Column = col, Cost = cost, Description = desc,
                       Parents = parents, RequiresAbility = ability, StageGate = stage, TreeGate = tree };

    private static string[] Any(params string[] ids) => ids;

    public static readonly SkillDef[] All =
    {
        // ---- BLADE: offence ----
        S("keen_edge", "Keen Edge", SkillBranch.Blade, 0, 0, 30, "Sword hits break posture 30% faster."),
        S("quick_draw", "Quick Draw", SkillBranch.Blade, 0, 1, 30, "Recover from each swing 20% faster."),
        S("heavy_finisher", "Heavy Finisher", SkillBranch.Blade, 1, 0, 60, "The third hit of the combo deals +1 damage.", Any("keen_edge")),
        S("ember_edge", "Ember Edge", SkillBranch.Blade, 1, 1, 60, "A combo finisher that lands gives 1 ember.", Any("keen_edge", "quick_draw")),
        S("riposte", "Riposte", SkillBranch.Blade, 2, 0, 90, "A perfect parry also cuts the attacker for 1 damage.", Any("heavy_finisher"), stage: 2),
        S("executioner", "Executioner", SkillBranch.Blade, 2, 1, 90, "Finishing a posture-broken foe heals 1 heart.", Any("heavy_finisher", "ember_edge"), stage: 2),
        S("ember_blade", "Ember Blade", SkillBranch.Blade, 3, 0, 150, "After a perfect parry, your next sword hit deals +2 damage and double posture.",
          Any("riposte", "executioner"), stage: 3, tree: 4),

        // ---- GUARD: defence and parry ----
        S("steady_hand", "Steady Hand", SkillBranch.Guard, 0, 0, 40, "The perfect-parry window is a little longer."),
        S("iron_stance", "Iron Stance", SkillBranch.Guard, 0, 1, 40, "Imperfect parries fill your guard 30% less."),
        S("thick_cloak", "Thick Cloak", SkillBranch.Guard, 1, 0, 80, "Heavy hits (2+ damage) deal 1 less.", Any("steady_hand", "iron_stance")),
        S("light_feet", "Light Feet", SkillBranch.Guard, 1, 1, 60, "Your dash recharges 30% faster.", Any("iron_stance")),
        S("second_wind", "Second Wind", SkillBranch.Guard, 2, 0, 120, "Once per rest, a lethal hit leaves you at 1 heart instead.", Any("thick_cloak"), stage: 2),
        S("counterweight", "Counterweight", SkillBranch.Guard, 2, 1, 100, "Perfect parries deal 50% more posture damage.", Any("thick_cloak", "light_feet"), stage: 2),
        S("sun_parry", "Sun Parry", SkillBranch.Guard, 3, 0, 150, "A perfect parry releases a flare that staggers every foe nearby.",
          Any("second_wind", "counterweight"), stage: 3, tree: 4),

        // ---- KINDRED: embers, fire and the dragon ----
        S("kindling", "Kindling", SkillBranch.Kindred, 0, 0, 40, "Hold 2 more embers."),
        S("dragons_gift", "Dragon's Gift", SkillBranch.Kindred, 0, 1, 40, "The little dragon sniffs out 25% more sparks from fallen foes."),
        S("ember_mend", "Ember Mend", SkillBranch.Kindred, 1, 0, 60, "Press Q (or B) to spend 3 embers and heal 1 heart.", Any("kindling")),
        S("blaze", "Blaze", SkillBranch.Kindred, 1, 1, 60, "Fireballs deal +1 damage.", Any("kindling", "dragons_gift"), Ability.Fireball),
        S("warm_heart", "Warm Heart", SkillBranch.Kindred, 2, 0, 100, "Ember Mend costs only 2 embers.", Any("ember_mend"), stage: 2),
        S("flame_burst", "Flame Burst", SkillBranch.Kindred, 2, 1, 100, "Fireballs explode, hitting everything nearby.", Any("blaze"), stage: 2),
        S("updraft", "Updraft", SkillBranch.Kindred, 2, 2, 80, "The second jump also refreshes your air dash.", Any("ember_mend", "blaze"), Ability.EmberWings),
        S("ember_surge", "Ember Surge", SkillBranch.Kindred, 3, 0, 150, "While your embers are full, sword hits deal +1 damage.",
          Any("warm_heart", "flame_burst", "updraft"), stage: 3, tree: 4),
    };

    public static readonly SkillBranch[] Trees = { SkillBranch.Blade, SkillBranch.Guard, SkillBranch.Kindred };

    public static SkillDef Find(string id) => Array.Find(All, s => s.Id == id);

    public static IEnumerable<SkillDef> InBranch(SkillBranch branch)
    {
        foreach (SkillDef s in All) if (s.Branch == branch) yield return s;
    }

    public static string TreeName(SkillBranch b) => b switch
    {
        SkillBranch.Blade => "Blade",
        SkillBranch.Guard => "Guard",
        _ => "Kindred",
    };

    public static string TreeBlurb(SkillBranch b) => b switch
    {
        SkillBranch.Blade => "Strike harder, faster, and turn every opening into a kill.",
        SkillBranch.Guard => "Read the blow, turn it aside, and outlast anything.",
        _ => "Embers, fire and the bond with the little dragon.",
    };
}

public enum SkillStatus { Owned, Available, TooExpensive, NeedsSkill, NeedsAbility, NeedsStage, NeedsTree, Unknown }

public static class SkillTree
{
    public static int OwnedIn(SaveData data, SkillBranch branch)
    {
        int n = 0;
        if (data == null) return 0;
        foreach (SkillDef s in SkillCatalog.InBranch(branch)) if (data.HasSkill(s.Id)) n++;
        return n;
    }

    public static bool ParentsMet(SaveData data, SkillDef s)
    {
        if (s.Parents == null || s.Parents.Length == 0) return true;
        foreach (string p in s.Parents) if (data.HasSkill(p)) return true;
        return false;
    }

    public static SkillStatus StatusOf(SaveData data, string id)
    {
        SkillDef s = SkillCatalog.Find(id);
        if (s == null || data == null) return SkillStatus.Unknown;
        if (data.HasSkill(id)) return SkillStatus.Owned;
        if (!ParentsMet(data, s)) return SkillStatus.NeedsSkill;
        if (s.RequiresAbility.HasValue && !data.HasAbility(s.RequiresAbility.Value)) return SkillStatus.NeedsAbility;
        if (s.StageGate > 0 && data.DragonStage < s.StageGate) return SkillStatus.NeedsStage;
        if (s.TreeGate > 0 && OwnedIn(data, s.Branch) < s.TreeGate) return SkillStatus.NeedsTree;
        return data.Sparks >= s.Cost ? SkillStatus.Available : SkillStatus.TooExpensive;
    }

    // Spends the sparks and records the skill. Returns the status that applied (Owned on success).
    public static SkillStatus TryBuy(SaveData data, string id)
    {
        SkillStatus status = StatusOf(data, id);
        if (status != SkillStatus.Available) return status;
        data.TrySpendSparks(SkillCatalog.Find(id).Cost);
        data.Skills.Add(id);
        return SkillStatus.Owned;
    }

    // Sparks a refund would return (one tree, or all trees when branch is null).
    public static int RefundValue(SaveData data, SkillBranch? branch = null)
    {
        int total = 0;
        if (data == null) return 0;
        foreach (SkillDef s in SkillCatalog.All)
            if ((branch == null || s.Branch == branch) && data.HasSkill(s.Id)) total += s.Cost;
        return total;
    }

    // RESPEC: forget the skills (one tree, or all) and get every spark back. Unknown ids in the save are kept.
    // Returns the sparks refunded.
    public static int Refund(SaveData data, SkillBranch? branch = null)
    {
        if (data == null) return 0;
        int total = RefundValue(data, branch);
        data.Skills.RemoveAll(id =>
        {
            SkillDef s = SkillCatalog.Find(id);
            return s != null && (branch == null || s.Branch == branch);
        });
        data.AddSparks(total);
        return total;
    }
}

// The numbers that come out of progression. Defaults (no save) = a fresh game.
public struct PlayerStats
{
    public const int BaseHearts = 5, ShardsPerHeart = 4, BaseEmber = 5;

    public int MaxHealth;
    public int MaxEmber;
    public float PostureMultiplier;      // sword posture damage
    public int FinisherBonus;            // extra damage on the combo's last hit
    public bool Riposte;
    public float PerfectWindowBonus;     // seconds added to ParryTimer.PerfectWindow
    public bool ThickCloak;              // heavy hits -1
    public bool SecondWind;
    public bool CanMend;
    public int MendCost;
    public bool HasFireball, HasLight, HasDoubleJump;
    public int FireballDamage;
    public bool FireballBurst;
    public bool Updraft;
    public int DragonStage;
    // 5.6 skill trees
    public float SwingRecovery;          // multiplier on combo recovery (Quick Draw)
    public bool EmberEdge, Executioner, EmberBlade, SunParry, EmberSurge;
    public float GuardFill;              // multiplier on guard filled by imperfect parries (Iron Stance)
    public float DashCooldown;           // multiplier (Light Feet)
    public float ParryPosture;           // multiplier on perfect-parry posture damage (Counterweight)
    public float SparkMultiplier;        // Dragon's Gift

    public static PlayerStats From(SaveData d)
    {
        d ??= new SaveData();
        bool S(string id) => d.HasSkill(id);
        return new PlayerStats
        {
            MaxHealth = BaseHearts + d.HeartShards / ShardsPerHeart,
            MaxEmber = BaseEmber + (S("kindling") ? 2 : 0),
            PostureMultiplier = S("keen_edge") ? 1.3f : 1f,
            FinisherBonus = S("heavy_finisher") ? 1 : 0,
            Riposte = S("riposte"),
            PerfectWindowBonus = S("steady_hand") ? 0.04f : 0f,
            ThickCloak = S("thick_cloak"),
            SecondWind = S("second_wind"),
            CanMend = S("ember_mend"),
            MendCost = S("warm_heart") ? 2 : 3,
            HasFireball = d.HasAbility(Ability.Fireball),
            HasLight = d.HasAbility(Ability.CandleLight),
            HasDoubleJump = d.HasAbility(Ability.EmberWings),
            FireballDamage = 2 + (S("blaze") ? 1 : 0),
            FireballBurst = S("flame_burst"),
            Updraft = S("updraft"),
            DragonStage = Math.Max(1, Math.Min(3, d.DragonStage)),
            SwingRecovery = S("quick_draw") ? 0.8f : 1f,
            EmberEdge = S("ember_edge"),
            Executioner = S("executioner"),
            EmberBlade = S("ember_blade"),
            SunParry = S("sun_parry"),
            EmberSurge = S("ember_surge"),
            GuardFill = S("iron_stance") ? 0.7f : 1f,
            DashCooldown = S("light_feet") ? 0.7f : 1f,
            ParryPosture = S("counterweight") ? 1.5f : 1f,
            SparkMultiplier = S("dragons_gift") ? 1.25f : 1f,
        };
    }

    // Damage after Thick Cloak.
    public int ReduceDamage(int amount) => ThickCloak && amount >= 2 ? amount - 1 : amount;
}
