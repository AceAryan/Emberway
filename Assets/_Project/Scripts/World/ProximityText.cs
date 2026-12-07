using UnityEngine;

// Fades a world-space TextMesh in when Mira is near (tutorial signs), so text doesn't clutter the room.
[RequireComponent(typeof(TextMesh))]
public class ProximityText : MonoBehaviour
{
    [SerializeField] private float _showDistance = 4f;
    [SerializeField] private float _fadeSpeed = 4f;

    private TextMesh _text;
    private Transform _player;
    private Color _baseColor;
    private float _alpha;

    private void Awake()
    {
        _text = GetComponent<TextMesh>();
        _baseColor = _text.color;
        SetAlpha(0f);
    }

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) _player = p.transform;
    }

    private void Update()
    {
        bool near = _player != null && Vector2.Distance(_player.position, transform.position) <= _showDistance;
        SetAlpha(Mathf.MoveTowards(_alpha, near ? 1f : 0f, _fadeSpeed * Time.deltaTime));
    }

    private void SetAlpha(float a)
    {
        _alpha = a;
        Color c = _baseColor;
        c.a = _baseColor.a * a;
        _text.color = c;
    }
}
