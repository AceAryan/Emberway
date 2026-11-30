using NUnit.Framework;
using UnityEngine;

// EditMode tests: run instantly without entering Play Mode.
// Note: Awake() does NOT run for components added in Edit Mode, so we call ResetHealth() ourselves.
public class HealthComponentTests
{
    private GameObject _go;
    private HealthComponent _health;

    [SetUp]
    public void SetUp()
    {
        _go = new GameObject("TestEntity");
        _health = _go.AddComponent<HealthComponent>();
        _health.ResetHealth(); // default max health = 3
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_go);
    }

    [Test]
    public void StartsAtMaxHealth()
    {
        Assert.AreEqual(_health.MaxHealth, _health.CurrentHealth);
        Assert.IsFalse(_health.IsDead);
    }

    [Test]
    public void TakeDamage_ReducesHealth()
    {
        _health.TakeDamage(1);
        Assert.AreEqual(_health.MaxHealth - 1, _health.CurrentHealth);
    }

    [Test]
    public void TakeDamage_ClampsAtZero()
    {
        _health.TakeDamage(999);
        Assert.AreEqual(0, _health.CurrentHealth);
        Assert.IsTrue(_health.IsDead);
    }

    [Test]
    public void TakeDamage_NegativeAmount_IsIgnored()
    {
        _health.TakeDamage(-5);
        Assert.AreEqual(_health.MaxHealth, _health.CurrentHealth);
    }

    [Test]
    public void Died_FiresExactlyOnce()
    {
        int diedCount = 0;
        _health.Died += () => diedCount++;

        _health.TakeDamage(_health.MaxHealth); // lethal
        _health.TakeDamage(1);                 // already dead, must not fire again

        Assert.AreEqual(1, diedCount);
    }

    [Test]
    public void Died_DoesNotFire_OnNonLethalDamage()
    {
        bool died = false;
        _health.Died += () => died = true;

        _health.TakeDamage(_health.MaxHealth - 1);

        Assert.IsFalse(died);
    }

    [Test]
    public void TakeDamage_ReturnsWhetherApplied()
    {
        Assert.IsTrue(_health.TakeDamage(1));
        Assert.IsFalse(_health.TakeDamage(0));
        _health.TakeDamage(999);
        Assert.IsFalse(_health.TakeDamage(1), "dead targets take no damage");
    }

    [Test]
    public void HealthChanged_ReportsCurrentAndMax()
    {
        int lastCurrent = -1, lastMax = -1, calls = 0;
        _health.HealthChanged += (current, max) => { lastCurrent = current; lastMax = max; calls++; };

        _health.TakeDamage(1);
        Assert.AreEqual((_health.MaxHealth - 1, _health.MaxHealth), (lastCurrent, lastMax));

        _health.Heal(1);
        Assert.AreEqual(_health.MaxHealth, lastCurrent);

        _health.TakeDamage(0);    // ignored: no event
        Assert.AreEqual(2, calls);
    }

    [Test]
    public void ResetHealth_RaisesHealthChanged()
    {
        _health.TakeDamage(2);
        int lastCurrent = -1;
        _health.HealthChanged += (current, _) => lastCurrent = current;

        _health.ResetHealth();

        Assert.AreEqual(_health.MaxHealth, lastCurrent);
    }

    [Test]
    public void DamageInfo_DirectionTo_PointsAwayFromSource()
    {
        var hit = new DamageInfo(1, new Vector2(5f, 0f), 6f);
        Assert.AreEqual(1f, hit.DirectionTo(new Vector2(7f, 0f)));
        Assert.AreEqual(-1f, hit.DirectionTo(new Vector2(2f, 0f)));
    }

    [Test]
    public void Heal_ClampsAtMax()
    {
        _health.TakeDamage(1);
        _health.Heal(999);
        Assert.AreEqual(_health.MaxHealth, _health.CurrentHealth);
    }

    [Test]
    public void Heal_WhenDead_DoesNothing()
    {
        _health.TakeDamage(999);
        _health.Heal(1);
        Assert.AreEqual(0, _health.CurrentHealth);
    }
}
