using UnityEngine;

// Phase 9: the gate between the mortal realm and the dragon realm (layout '='). Its light ripples;
// the first time Mira walks up to it, the finale plays (Finale).
public class RealmGate : MonoBehaviour
{
    [SerializeField] private Sprite[] _frames;
    [SerializeField] private float _fps = 6f;

    private SpriteRenderer _renderer;

    public void Configure(Sprite[] frames) => _frames = frames;

    private void Awake() => _renderer = GetComponent<SpriteRenderer>();

    private void Update()
    {
        if (_renderer == null || _frames == null || _frames.Length == 0) return;
        _renderer.sprite = _frames[(int)(Time.time * _fps) % _frames.Length];
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || Finale.Running) return;
        if (Progress.HasFlag(WorldFlags.GameComplete))
        {
            Notice.Show("The gate is quiet now. Somewhere beyond it, a small dragon is asleep and safe.", NoticeStyle.Story, 4f);
            return;
        }
        Finale.Begin(this);
    }
}
