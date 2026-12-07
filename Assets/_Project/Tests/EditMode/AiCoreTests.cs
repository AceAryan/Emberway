using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Phase 4: the pure (non-MonoBehaviour) pieces of the AI framework.
public class AiCoreTests
{
    // ---------------- StateMachine ----------------

    private class LogState : IState
    {
        private readonly string _name;
        private readonly List<string> _log;
        public float Ticked;
        public LogState(string name, List<string> log) { _name = name; _log = log; }
        public void Enter() => _log.Add("enter " + _name);
        public void Exit() => _log.Add("exit " + _name);
        public void Tick(float dt) => Ticked += dt;
        public void FixedTick(float dt) { }
    }

    [Test]
    public void StateMachine_ChangeState_ExitsOldThenEntersNew()
    {
        var log = new List<string>();
        var sm = new StateMachine();
        var a = new LogState("a", log);
        var b = new LogState("b", log);

        sm.ChangeState(a);
        sm.ChangeState(b);

        CollectionAssert.AreEqual(new[] { "enter a", "exit a", "enter b" }, log);
        Assert.AreSame(b, sm.Current);
        Assert.AreSame(a, sm.Previous);
    }

    [Test]
    public void StateMachine_ChangeToSameState_DoesNothing()
    {
        var log = new List<string>();
        var sm = new StateMachine();
        var a = new LogState("a", log);
        sm.ChangeState(a);
        sm.ChangeState(a);
        Assert.AreEqual(1, log.Count);
    }

    [Test]
    public void StateMachine_TimeInState_ResetsOnChange()
    {
        var log = new List<string>();
        var sm = new StateMachine();
        var a = new LogState("a", log);
        sm.ChangeState(a);
        sm.Tick(0.5f);
        sm.Tick(0.25f);
        Assert.AreEqual(0.75f, sm.TimeInState, 1e-5f);
        Assert.AreEqual(0.75f, a.Ticked, 1e-5f);

        sm.ChangeState(new LogState("b", log));
        Assert.AreEqual(0f, sm.TimeInState);
    }

    // ---------------- AttackSequence ----------------

    [Test]
    public void AttackSequence_GoesThroughEveryPhaseInOrder()
    {
        var seq = new AttackSequence();
        var phases = new List<AttackPhase>();
        seq.PhaseChanged += phases.Add;

        seq.Start(0.5f, 0.2f, 0.3f);
        Assert.AreEqual(AttackPhase.Windup, seq.Phase);
        seq.Tick(0.49f);
        Assert.AreEqual(AttackPhase.Windup, seq.Phase);
        seq.Tick(0.02f);
        Assert.AreEqual(AttackPhase.Active, seq.Phase);
        seq.Tick(0.2f);
        Assert.AreEqual(AttackPhase.Recovery, seq.Phase);
        seq.Tick(0.3f);
        Assert.AreEqual(AttackPhase.None, seq.Phase);

        CollectionAssert.AreEqual(new[] { AttackPhase.Windup, AttackPhase.Active, AttackPhase.Recovery, AttackPhase.None }, phases);
    }

    [Test]
    public void AttackSequence_BigTick_StillRaisesEveryPhase()
    {
        var seq = new AttackSequence();
        var phases = new List<AttackPhase>();
        seq.PhaseChanged += phases.Add;
        seq.Start(0.1f, 0.1f, 0.1f);
        seq.Tick(5f);   // e.g. a lag spike
        CollectionAssert.AreEqual(new[] { AttackPhase.Windup, AttackPhase.Active, AttackPhase.Recovery, AttackPhase.None }, phases);
    }

    [Test]
    public void AttackSequence_CarriesLeftoverTimeIntoNextPhase()
    {
        var seq = new AttackSequence();
        seq.Start(0.5f, 0.5f, 0.5f);
        seq.Tick(0.7f);                       // 0.2 s into Active
        Assert.AreEqual(AttackPhase.Active, seq.Phase);
        Assert.AreEqual(0.3f, seq.PhaseTimeLeft, 1e-5f);
    }

    [Test]
    public void AttackSequence_Cancel_EndsWithNone()
    {
        var seq = new AttackSequence();
        AttackPhase last = AttackPhase.Windup;
        seq.PhaseChanged += p => last = p;
        seq.Start(1f, 1f, 1f);
        seq.Cancel();
        Assert.IsFalse(seq.IsRunning);
        Assert.AreEqual(AttackPhase.None, last);
    }

    // ---------------- Ballistics ----------------

    [Test]
    public void Ballistics_LaunchVelocity_LandsOnTarget()
    {
        Vector2 from = new Vector2(1f, 2f), to = new Vector2(6f, 0.5f), g = new Vector2(0f, -20f);
        const float t = 0.7f;
        Vector2 v = Ballistics.LaunchVelocity(from, to, g, t);
        Vector2 landed = Ballistics.PositionAt(from, v, g, t);
        Assert.AreEqual(to.x, landed.x, 1e-4f);
        Assert.AreEqual(to.y, landed.y, 1e-4f);
        Assert.Greater(v.y, 0f, "a lob to a lower target still goes UP first at this flight time");
    }

    [Test]
    public void Ballistics_FlightTime_IsClamped()
    {
        Assert.AreEqual(0.4f, Ballistics.FlightTimeFor(0.1f, 8f, 0.4f, 0.9f), 1e-5f);
        Assert.AreEqual(0.9f, Ballistics.FlightTimeFor(100f, 8f, 0.4f, 0.9f), 1e-5f);
        Assert.AreEqual(0.5f, Ballistics.FlightTimeFor(4f, 8f, 0.4f, 0.9f), 1e-5f);
    }

    // ---------------- RootStatus ----------------

    [Test]
    public void Root_ExpiresWithTime_AndRaisesReleasedOnce()
    {
        var root = new RootStatus(0.2f);
        int released = 0;
        root.Released += () => released++;
        root.Apply(1f);
        root.Tick(0.6f);
        Assert.IsTrue(root.IsActive);
        root.Tick(0.6f);
        Assert.IsFalse(root.IsActive);
        root.Tick(1f);
        Assert.AreEqual(1, released);
    }

    [Test]
    public void Root_StrugglingEscapesFaster()
    {
        var root = new RootStatus(0.25f);
        root.Apply(1f);
        root.Struggle();
        root.Struggle();
        Assert.AreEqual(0.5f, root.Remaining, 1e-5f);
        root.Struggle();
        root.Struggle();
        Assert.IsFalse(root.IsActive);
    }

    [Test]
    public void Root_SecondApply_NeverShortens()
    {
        var root = new RootStatus(0.2f);
        root.Apply(1.5f);
        root.Apply(0.5f);
        Assert.AreEqual(1.5f, root.Remaining, 1e-5f);
    }

    // ---------------- Awareness ----------------

    [Test]
    public void Awareness_UnseenPlayer_IsNotAware()
    {
        var a = new Awareness(1.5f);
        a.Update(0f, false);
        Assert.IsFalse(a.IsAware(0f, true));
    }

    [Test]
    public void Awareness_RemembersForMemoryTime_ThenForgets()
    {
        var a = new Awareness(1.5f);
        a.Update(0f, true);
        a.Update(1.4f, false);
        Assert.IsTrue(a.IsAware(1.4f, true));
        a.Update(1.6f, false);
        Assert.IsFalse(a.IsAware(1.6f, true));
        Assert.IsTrue(a.IsAggro, "still aggro until it walks home and calms down");
    }

    [Test]
    public void Awareness_PlayerOutsideTerritory_IsNotAware()
    {
        var a = new Awareness(1.5f);
        a.Update(0f, true);
        Assert.IsFalse(a.IsAware(0f, false));
    }

    [Test]
    public void Awareness_ProvokeWithoutSight_IsAware()
    {
        var a = new Awareness(1.5f);
        a.Provoke(2f);
        Assert.IsTrue(a.IsAware(2.5f, true));
    }

    [Test]
    public void Awareness_Calm_ClearsAggro()
    {
        var a = new Awareness(1.5f);
        a.Update(0f, true);
        a.Calm();
        Assert.IsFalse(a.IsAggro);
        Assert.IsFalse(a.IsAware(0f, true));
    }

    // ---------------- SpriteAnimationClock ----------------

    [Test]
    public void AnimationClock_LoopWrapsAround()
    {
        Assert.AreEqual(0, SpriteAnimationClock.FrameIndex(0f, 10f, 4, true));
        Assert.AreEqual(3, SpriteAnimationClock.FrameIndex(0.35f, 10f, 4, true));
        Assert.AreEqual(1, SpriteAnimationClock.FrameIndex(0.55f, 10f, 4, true));
    }

    [Test]
    public void AnimationClock_OneShotHoldsLastFrame()
    {
        Assert.AreEqual(3, SpriteAnimationClock.FrameIndex(2f, 10f, 4, false));
        Assert.IsFalse(SpriteAnimationClock.IsFinished(0.39f, 10f, 4, false));
        Assert.IsTrue(SpriteAnimationClock.IsFinished(0.4f, 10f, 4, false));
        Assert.IsFalse(SpriteAnimationClock.IsFinished(99f, 10f, 4, true), "loops never finish");
    }
}
