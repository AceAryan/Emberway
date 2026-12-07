using UnityEngine;
using UnityEngine.Rendering;

// A backdrop layer that scrolls slower than the world (depth). The sprite must tile seamlessly left-right
// (Tools/ArtGen/backdrop.py); two extra copies are created at runtime so the camera never sees an edge.
//
//   factor 0 = moves with the world (no depth), 1 = glued to the camera (infinitely far, e.g. the sky).
//   followY: how much it follows the camera vertically (backdrops are only a bit taller than the view).
//
// Positioned just before each camera renders (after Cinemachine has moved it) so there's no jitter.
[RequireComponent(typeof(SpriteRenderer))]
public class ParallaxLayer : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float _factor = 0.5f;
    [SerializeField, Range(0f, 1f)] private float _followY = 0.9f;
    [SerializeField] private float _offsetY;

    private Vector2 _origin;
    private float _width;

    public void Configure(float factor, float followY, float offsetY)
    {
        _factor = factor;
        _followY = followY;
        _offsetY = offsetY;
    }

    private void Awake()
    {
        _origin = transform.position;
        var sr = GetComponent<SpriteRenderer>();
        if (sr.sprite == null) return;
        float localWidth = sr.sprite.bounds.size.x;
        _width = localWidth * Mathf.Abs(transform.lossyScale.x);
        for (int side = -1; side <= 1; side += 2)   // left and right copies
        {
            var copy = new GameObject(side < 0 ? "Copy L" : "Copy R");
            copy.transform.SetParent(transform, false);
            copy.transform.localPosition = new Vector3(side * localWidth, 0f, 0f);
            var csr = copy.AddComponent<SpriteRenderer>();
            csr.sprite = sr.sprite;
            csr.sharedMaterial = sr.sharedMaterial;
            csr.sortingLayerID = sr.sortingLayerID;
            csr.sortingOrder = sr.sortingOrder;
            csr.color = sr.color;
        }
    }

    private void OnEnable() => RenderPipelineManager.beginCameraRendering += OnBeginCamera;
    private void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCamera;

    private void OnBeginCamera(ScriptableRenderContext context, Camera cam)
    {
        if (cam.cameraType != CameraType.Game || _width <= 0f) return;
        Vector2 c = cam.transform.position;
        float x = _origin.x + (c.x - _origin.x) * _factor;
        x += Mathf.Round((c.x - x) / _width) * _width;          // wrap: keep a copy centred on the camera
        float y = Mathf.Lerp(_origin.y, c.y, _followY) + _offsetY;
        transform.position = new Vector3(x, y, transform.position.z);
    }
}
