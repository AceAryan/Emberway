using UnityEngine;

// Created on demand by HitStop. Restores Time.timeScale when the freeze ends, using REAL time
// (Update still runs while timeScale is 0; only deltaTime becomes 0).
public class HitStopRunner : MonoBehaviour
{
    private bool _active;
    private float _until;
    private float _freezeScale;
    private float _restoreScale = 1f;

    public void Freeze(float duration, float timeScale)
    {
        if (!_active)
        {
            _restoreScale = Time.timeScale;   // e.g. 1 while playing
            _active = true;
        }
        _freezeScale = timeScale;
        Time.timeScale = timeScale;
        _until = Mathf.Max(_until, Time.unscaledTime + duration);
    }

    private void Update()
    {
        if (!_active || Time.unscaledTime < _until) return;
        _active = false;
        // Only restore if nobody else (e.g. the pause menu) changed the time scale meanwhile.
        if (Mathf.Approximately(Time.timeScale, _freezeScale))
            Time.timeScale = _restoreScale;
    }
}
