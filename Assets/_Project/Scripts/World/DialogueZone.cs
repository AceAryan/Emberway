using UnityEngine;

// Phase 9: invisible trigger placed by a layout's "talk N: <dialogue id>" line. The first time Mira walks in (per save)
// the conversation plays (flag "talk_<id>").
[RequireComponent(typeof(BoxCollider2D))]
public class DialogueZone : MonoBehaviour
{
    [SerializeField] private string _dialogue;

    public void Configure(string dialogue) => _dialogue = dialogue;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || DialogueBox.IsPlaying || CutscenePlayer.IsPlaying) return;
        string flag = "talk_" + _dialogue;
        if (Progress.HasFlag(flag)) return;
        if (DialogueBox.Play(_dialogue)) Progress.SetFlag(flag);
    }
}
