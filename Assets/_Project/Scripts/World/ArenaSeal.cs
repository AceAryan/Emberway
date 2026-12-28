using UnityEngine;

// The wall of ember-thorns that closes a door during a boss fight (Phase 7).
// Grows out of the ground over the door's trigger strip, solid on the Ground layer; Open() withers it.
public class ArenaSeal : MonoBehaviour
{
    private SpriteRenderer[] _cells;
    private float _grow;
    private bool _opening;
    private float _frameTime;
    private int _frame;
    private Sprite[] _frames;
    private BoxCollider2D _wall;

    public static ArenaSeal Create(RoomDoor door)
    {
        Bounds b = door.GetComponent<BoxCollider2D>().bounds;
        var go = new GameObject("ArenaSeal");
        go.transform.position = new Vector3(b.center.x, b.center.y, 0f);
        go.layer = LayerMask.NameToLayer("Ground");
        var seal = go.AddComponent<ArenaSeal>();
        seal.Build(b);
        return seal;
    }

    private void Build(Bounds b)
    {
        _wall = gameObject.AddComponent<BoxCollider2D>();
        _wall.size = new Vector2(Mathf.Max(1f, b.size.x), Mathf.Max(1f, b.size.y));
        BossArt art = BossArt.Instance;
        _frames = art != null ? art.Seal : null;
        int w = Mathf.Max(1, Mathf.RoundToInt(_wall.size.x));
        int h = Mathf.Max(1, Mathf.RoundToInt(_wall.size.y));
        _cells = new SpriteRenderer[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var cell = new GameObject("Cell");
                cell.transform.SetParent(transform, false);
                cell.transform.localPosition = new Vector3(x - (w - 1) * 0.5f, y - (h - 1) * 0.5f, 0f);
                var sr = cell.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 9;
                sr.flipX = ((x + y) & 1) == 1;
                _cells[y * w + x] = sr;
            }
        transform.localScale = new Vector3(1f, 0.01f, 1f);
        Sfx.Play("seal", transform.position);
        CameraShake.Shake(0.3f, 0.12f);
        SetFrame(0);
    }

    public void Open()
    {
        _opening = true;
        if (_wall != null) _wall.enabled = false;
        Sfx.Play("burn", transform.position, 0.7f);
    }

    private void Update()
    {
        _grow = Mathf.MoveTowards(_grow, _opening ? 0f : 1f, Time.unscaledDeltaTime * (_opening ? 1.5f : 4f));
        transform.localScale = new Vector3(1f, Mathf.Max(0.01f, _grow), 1f);
        if (_opening && _grow <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        _frameTime += Time.deltaTime;
        if (_frameTime >= 0.12f)
        {
            _frameTime = 0f;
            SetFrame(_frame + 1);
        }
    }

    private void SetFrame(int frame)
    {
        if (_frames == null || _frames.Length == 0) return;
        _frame = frame % _frames.Length;
        for (int i = 0; i < _cells.Length; i++)
            _cells[i].sprite = _frames[(_frame + i) % _frames.Length];
    }
}
