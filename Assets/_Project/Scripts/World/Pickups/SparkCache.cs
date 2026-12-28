using UnityEngine;

// A clay jar full of sparks (Phase 6). Hit it with the sword (or a fireball) to break it open; once only.
[RequireComponent(typeof(SpriteRenderer))]
public class SparkCache : MonoBehaviour, IStrikeable, IBurnable
{
    [SerializeField] private string _id = "";
    [SerializeField] private int _sparks = 25;

    public void Configure(string id, int sparks)
    {
        _id = id;
        _sparks = sparks;
    }

    private string SaveId => "cache:" + _id;

    private void Start()
    {
        ProgressionArt art = ProgressionArt.Instance;
        bool broken = Progress.IsCollected(SaveId);
        if (art != null && art.Cache != null && art.Cache.Length >= 2) GetComponent<SpriteRenderer>().sprite = art.Cache[broken ? 1 : 0];
        if (broken) DisableHits();
    }

    public void Strike(Entity attacker) => Break();
    public void Burn(Vector2 from) => Break();

    private void Break()
    {
        if (!Progress.Collect(SaveId)) return;
        ProgressionArt art = ProgressionArt.Instance;
        if (art != null && art.Cache != null && art.Cache.Length >= 2) GetComponent<SpriteRenderer>().sprite = art.Cache[1];
        Sfx.Play("jar_break", transform.position);
        SparkPickup.Burst(transform.position, _sparks);
        DisableHits();
    }

    private void DisableHits()
    {
        foreach (Collider2D c in GetComponents<Collider2D>()) c.enabled = false;
    }
}
