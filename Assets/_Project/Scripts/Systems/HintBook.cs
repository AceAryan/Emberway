using System;
using System.Collections.Generic;

// "What should the player do next?" (pure C#, tested in HintTests). Objectives are checked in story order;
// the first one that isn't done yet gives the hint. Facts about the live room (is the captive dragon here,
// how many hunters still guard it) come in through HintContext.
public struct HintContext
{
    public string CurrentRoom;
    public bool DragonHere;   // the netted dragon is in this room
    public int Guards;        // hunters still alive around it
}

public static class HintBook
{
    private class Objective
    {
        public Func<SaveData, HintContext, bool> Done;
        public string Hint;
    }

    private static readonly List<Objective> Story = new List<Objective>
    {
        Visit("Forest_01", "Step outside: the door on the right side of the hut leads into the forest."),
        Visit("Forest_02", "Keep heading right through the forest. If a gap looks too wide, jump and then DASH (Shift) in mid-air."),
        Visit("Forest_03", "Keep going right, past the thorns. Jump over them - thorns hurt even while dashing."),
        Visit("Hollow", "The glade's path is blocked by rock. Look at the floor on the right: there is a drop down into the hollow."),
        Visit("Clearing", "In the hollow, head right along the bottom (watch the thorns) to the clearing."),
        new Objective
        {
            Done = (d, c) => d.HasFlag(WorldFlags.DragonRescued) || !c.DragonHere || c.Guards == 0,
            Hint = "The hunters won't let the dragon go. Defeat both of them: PARRY when their gold glint flashes to break their guard, and DASH through the gunner's red blast.",
        },
        new Objective
        {
            Done = (d, c) => d.HasFlag(WorldFlags.DragonRescued) || !c.DragonHere,
            Hint = "The hunters are gone. Walk up to the little dragon and ATTACK the net to cut it free.",
        },
        new Objective
        {
            Done = (d, c) => !d.HasFlag(WorldFlags.DragonRescued) || d.VisitedRooms.Contains("Forest_04"),
            Hint = "With the dragon at your side, leave the clearing to the right. Home is that way.",
        },
    };

    // The hint for the first unfinished objective, or null when the chapter is done.
    public static string Next(SaveData data, HintContext context)
    {
        if (data == null) return null;
        foreach (Objective o in Story)
            if (!o.Done(data, context)) return o.Hint;
        if (!data.HasFlag(WorldFlags.DragonRescued))
            return "Something small and red needs your help in the clearing, past the hollow.";
        return null;   // nothing left in this chapter
    }

    private static Objective Visit(string room, string hint) =>
        new Objective { Done = (d, c) => d.VisitedRooms.Contains(room), Hint = hint };
}

// Counts time without progress; says when a hint is due. Progress() resets it.
// First hint after `FirstDelay` seconds, then again every `RepeatDelay` while still stuck.
public class StuckTimer
{
    public float FirstDelay = 300f;
    public float RepeatDelay = 120f;

    private float _elapsed;
    private bool _hinted;

    public float Elapsed => _elapsed;

    public void Progress()
    {
        _elapsed = 0f;
        _hinted = false;
    }

    // Returns true once each time a hint is due.
    public bool Tick(float dt)
    {
        _elapsed += dt;
        float due = _hinted ? RepeatDelay : FirstDelay;
        if (_elapsed < due) return false;
        _elapsed = 0f;
        _hinted = true;
        return true;
    }
}
