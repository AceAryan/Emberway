using System;

// A state: one behaviour mode (patrol, chase, attack...). Plain C#, no MonoBehaviour.
public interface IState
{
    void Enter();
    void Tick(float deltaTime);        // decisions, every frame (Update)
    void FixedTick(float deltaTime);   // movement, every physics step (FixedUpdate)
    void Exit();
}

// Convenience base: a state that knows its owner (the enemy / companion it controls).
// Nested inside the owner's class, it can even use the owner's private members.
public abstract class State<TOwner> : IState
{
    protected readonly TOwner Owner;
    protected State(TOwner owner) { Owner = owner; }

    public virtual void Enter() { }
    public virtual void Tick(float deltaTime) { }
    public virtual void FixedTick(float deltaTime) { }
    public virtual void Exit() { }
    public override string ToString() => GetType().Name;
}

// Finite state machine: exactly one current state. Changing state runs Exit on the old one and
// Enter on the new one, so setup/cleanup (telegraph on/off, animation) lives in ONE place.
// Pure C# (testable): time is passed in.
public class StateMachine
{
    public IState Current { get; private set; }
    public IState Previous { get; private set; }

    // Seconds spent in the current state (reset on every change).
    public float TimeInState { get; private set; }

    public event Action<IState, IState> Changed;   // (from, to)

    public void ChangeState(IState next)
    {
        if (next == null || next == Current) return;
        IState from = Current;
        from?.Exit();
        Previous = from;
        Current = next;
        TimeInState = 0f;
        next.Enter();                 // may itself call ChangeState (that's fine: last one wins)
        Changed?.Invoke(from, next);
    }

    public void Tick(float deltaTime)
    {
        TimeInState += deltaTime;
        Current?.Tick(deltaTime);
    }

    public void FixedTick(float deltaTime) => Current?.FixedTick(deltaTime);

    public bool IsIn(IState state) => Current == state;
}
