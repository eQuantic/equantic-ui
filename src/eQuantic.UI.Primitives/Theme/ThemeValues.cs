namespace eQuantic.UI.Primitives;

/// <summary>
/// The values a theme carries beyond the members every theme answers: records of a design language's own
/// (Material's named colour roles) or of an app's (its brand's inks and type styles), at most one of each
/// type, keyed by that type (<see cref="IAppTheme.Values"/>). A component reads one with
/// <c>context.Theme.Value&lt;T&gt;()</c>, and a subtree lays its own over the theme's with
/// <c>theme.With(values: [...])</c>.
/// <para>
/// A record is data, the way a component slot is: colours as <see cref="ColorToken"/>, type styles, families,
/// distances, insets, shadows, motion, numbers, flags, strings, enums, and lists and records of them. Each one
/// crosses to the browser with the theme, and a colour follows the light and dark modes and the contrast
/// level on every target because it is a token like any other.
/// </para>
/// <para>
/// Immutable: <see cref="With"/> answers a new set. Nothing here reads a record's members, so a Photon app
/// compiled ahead of time keeps every record it declares as it declared it.
/// </para>
/// </summary>
[RuntimeProvided]
public sealed class ThemeValues
{
    private readonly object[] _records;

    private ThemeValues(object[] records) => _records = records;

    /// <summary>The set with no record: what a theme that declares none answers.</summary>
    public static ThemeValues None { get; } = new([]);

    /// <summary>
    /// A set of <paramref name="records"/>, kept in the order given.
    /// </summary>
    /// <exception cref="ArgumentException">A record is null, is a value type, or shares its type with another.</exception>
    public static ThemeValues Of(params object[] records)
    {
        ArgumentNullException.ThrowIfNull(records);
        Refuse(records);
        return records.Length == 0 ? None : new ThemeValues([.. records]);
    }

    /// <summary>Every record, in the order it was given.</summary>
    public IReadOnlyList<object> All => _records;

    /// <summary>The record of type <typeparamref name="T"/>, or null when the set holds none. A record is
    /// found by its own type, as it was keyed.</summary>
    public T? Get<T>() where T : class
    {
        foreach (var record in _records)
            if (record.GetType() == typeof(T))
                return (T)record;
        return null;
    }

    /// <summary>
    /// This set with <paramref name="records"/> laid over it: a record replaces the one of its type where
    /// that one stood, and a record of a type the set does not hold is added after the rest. Every other
    /// record is kept.
    /// </summary>
    /// <exception cref="ArgumentException">A record is null, is a value type, or shares its type with another
    /// of those given.</exception>
    public ThemeValues With(params object[] records)
    {
        ArgumentNullException.ThrowIfNull(records);
        Refuse(records);
        if (records.Length == 0) return this;
        var laid = new List<object>(_records);
        foreach (var record in records)
        {
            var at = laid.FindIndex(held => held.GetType() == record.GetType());
            if (at >= 0) laid[at] = record;
            else laid.Add(record);
        }
        return new ThemeValues([.. laid]);
    }

    private static void Refuse(object[] records)
    {
        var seen = new HashSet<Type>();
        for (var i = 0; i < records.Length; i++)
        {
            var record = records[i] ?? throw new ArgumentException(
                $"A theme's value is a record, and the one at position {i} is null.", nameof(records));
            var type = record.GetType();
            if (type.IsValueType)
                throw new ArgumentException(
                    $"A theme's value is a record of reference type, and {type.Name} is a value type: "
                    + "declare it as a record class, so a subtree can lay its own over it.", nameof(records));
            if (!seen.Add(type))
                throw new ArgumentException(
                    $"A theme carries one {type.Name}, and {type.Name} was given twice: a record is keyed by its type.",
                    nameof(records));
        }
    }
}
