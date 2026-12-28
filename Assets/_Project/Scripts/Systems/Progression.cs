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

public enum SkillBranch { Blade, Guard, Ember, Fire }

public class SkillDef
{
    public string Id, Name, Description;
    public SkillBranch Branch;
    public int Cost;
    public string Requires;                // another skill id, or null
    public Ability? RequiresAbility;       // e.g. fireball upgrades need the Fireball
}

public static class SkillCatalog
{
    public static readonly SkillDef[] All =
    {
        new SkillDef { Id = "keen_edge", Name = "Keen Edge", Branch = SkillBranch.Blade, Cost = 30,
                       Description = "Sword hits break posture 30% faster." },
        new SkillDef { Id = "heavy_finisher", Name = "Heavy Finisher", Branch = SkillBranch.Blade, Cost = 60, Requires = "keen_edge",
                       Description = "The third hit of the combo deals +1 damage." },
        new SkillDef { Id = "riposte", Name = "Riposte", Branch = SkillBranch.Blade, Cost = 90, Requires = "heavy_finisher",
                       Description = "A perfect parry also cuts the attacker for 1 damage." },

        new SkillDef { Id = "steady_hand", Name = "Steady Hand", Branch = SkillBranch.Guard, Cost = 40,
                       Description = "The perfect-parry window is a little longer." },
        new SkillDef { Id = "thick_cloak", Name = "Thick Cloak", Branch = SkillBranch.Guard, Cost = 80, Requires = "steady_hand",
                       Description = "Heavy hits (2+ damage) deal 1 less." },
        new SkillDef { Id = "second_wind", Name = "Second Wind", Branch = SkillBranch.Guard, Cost = 120, Requires = "thick_cloak",
                       Description = "Once per rest, a lethal hit leaves you at 1 heart instead." },

        new SkillDef { Id = "kindling", Name = "Kindling", Branch = SkillBranch.Ember, Cost = 40,
                       Description = "Hold 2 more embers." },
        new SkillDef { Id = "ember_mend", Name = "Ember Mend", Branch = SkillBranch.Ember, Cost = 60, Requires = "kindling",
                       Description = "Press Q (or D-pad up) to spend 3 embers and heal 1 heart." },
        new SkillDef { Id = "warm_heart", Name = "Warm Heart", Branch = SkillBranch.Ember, Cost = 100, Requires = "ember_mend",
                       Description = "Ember Mend costs only 2 embers." },

        new SkillDef { Id = "blaze", Name = "Blaze", Branch = SkillBranch.Fire, Cost = 60, RequiresAbility = Ability.Fireball,
                       Description = "Fireballs deal +1 damage." },
        new SkillDef { Id = "flame_burst", Name = "Flame Burst", Branch = SkillBranch.Fire, Cost = 100, Requires = "blaze",
                       Description = "Fireballs explode, hitting everything nearby." },
        new SkillDef { Id = "updraft", Name = "Updraft", Branch = SkillBranch.Fire, Cost = 80, RequiresAbility = Ability.EmberWings,
                       Description = "The second jump also refreshes your air dash." },
    };

    public static SkillDef Find(string id) => Array.Find(All, s => s.Id == id);

    public static IEnumerable<SkillDef> InBranch(SkillBranch branch)
    {
        foreach (SkillDef s in All) if (s.Branch == branch) yield return s;
    }
}

public enum SkillStatus { Owned, Available, TooExpensive, NeedsSkill, NeedsAbility, Unknown }

public static class SkillTree
{
    public static SkillStatus StatusOf(SaveData data, string id)
    {
        SkillDef s = SkillCatalog.Find(id);
        if (s == null || data == null) return SkillStatus.Unknown;
        if (data.HasSkill(id)) return SkillStatus.Owned;
        if (s.RequiresAbility.HasValue && !data.HasAbility(s.RequiresAbility.Value)) return SkillStatus.NeedsAbility;
        if (!string.IsNullOrEmpty(s.Requires) && !data.HasSkill(s.Requires)) return SkillStatus.NeedsSkill;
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
        };
    }

    // Damage after Thick Cloak.
    public int ReduceDamage(int amount) => ThickCloak && amount >= 2 ? amount - 1 : amount;
}
