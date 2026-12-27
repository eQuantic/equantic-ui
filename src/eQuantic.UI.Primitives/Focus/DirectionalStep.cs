namespace eQuantic.UI.Primitives;

/// <summary>A stop a move by direction left, and the way it went (#1898): one entry of the <see cref="FocusManager"/>'s
/// history, which a move the other way on the same axis retraces. Flutter's <c>_DirectionalPolicyDataEntry</c>.</summary>
[TwinIsTranspiled]
internal sealed class DirectionalStep
{
    public DirectionalStep(object position, TraversalDirection direction)
    {
        Position = position;
        Direction = direction;
    }

    /// <summary>The position of the stop the move left.</summary>
    public object Position { get; }

    /// <summary>The way the move went.</summary>
    public TraversalDirection Direction { get; }
}
