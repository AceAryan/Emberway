using System.Collections;
using UnityEngine;

// When the story cutscenes play (Core scene; WorldManager adds it). Each plays ONCE per save
// (flag "cutscene_<id>", saved immediately):
//   prologue  first time in the Hut
//   hunters   first time in the Clearing, while the dragon is still caught
//   freed     right after Mira cuts the net (after a moment, so the dragon's cheer is seen)
//   evolve2   Phase 9: the dragon grows (after the hunters), once the victory notices have been read
//   evolve3   Phase 9: its wings open (after Gloomwing)
//   peak      Phase 9: after the Ashen Warden, the gate seen from the top of the Heights
public class CutsceneDirector : MonoBehaviour
{
    [SerializeField] private float _freedDelay = 1.6f;
    [SerializeField] private float _evolveDelay = 5f;

    private void OnEnable()
    {
        EventBus<RoomEnteredEvent>.Subscribe(OnRoomEntered);
        EventBus<DragonCapturedEvent>.Subscribe(OnDragonCaptured);
        EventBus<DragonEvolvedEvent>.Subscribe(OnDragonEvolved);
        EventBus<BossDefeatedEvent>.Subscribe(OnBossDefeated);
    }

    private void OnDisable()
    {
        EventBus<RoomEnteredEvent>.Unsubscribe(OnRoomEntered);
        EventBus<DragonCapturedEvent>.Unsubscribe(OnDragonCaptured);
        EventBus<DragonEvolvedEvent>.Unsubscribe(OnDragonEvolved);
        EventBus<BossDefeatedEvent>.Unsubscribe(OnBossDefeated);
    }

    private void OnDragonEvolved(DragonEvolvedEvent e)
    {
        if (e.Stage >= 2) StartCoroutine(After(_evolveDelay, "evolve" + e.Stage));
    }

    private void OnBossDefeated(BossDefeatedEvent e)
    {
        if (e.BossId == BossCatalog.Cinder) StartCoroutine(After(_evolveDelay, "peak"));
    }

    private void OnRoomEntered(RoomEnteredEvent e)
    {
        GameSession session = GameSession.Instance;
        if (session == null) return;
        if (e.RoomId == "Hut") PlayOnce("prologue");
        else if (e.RoomId == "Clearing" && !session.HasFlag(WorldFlags.DragonRescued)) PlayOnce("hunters");
    }

    private void OnDragonCaptured(DragonCapturedEvent e)
    {
        if (!e.Captured) StartCoroutine(After(_freedDelay, "freed"));
    }

    private IEnumerator After(float seconds, string id)
    {
        yield return new WaitForSecondsRealtime(seconds);
        while (DialogueBox.IsPlaying || CutscenePlayer.IsPlaying || HearthMenu.IsOpen) yield return null;
        PlayOnce(id);
    }

    private static void PlayOnce(string id)
    {
        if (ShowcaseDirector.Active) return;
        GameSession session = GameSession.Instance;
        string flag = "cutscene_" + id;
        if (session == null || session.HasFlag(flag)) return;
        if (CutscenePlayer.Play(id)) session.SetFlag(flag);
    }
}
