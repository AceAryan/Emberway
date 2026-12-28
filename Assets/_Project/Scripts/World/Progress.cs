using UnityEngine;

// The running game's progression (Phase 6): the one place that changes sparks, abilities, skills,
// pickups and the dragon's stage, and tells everyone (EventBus). Rules live in Systems/Progression.cs;
// this just applies them to the current save. Works without a GameSession too (test scenes): then the
// progress lives in memory only.
public static class Progress
{
    private static SaveData _fallback = new SaveData();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _fallback = new SaveData();

    public static SaveData Data => GameSession.Instance != null ? GameSession.Instance.Data : _fallback;
    public static PlayerStats Stats => PlayerStats.From(Data);

    private static void Save()
    {
        if (GameSession.Instance != null) GameSession.Instance.Save();
    }

    public static void Changed() => EventBus<ProgressionChangedEvent>.Publish(new ProgressionChangedEvent());

    // Sparks are saved with the next save (resting, story moments), like Hollow Knight's geo.
    public static void AddSparks(int amount)
    {
        if (amount <= 0) return;
        Data.AddSparks(amount);
        EventBus<SparksChangedEvent>.Publish(new SparksChangedEvent { Total = Data.Sparks, Delta = amount });
    }

    public static SkillStatus BuySkill(string id)
    {
        int before = Data.Sparks;
        bool had = Data.HasSkill(id);
        SkillStatus result = SkillTree.TryBuy(Data, id);
        if (result == SkillStatus.Owned && !had)
        {
            EventBus<SparksChangedEvent>.Publish(new SparksChangedEvent { Total = Data.Sparks, Delta = Data.Sparks - before });
            Changed();
            Save();
        }
        return result;
    }

    // 5.6 respec (free, at a hearth): one tree or all of them back into sparks.
    public static int RefundSkills(SkillBranch? branch = null)
    {
        int refunded = SkillTree.Refund(Data, branch);
        if (refunded <= 0) return 0;
        EventBus<SparksChangedEvent>.Publish(new SparksChangedEvent { Total = Data.Sparks, Delta = refunded });
        Changed();
        Save();
        return refunded;
    }

    // A new ability: saved at once (it's a story moment) and announced.
    public static bool Grant(Ability ability, bool announce = true)
    {
        if (!Data.GrantAbility(ability)) return false;
        Save();
        EventBus<AbilityGrantedEvent>.Publish(new AbilityGrantedEvent { Ability = ability });
        Changed();
        if (announce)
        {
            Notice.Show("New ability: " + AbilityIds.DisplayName(ability), NoticeStyle.Story, 3.5f);
            Notice.Show(AbilityIds.HowTo(ability), NoticeStyle.Tutorial, 6f);
            Sfx.UI("ability_get");
        }
        return true;
    }

    // Story / world flags (boss defeated...). Saved at once; gates re-check on ProgressionChangedEvent.
    public static bool SetFlag(string flag)
    {
        if (!Data.SetFlag(flag)) return false;
        Save();
        Changed();
        return true;
    }

    public static bool HasFlag(string flag) => Data.HasFlag(flag);

    // Phase 10: 0 on the first journey, 1+ in New Game+ (NewGamePlusRules scales enemies by it).
    public static int NewGamePlus => Data.NewGamePlus;

    public static bool Evolve(int stage)
    {
        stage = Mathf.Clamp(stage, 1, 3);
        if (Data.DragonStage >= stage) return false;
        Data.DragonStage = stage;
        Save();
        EventBus<DragonEvolvedEvent>.Publish(new DragonEvolvedEvent { Stage = stage });
        Changed();
        return true;
    }

    // One-time pickups and world changes ("shard:Forest_02/12_5", "bramble:Hollow/30_4"...).
    public static bool IsCollected(string id) => Data.IsCollected(id);

    public static bool Collect(string id, bool saveNow = false)
    {
        if (!Data.Collect(id)) return false;
        if (id.StartsWith(SaveData.ShardPrefix)) Changed();
        if (saveNow) Save();
        return true;
    }
}
