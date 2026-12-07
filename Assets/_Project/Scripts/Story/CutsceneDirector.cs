using System.Collections;
using UnityEngine;

// When the story cutscenes play (Core scene; WorldManager adds it). Each plays ONCE per save
// (flag "cutscene_<id>", saved immediately):
//   prologue  first time in the Hut
//   hunters   first time in the Clearing, while the dragon is still caught
//   freed     right after Mira cuts the net (after a moment, so the dragon's cheer is seen)
public class CutsceneDirector : MonoBehaviour
{
    [SerializeField] private float _freedDelay = 1.6f;

    private void OnEnable()
    {
        EventBus<RoomEnteredEvent>.Subscribe(OnRoomEntered);
        EventBus<DragonCapturedEvent>.Subscribe(OnDragonCaptured);
    }

    private void OnDisable()
    {
        EventBus<RoomEnteredEvent>.Unsubscribe(OnRoomEntered);
        EventBus<DragonCapturedEvent>.Unsubscribe(OnDragonCaptured);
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
        PlayOnce(id);
    }

    private static void PlayOnce(string id)
    {
        GameSession session = GameSession.Instance;
        string flag = "cutscene_" + id;
        if (session == null || session.HasFlag(flag)) return;
        if (CutscenePlayer.Play(id)) session.SetFlag(flag);
    }
}
