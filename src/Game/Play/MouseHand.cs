using Godot;
using Terra.Game.Shell;

namespace Terra.Game.Play;

/// <summary>
/// Holds the mouse in the window while the player looks around with it. The system moves the pointer to the middle at the
/// start, and that move is not a move of the hand, so the first moment does not count.
/// </summary>
internal sealed class MouseHand
{
    private const ulong Settle = 120;

    // Longer in one event is a jump of the pointer: no hand is so fast.
    private const float Farthest = 600;

    // A robot or a measure must not hold the mouse of a real person.
    private readonly bool _isTest = Arguments.Value("robot") is not null || Arguments.Value("lead") is not null;
    private ulong _from;
    private bool _has;

    public void Take()
    {
        _has = true;
        if (!_isTest)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
            _from = Time.GetTicksMsec() + Settle;
        }
    }

    public void Release()
    {
        if (_has && !_isTest)
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        _has = _isTest && _has;
    }

    /// <summary>The way of the hand, in pixels, or zero.</summary>
    public Vector2 Read(InputEventMouseMotion motion) =>
        _has && Time.GetTicksMsec() >= _from && motion.ScreenRelative.Length() < Farthest ? motion.ScreenRelative : Vector2.Zero;
}
