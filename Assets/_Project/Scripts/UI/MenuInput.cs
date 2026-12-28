using UnityEngine;
using UnityEngine.InputSystem;

// Menu navigation read straight from the devices (menus run while the player's input is locked and
// often with Time.timeScale = 0, so everything here uses unscaled time).
//   Move: arrows / WASD / left stick / d-pad (held = repeats)
//   Confirm: Enter, Space, E, left click, gamepad A      Back: Esc, Backspace, right click, gamepad B
public static class MenuInput
{
    private const float Deadzone = 0.5f, FirstRepeat = 0.38f, Repeat = 0.11f;
    private static Vector2Int _held;
    private static float _nextRepeat;
    private static int _frame = -1;
    private static Vector2Int _move;

    // One step per press (and repeats while held). Call once per frame per menu.
    public static Vector2Int Move()
    {
        if (_frame == Time.frameCount) return _move;
        _frame = Time.frameCount;
        Vector2 v = Vector2.zero;
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.upArrowKey.isPressed || k.wKey.isPressed) v.y += 1;
            if (k.downArrowKey.isPressed || k.sKey.isPressed) v.y -= 1;
            if (k.leftArrowKey.isPressed || k.aKey.isPressed) v.x -= 1;
            if (k.rightArrowKey.isPressed || k.dKey.isPressed) v.x += 1;
        }
        Gamepad g = Gamepad.current;
        if (g != null)
        {
            v += g.leftStick.ReadValue();
            v += g.dpad.ReadValue();
        }
        var dir = new Vector2Int(Mathf.Abs(v.x) > Deadzone ? (int)Mathf.Sign(v.x) : 0, Mathf.Abs(v.y) > Deadzone ? (int)Mathf.Sign(v.y) : 0);
        if (dir.x != 0 && dir.y != 0) dir.x = 0;   // one axis at a time

        _move = Vector2Int.zero;
        if (dir == Vector2Int.zero) _held = Vector2Int.zero;
        else if (dir != _held)
        {
            _held = dir;
            _move = dir;
            _nextRepeat = Time.unscaledTime + FirstRepeat;
        }
        else if (Time.unscaledTime >= _nextRepeat)
        {
            _move = dir;
            _nextRepeat = Time.unscaledTime + Repeat;
        }
        return _move;
    }

    public static bool Confirm()
    {
        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;
        Mouse m = Mouse.current;
        return (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
            || (g != null && g.buttonSouth.wasPressedThisFrame)
            || (m != null && m.leftButton.wasPressedThisFrame);
    }

    public static bool Back()
    {
        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;
        Mouse m = Mouse.current;
        return (k != null && (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame))
            || (g != null && (g.buttonEast.wasPressedThisFrame || g.startButton.wasPressedThisFrame))
            || (m != null && m.rightButton.wasPressedThisFrame);
    }
}
