using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace eQuantic.UI.Primitives;

/// <summary>
/// How a <see cref="TypeStyle"/> grows with the person's text size, stated with the style: a role, a
/// slot's style and a style written at a call site each grow as their author said, with no wrapper at
/// the place they are used.
/// <list type="bullet">
/// <item><see cref="Platform"/>: the size the platform itself sets a text of that size at, its own curve.
/// What a style has when it states nothing (<c>default(TypeScaling)</c>), since a ceiling the vocabulary
/// chose would keep a person at 200% from the text size they asked for.</item>
/// <item><see cref="Linear"/>: the handoff's <c>min(ceiling, 1 + growth × (s − 1))</c>.</item>
/// <item><see cref="Stops"/>: a size and a line box at each factor, which is how Apple states a style.</item>
/// </list>
/// <see cref="Fixed"/> is a growth of 0: the style is set at its own size at every text size.
/// <para>
/// A value type, as <see cref="SizeValue"/> is: one value and a <see cref="Kind"/>, appended to as a
/// language needs (<c>EnumValueAbiTests</c> pins the kind). Two scalings with the same table are equal,
/// the table comparing by its stops as <see cref="FontFamily"/> compares its files, so a theme that
/// builds its styles anew on every read still equals itself.
/// </para>
/// </summary>
[JsonConverter(typeof(TypeScalingJsonConverter))]
public readonly record struct TypeScaling
{
    private TypeScaling(TypeScalingKind kind, float growth, float? ceiling, ReadOnlyCollection<TypeStop>? table)
    {
        Kind = kind;
        Growth = growth;
        Ceiling = ceiling;
        Table = table;
    }

    /// <summary>The platform's own curve: the size its own function answers, with the line box and the
    /// tracking kept at the style's ratio to the size.</summary>
    public static TypeScaling Platform => default;

    /// <summary>A growth of 0: the style is set at its own size and line box at every text size.</summary>
    public static TypeScaling Fixed => Linear(0f, 1f);

    /// <summary>
    /// A size and a line box that grow by <c>min(ceiling, 1 + growth × (s − 1))</c> of the factor
    /// <c>s</c>, which is never read under 0.5. The tracking does not change. A ceiling left out is no
    /// ceiling, as WinUI's growth has none.
    /// </summary>
    /// <param name="growth">How much of a unit of the factor the style takes: 1 grows with the factor,
    /// 0.3 a third as fast, 0 not at all. From 0 to under 2, and finite: a negative one shrinks the type as the text grows,
    /// and from 2 on no size is left at the smallest factor, 0.5 (WinUI's own growth is under 2 at every size it sets).</param>
    /// <param name="ceiling">The most the style grows to, as a multiple of its size, at least 1.</param>
    public static TypeScaling Linear(float growth, float ceiling = float.PositiveInfinity)
    {
        if (!(growth >= 0f && growth < 2f))
            throw new ArgumentOutOfRangeException(nameof(growth), growth,
                "A growth must be a finite number from 0 to under 2: a negative one shrinks the type as the text grows, and from 2 on no size is left at the smallest factor, 0.5.");
        if (!(ceiling >= 1f))
            throw new ArgumentOutOfRangeException(nameof(ceiling), ceiling, "A ceiling must be at least 1.");
        return new TypeScaling(TypeScalingKind.Linear, growth, float.IsPositiveInfinity(ceiling) ? null : ceiling, null);
    }

    /// <summary>
    /// A size and a line box at each of a table's factors, the straight line between two, and the
    /// first stop's below the first and the last's above the last. A table is refused, saying what is
    /// wrong, when it is empty, when a factor is not a finite number above 0, when its factors do not
    /// strictly ascend, when a size or a line box is not above 0 or is smaller than the one before it,
    /// and when it states no size at a factor of 1 (a style's own size is its size at the platform's
    /// default text size).
    /// </summary>
    public static TypeScaling Stops(params IReadOnlyList<TypeStop> stops)
    {
        if (stops is null || stops.Count == 0)
            throw new ArgumentException("A table of stops needs at least one stop.", nameof(stops));
        var stated = false;
        for (var i = 0; i < stops.Count; i++)
        {
            var stop = stops[i];
            if (!(float.IsFinite(stop.Scale) && stop.Scale > 0f))
                throw new ArgumentException($"Stop {i} states a factor that is not a finite number above 0.", nameof(stops));
            if (!(float.IsFinite(stop.Size) && stop.Size > 0f))
                throw new ArgumentException($"Stop {i} states a size that is not a finite number above 0.", nameof(stops));
            if (!(float.IsFinite(stop.LineHeight) && stop.LineHeight > 0f))
                throw new ArgumentException($"Stop {i} states a line height that is not a finite number above 0.", nameof(stops));
            if (i > 0)
            {
                var before = stops[i - 1];
                if (!(stop.Scale > before.Scale))
                    throw new ArgumentException($"The factors of the stops must strictly ascend, and stop {i} does not.", nameof(stops));
                if (stop.Size < before.Size)
                    throw new ArgumentException($"A size must not be smaller than the one before it, and stop {i}'s is.", nameof(stops));
                if (stop.LineHeight < before.LineHeight)
                    throw new ArgumentException($"A line height must not be smaller than the one before it, and stop {i}'s is.", nameof(stops));
            }
            if (stop.Scale == 1f) stated = true;
        }
        if (!stated)
            throw new ArgumentException("The table states no size at a factor of 1.", nameof(stops));
        var copy = new TypeStop[stops.Count];
        for (var i = 0; i < copy.Length; i++) copy[i] = stops[i];
        return new TypeScaling(TypeScalingKind.Stops, 0f, null, new ReadOnlyCollection<TypeStop>(copy));
    }

    /// <summary>Which of the three ways this scaling grows.</summary>
    public TypeScalingKind Kind { get; }

    /// <summary>A <see cref="Linear"/> scaling's growth; 0 for the other kinds.</summary>
    public float Growth { get; }

    /// <summary>A <see cref="Linear"/> scaling's ceiling, and null when it states none and for the other kinds. Null
    /// and not infinity: a value that crosses to the browser as data, a theme's record holding a style, is JSON, which
    /// holds no infinity. The four members are auto-properties on purpose: that is how the browser's hydration knows a
    /// property a value holds from one it computes, and it brings a growth, a ceiling and each number of a stop back as
    /// the singles they are.</summary>
    public float? Ceiling { get; }

    /// <summary>The most a <see cref="Linear"/> scaling grows to, infinity when it states none: the resolution's own.</summary>
    internal float Limit => Ceiling ?? float.PositiveInfinity;

    /// <summary>The stops of a <see cref="Stops"/> scaling, and null for the other kinds, as <see cref="Ceiling"/> is: a
    /// getter that answered an empty list in place of null is computed to a reader of the assembly, and a table held by a
    /// theme's record then crossed with every number as the double its text parses to.</summary>
    public IReadOnlyList<TypeStop>? Table { get; }

    /// <summary>The same kind, growth, ceiling and stops.</summary>
    public bool Equals(TypeScaling other) =>
        Kind == other.Kind && Growth == other.Growth && Ceiling == other.Ceiling
        && (Table is null || Table.SequenceEqual(other.Table!));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Kind, Growth, Ceiling, Table?.Count);

    /// <summary>The scaling as it is written: <c>Platform</c>, <c>Linear(0.3, 1.15)</c> or <c>Stops(12)</c>.</summary>
    public override string ToString() => Kind switch
    {
        TypeScalingKind.Linear => Ceiling is { } ceiling ? $"Linear({Growth}, {ceiling})" : $"Linear({Growth})",
        TypeScalingKind.Stops => $"Stops({Table!.Count})",
        _ => "Platform",
    };
}
