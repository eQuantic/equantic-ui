using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// ONE SLOT RECORD of the theme (#2567): a record a family of components takes its look from, answered by a property of
/// <see cref="IAppTheme"/> (<c>Button</c>) or carried in the theme's <see cref="IAppTheme.Values"/>. The theme's own
/// are DERIVED, by the definition <c>ThemeBridge.SlotProperties()</c> states and <c>ThemeSlotsTests</c> holds, never
/// listed. The one place a slot is written by hand is <see cref="ProbeTheme"/>, which answers each by its property: a slot the theme
/// gains fails <c>TheCensus_ReachesEveryComponentAndEverySlot</c> by name until the probe theme answers it too.
/// <para>
/// A record a slot nests of its OWN type is a kind of it (a search field's look, <c>InputTheme.Search</c>): its members
/// are leaves, and the kinds it could nest in turn are not walked, since no component reads a kind of a kind.
/// </para>
/// <para>
/// A slot knows its leaves (every member that is no record, a ladder's rung and a nested slot's member included) and
/// builds the record a moved theme answers: every leaf, or one, set to another value.
/// </para>
/// </summary>
internal sealed class ThemeSlot(string name, Type record, PropertyInfo? property)
{
    private static readonly Assembly Vocabulary = typeof(IAppTheme).Assembly;

    /// <summary>The property of <see cref="IAppTheme"/>, or the record's own name when the theme carries it in its values.</summary>
    public string Name => name;

    /// <summary>The record's type.</summary>
    public Type Record => record;

    /// <summary>Whether the theme carries the record in its <see cref="IAppTheme.Values"/> rather than as a property.</summary>
    public bool InValues => property is null;

    /// <summary>The slots of the theme: every member of <see cref="IAppTheme"/> that is a record named for what it styles.</summary>
    public static IReadOnlyList<ThemeSlot> OfTheTheme()
    {
        var bridge = typeof(eQuantic.UI.Web.ThemeBridge).GetMethod("SlotProperties",
            BindingFlags.NonPublic | BindingFlags.Static) ?? throw new InvalidOperationException("ThemeBridge.SlotProperties is gone.");
        return [.. ((IEnumerable<PropertyInfo>)bridge.Invoke(null, null)!)
            .Select(property => new ThemeSlot(property.Name, property.PropertyType, property))];
    }

    /// <summary>A record a theme carries in its values, as a slot.</summary>
    public static ThemeSlot CarriedIn(Type record) => new(record.Name, record, null);

    /// <summary>The record the theme states: its property's answer, or the one of its values.</summary>
    public object? StatedBy(IAppTheme theme) =>
        property is null ? theme.Values.All.FirstOrDefault(held => held.GetType() == record) : property.GetValue(theme);

    /// <summary>Whether <paramref name="type"/> is a record of the vocabulary a slot nests: a ladder, a pair, another slot.</summary>
    public static bool IsRecord(Type type) => type is { IsClass: true } && type != typeof(string) && type.Assembly == Vocabulary;

    /// <summary>The members of a record that a slot sets.</summary>
    public static IEnumerable<PropertyInfo> MembersOf(Type type) =>
        type.GetProperties().Where(member => member.SetMethod is { IsPublic: true }).OrderBy(member => member.MetadataToken);

    private IReadOnlyList<SlotLeaf>? _leaves;
    private readonly Dictionary<string, (int From, int To)> _places = new(StringComparer.Ordinal);

    /// <summary>Every leaf of the record.</summary>
    public IReadOnlyList<SlotLeaf> Leaves => _leaves ??= Collect();

    private List<SlotLeaf> Collect()
    {
        var leaves = new List<SlotLeaf>();
        void Walk(Type type, string path, List<PropertyInfo> chain)
        {
            foreach (var member in MembersOf(type))
            {
                var next = new List<PropertyInfo>([.. chain, member]);
                var core = Nullable.GetUnderlyingType(member.PropertyType) ?? member.PropertyType;
                if (core == record && chain.Any(step => step.PropertyType == record)) continue;
                var from = leaves.Count;
                if (IsRecord(core)) Walk(core, $"{path}.{member.Name}", next);
                else leaves.Add(new SlotLeaf(this, $"{path}.{member.Name}", next));
                _places[$"{path}.{member.Name}"] = (from, leaves.Count);
            }
        }
        Walk(record, record.Name, []);
        return leaves;
    }

    /// <summary>
    /// What the census names of <paramref name="dead"/>, the leaves of this slot that move nothing: a table below the slot
    /// none of whose leaves moves anything is ONE name, its path, the highest such table, and every other dead leaf is its
    /// own. One leaf that moves breaks the name of every table above it.
    /// </summary>
    public IReadOnlyList<string> Named(IReadOnlySet<string> dead)
    {
        bool DeadWhole(string table) =>
            Leaves.All(leaf => !leaf.Path.StartsWith(table + ".", StringComparison.Ordinal) || dead.Contains(leaf.Path));
        string NameOf(string leaf)
        {
            // The first dot past the record's own name ends the highest table below the slot.
            for (var end = leaf.IndexOf('.', record.Name.Length + 1); end >= 0; end = leaf.IndexOf('.', end + 1))
                if (DeadWhole(leaf[..end])) return leaf[..end];
            return leaf;
        }
        return [.. Leaves.Select(leaf => leaf.Path).Where(dead.Contains).Select(NameOf).Distinct(StringComparer.Ordinal)];
    }

    /// <summary>
    /// The record a moved theme answers. <paramref name="stated"/> is what the probe theme states. Each leaf
    /// <paramref name="moves"/> answers true for is set to what <paramref name="pick"/> says of it and the value stated
    /// (<c>null</c> to leave it), and every other leaf keeps the stated value.
    /// </summary>
    public object Moved(object? stated, Func<SlotLeaf, bool> moves, Func<SlotLeaf, object?, object?> pick)
    {
        // How many leaves before each one move: a record's are side by side, so it is made again only when one of its own does.
        var before = new int[Leaves.Count + 1];
        for (var place = 0; place < Leaves.Count; place++) before[place + 1] = before[place] + (moves(Leaves[place]) ? 1 : 0);
        bool Moves(string path) => _places.TryGetValue(path, out var at) && before[at.To] > before[at.From];
        object Build(Type type, object? from, string path)
        {
            var made = Activator.CreateInstance(type)!;
            foreach (var member in MembersOf(type))
            {
                var core = Nullable.GetUnderlyingType(member.PropertyType) ?? member.PropertyType;
                var held = from is null ? null : member.GetValue(from);
                var here = $"{path}.{member.Name}";
                if (IsRecord(core))
                {
                    member.SetValue(made, Moves(here) ? Build(core, held, here) : held);
                    continue;
                }
                member.SetValue(made, Moves(here) ? pick(Leaves[_places[here].From], held) ?? held : held);
            }
            return made;
        }
        return Build(record, stated, record.Name);
    }
}
