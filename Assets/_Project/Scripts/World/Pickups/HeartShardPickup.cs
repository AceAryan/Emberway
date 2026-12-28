using UnityEngine;

// A heart shard hidden in a room (Phase 6). Touch it to collect; four shards = one more heart.
// Collected shards are remembered in the save ("shard:<room>/<id>") and never come back.
[RequireComponent(typeof(SpriteRenderer))]
public class HeartShardPickup : MonoBehaviour
{
    [SerializeField] private string _id = "";
    [SerializeField] private float _radius = 0.6f;

    private SpriteRenderer _sr;
    private Sprite[] _frames;
    private Transform _player;
    private float _t;

    public void Configure(string id) => _id = id;
    private string SaveId => SaveData.ShardPrefix + _id;

    private void Start()
    {
        if (Progress.IsCollected(SaveId))
        {
            Destroy(gameObject);
            return;
        }
        _sr = GetComponent<SpriteRenderer>();
        ProgressionArt art = ProgressionArt.Instance;
        _frames = art != null ? art.Shard : null;
        var p = GameObject.FindGameObjectWithTag("Player");
        _player = p != null ? p.transform : null;
        var light = gameObject.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
        light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
        light.color = new Color(1f, 0.45f, 0.4f);
        light.intensity = 0.8f;
        light.pointLightOuterRadius = 1.8f;
    }

    private void Update()
    {
        _t += Time.deltaTime;
        if (_frames != null && _frames.Length > 0) _sr.sprite = _frames[SpriteAnimationClock.FrameIndex(_t, 5f, _frames.Length, true)];
        if (_player == null || Vector2.Distance(_player.position, transform.position) > _radius) return;

        Progress.Collect(SaveId, saveNow: true);
        int shards = Progress.Data.HeartShards;
        int part = shards % PlayerStats.ShardsPerHeart;
        Notice.Show(part == 0 ? "The shards join into a new heart!" : $"Heart shard {part}/{PlayerStats.ShardsPerHeart}",
                    part == 0 ? NoticeStyle.Story : NoticeStyle.Tutorial, 3f);
        Sfx.UI(part == 0 ? "ability_get" : "shard_pickup");
        CombatFx fx = CombatFx.Instance;
        CombatFx.Play(fx != null ? fx.Sparkle : null, transform.position);
        Destroy(gameObject);
    }
}
