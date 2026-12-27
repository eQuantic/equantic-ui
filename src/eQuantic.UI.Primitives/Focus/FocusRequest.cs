namespace eQuantic.UI.Primitives;

/// <summary>A node's ask of the <see cref="FocusManager"/> (#1897), kept until the write that follows it, with the
/// order it was made in so that of two asks the later wins, even when one was made before its node was shown.</summary>
[TwinIsTranspiled]
internal sealed class FocusRequest
{
    /// <param name="kind">What the node asks for.</param>
    /// <param name="node">The node that asks.</param>
    /// <param name="ticket">The order of the ask among every ask.</param>
    /// <param name="chained">Whether a walk was asked while an earlier ask had not landed yet, and so goes on from
    /// <paramref name="from"/>, where that one lands, instead of from the focus as the write finds it.</param>
    /// <param name="from">The position a chained walk goes on from, or null for none.</param>
    /// <param name="direction">The way a move by direction goes (#1898); read only for
    /// <see cref="FocusRequestKind.Direction"/>.</param>
    /// <param name="steps">The history a chained move by direction goes on with, the one the earlier ask leaves;
    /// null for every other ask.</param>
    public FocusRequest(FocusRequestKind kind, FocusNode node, int ticket, bool chained = false, object? from = null,
        TraversalDirection direction = TraversalDirection.Up, IReadOnlyList<DirectionalStep>? steps = null)
    {
        Kind = kind;
        Node = node;
        Ticket = ticket;
        Chained = chained;
        From = from;
        Direction = direction;
        Steps = steps;
    }

    public FocusRequestKind Kind { get; }

    public FocusNode Node { get; }

    /// <summary>The order of the ask among every ask of every node: a bigger one is later. Zero is no node's: it is the
    /// ask of an <c>autofocus</c>, which <see cref="FocusManager.Attach"/> makes.</summary>
    public int Ticket { get; }

    /// <summary>Whether this walk goes on from <see cref="From"/>, where the ask before it lands.</summary>
    public bool Chained { get; }

    /// <summary>Where a chained walk goes on from: the position the ask before it lands on, or null for none.</summary>
    public object? From { get; }

    /// <summary>The way a move by direction goes.</summary>
    public TraversalDirection Direction { get; }

    /// <summary>The history a chained move by direction goes on with, or null.</summary>
    public IReadOnlyList<DirectionalStep>? Steps { get; }
}
