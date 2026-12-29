namespace eQuantic.UI.Primitives;

/// <summary>
/// A part of a screen that is drawn again only when what it is drawn FROM is another value: a row of a long table, a
/// line of a file. The builder is asked once for a value, and its answer is kept while the value is equal to the one
/// before (<see cref="object.Equals(object?, object?)"/>: a record, a tuple and a number compare by what they say), so a
/// screen that builds again for one row builds, measures and draws that row alone.
/// <para>
/// What the builder reads and the value does not say is not seen to change: a row that shows whether it is selected names
/// that in its value, <c>Memo((row, selected), () => …)</c>. The theme, the density and the type scale are asked by the
/// memo itself, and a frame that builds everything again (another language, a hot reload) asks the builder again too. A
/// component inside keeps its own state, and builds for its own <c>SetState</c> as it does anywhere.
/// </para>
/// <para>
/// Flutter's way is a widget kept in a field, which its element hands back untouched. This keeps the node where it is
/// drawn, so the row that leaves the screen takes it along.
/// </para>
/// </summary>
[TwinIsTranspiled]
public sealed class Memo : StatefulComponent
{
    private Func<VisualNode> _builder;
    private VisualNode? _built;
    private object? _builtFrom;
    private IAppTheme? _theme;
    private Density _density;
    private TypeScale? _typeScale;

    /// <summary>What <paramref name="builder"/> answers, kept while <paramref name="value"/> stays the same.</summary>
    /// <param name="value">Everything the builder reads that can change: a record, a tuple, a number, a word.</param>
    /// <param name="builder">Draws the part.</param>
    public Memo(object? value, Func<VisualNode> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        Value = value;
        _builder = builder;
    }

    /// <summary>What the part is drawn from.</summary>
    public object? Value { get; private set; }

    /// <inheritdoc />
    public override void AdoptConfig(UiComponent next)
    {
        if (next is not Memo fresh) return;
        Value = fresh.Value;
        _builder = fresh._builder;
    }

    /// <inheritdoc />
    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var density = context.Density;
        var typeScale = context.TypeScale;
        if (_built is { } kept && MountedAt is { } at && !at.Owner.RebuildingAll && Equals(Value, _builtFrom)
            && ReferenceEquals(theme, _theme) && density == _density && typeScale.Equals(_typeScale))
        {
            return kept;
        }

        var built = _builder();
        _built = built;
        _builtFrom = Value;
        _theme = theme;
        _density = density;
        _typeScale = typeScale;
        return built;
    }
}
