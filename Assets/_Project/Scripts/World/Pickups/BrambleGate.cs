using System.Collections;
using UnityEngine;

// A wall of thorny bramble (Phase 6 ability gate). Solid (Ground layer) until a fireball burns it away;
// then it stays gone (save id "bramble:<room>/<id>"). Hitting it with the sword gives a hint instead.
public class BrambleGate : MonoBehaviour, IBurnable, IStrikeable
{
    [SerializeField] private string _id = "";
    [SerializeField] private SpriteRenderer[] _cells;

    private bool _burning;
    private float _nextHint;

    public void Configure(string id, SpriteRenderer[] cells)
    {
        _id = id;
        _cells = cells;
    }

    private string SaveId => "bramble:" + _id;

    private void Start()
    {
        if (Progress.IsCollected(SaveId)) Destroy(gameObject);
    }

    public void Strike(Entity attacker)
    {
        Sfx.Play("thorns", transform.position, 0.6f);
        if (Time.time < _nextHint) return;
        _nextHint = Time.time + 5f;
        Notice.Show(Progress.Data.HasAbility(Ability.Fireball)
            ? "Thick bramble. A fireball (F) would burn it away."
            : "Thick, thorny bramble. A blade won't get through. Maybe fire would...", NoticeStyle.Hint, 3f);
    }

    public void Burn(Vector2 from)
    {
        if (_burning) return;
        _burning = true;
        Progress.Collect(SaveId, saveNow: true);
        StartCoroutine(BurnAway());
    }

    private IEnumerator BurnAway()
    {
        Sfx.Play("burn", transform.position);
        ProgressionArt art = ProgressionArt.Instance;
        Sprite[] frames = art != null ? art.BrambleBurn : null;
        var light = gameObject.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
        light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
        light.color = new Color(1f, 0.55f, 0.25f);
        light.intensity = 1.5f;
        light.pointLightOuterRadius = 5f;
        int n = frames != null ? frames.Length : 0;
        for (int i = 0; i < Mathf.Max(n, 4); i++)
        {
            if (n > 0)
                foreach (SpriteRenderer sr in _cells) if (sr != null) sr.sprite = frames[i];
            if (i == 2)   // passable once it's mostly burnt
                foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            yield return new WaitForSeconds(0.12f);
        }
        CombatFx fx = CombatFx.Instance;
        foreach (SpriteRenderer sr in _cells)
            if (sr != null) CombatFx.Play(fx != null ? fx.Poof : null, sr.transform.position);
        Destroy(gameObject);
    }
}
