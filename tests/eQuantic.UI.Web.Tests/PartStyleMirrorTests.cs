using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A part's look mirrors the style vocabulary, and a test holds the mirror (#2568, D2): every member of
/// <see cref="BoxStyle"/>, <see cref="ContentStyle"/> and <see cref="StyleDiff"/> is a member of <see cref="PartStyle"/> or
/// <see cref="PartDiff"/> under the same name, with the type it has there (a colour as a <see cref="ThemeColor"/>, a fill as a <see cref="ThemeBrush"/>, a
/// <see cref="StyleDiff"/> as a <see cref="PartDiff"/>, every one nullable), or a line of
/// <c>Coverage/part-style-mirror.baseline.txt</c> with its reason; and <see cref="PartStyle.ApplyTo"/> sets each one it
/// mirrors. A member a later slice adds to one of the three fails here until it is mirrored or given a line, so a part look
/// never falls behind the box it lays itself over.
/// <para>
/// A/B (<c>docs/PROVING.md</c>): renaming <c>PartStyle.Elevation</c> (to <c>Lift</c>) fails
/// <see cref="EveryMemberOfTheStyleVocabulary_IsMirrored_OrStandsInTheBaseline"/> naming <c>BoxStyle.Elevation</c>, and an
/// <c>ApplyTo</c> that drops the elevation fails <see cref="ApplyToSetsEveryMemberItMirrors"/>. Each was written into the
/// code and the test seen to fail on it.
/// </para>
/// </summary>
public class PartStyleMirrorTests
{
    private const string Update = "EQ_UPDATE_PART_STYLE_MIRROR";

    private static string BaselinePath([CallerFilePath] string sourcePath = "") =>
        Path.Combine(Path.GetDirectoryName(sourcePath)!, "Coverage", "part-style-mirror.baseline.txt");

    /// <summary>What a part look names its mirror of each source: the three of a box on <see cref="PartStyle"/>, a state's
    /// on <see cref="PartDiff"/>.</summary>
    private static readonly (Type Source, Type Mirror)[] Mirrors =
    [
        (typeof(BoxStyle), typeof(PartStyle)),
        (typeof(ContentStyle), typeof(PartStyle)),
        (typeof(StyleDiff), typeof(PartDiff)),
    ];

    /// <summary>The members of a source a look could carry: the ones an author sets (<c>BoxStyle.Content</c> is the nest
    /// the content members are mirrored flat from, and <c>IsEmpty</c> a question).</summary>
    private static IEnumerable<PropertyInfo> Members(Type source) =>
        source.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanWrite && property.Name != "EqualityContract")
            .Where(property => !(source == typeof(BoxStyle) && property.Name == nameof(BoxStyle.Content)));

    /// <summary>The type a source member has on the look: a colour as a <see cref="ThemeColor"/>, a fill as a
    /// <see cref="ThemeBrush"/>, a border as a <see cref="ThemeBorder"/>, a diff as a <see cref="PartDiff"/>, nullable.</summary>
    private static Type Mirrored(Type source)
    {
        var type = Nullable.GetUnderlyingType(source) ?? source;
        var mirror = type == typeof(ColorToken) ? typeof(ThemeColor)
            : type == typeof(Brush) ? typeof(ThemeBrush)
            : type == typeof(Border) ? typeof(ThemeBorder)
            : type == typeof(StyleDiff) ? typeof(PartDiff)
            : type == typeof(IReadOnlyList<ShadowSpec>) ? typeof(IReadOnlyList<ThemeShadow>)
            : type;
        return mirror.IsValueType ? typeof(Nullable<>).MakeGenericType(mirror) : mirror;
    }

    private static Dictionary<string, string> Baseline()
    {
        var entries = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(BaselinePath()).Where(line => line.Length > 0 && line[0] != '#'))
        {
            var split = line.IndexOf("  ", StringComparison.Ordinal);
            entries[line[..split]] = line[(split + 2)..];
        }
        return entries;
    }

    [Fact]
    public void EveryMemberOfTheStyleVocabulary_IsMirrored_OrStandsInTheBaseline()
    {
        var baseline = Baseline();
        var wrong = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var carried = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (source, mirror) in Mirrors)
            foreach (var member in Members(source))
            {
                var path = $"{source.Name}.{member.Name}";
                seen.Add(path);
                var target = mirror.GetProperty(member.Name);
                if (target is null)
                {
                    if (!baseline.ContainsKey(path))
                        wrong.Add($"{path} is neither a member of {mirror.Name} nor a line of the baseline");
                    continue;
                }
                carried.Add(path);
                if (baseline.ContainsKey(path)) wrong.Add($"{path} is carried by {mirror.Name} now: remove its line");
                if (target.PropertyType != Mirrored(member.PropertyType))
                    wrong.Add($"{mirror.Name}.{member.Name} is a {target.PropertyType.Name}, and {path}'s mirror is a {Mirrored(member.PropertyType).Name}");
            }

        wrong.AddRange(baseline.Keys.Where(path => !seen.Contains(path)).Select(path => $"{path} is in the baseline and is no member"));
        var reason = new Regex(@"^(anatomy|later #\d+)\b", RegexOptions.CultureInvariant);
        wrong.AddRange(baseline.Where(pair => !reason.IsMatch(pair.Value)).Select(pair => $"{pair.Key} has no reason of the two kinds"));

        if (Environment.GetEnvironmentVariable(Update) == "1")
        {
            // A removal alone: the lines whose member is gone or is carried now. A line is never added.
            var gone = baseline.Keys.Where(path => !seen.Contains(path) || carried.Contains(path)).ToHashSet();
            File.WriteAllLines(BaselinePath(), File.ReadAllLines(BaselinePath())
                .Where(line => line.Length == 0 || line[0] == '#' || !gone.Contains(line[..line.IndexOf("  ", StringComparison.Ordinal)])));
            return;
        }
        wrong.Should().BeEmpty("a part look carries every member of the style vocabulary, or says why not");
    }

    [Fact]
    public void EveryMemberOfThePartLook_MirrorsOneOfTheStyleVocabulary_ButTheOnesItAdds()
    {
        // The members that are no mirror: a step of the theme's shape scale, on a look and on a state of it (#2569), the
        // disabled condition, and a state's type role.
        var added = new[]
        {
            (typeof(PartStyle), nameof(PartStyle.Shape)), (typeof(PartStyle), nameof(PartStyle.Disabled)),
            (typeof(PartDiff), nameof(PartDiff.Shape)),
            // The role of the type a state hands down, read into its Type (#3010).
            (typeof(PartDiff), nameof(PartDiff.Role)),
        };
        var wrong = new List<string>();
        foreach (var (mirror, sources) in new[]
                 {
                     (typeof(PartStyle), new[] { typeof(BoxStyle), typeof(ContentStyle) }),
                     (typeof(PartDiff), new[] { typeof(StyleDiff) }),
                 })
            foreach (var member in mirror.GetProperties().Where(property => property.CanWrite && property.Name != "EqualityContract"))
            {
                if (added.Contains((mirror, member.Name))) continue;
                if (!sources.Any(source => source.GetProperty(member.Name) is not null))
                    wrong.Add($"{mirror.Name}.{member.Name} mirrors nothing of {string.Join(", ", sources.Select(source => source.Name))}");
            }
        wrong.Should().BeEmpty("a member of a part look is a member of the box it is laid over, by name");
    }

    [Fact]
    public void ApplyToSetsEveryMemberItMirrors()
    {
        var theme = PhotonTheme.Instance;
        var look = (PartStyle)Distinct(typeof(PartStyle));
        var box = look.ApplyTo(default, theme);
        var plain = default(BoxStyle);
        var unset = new List<string>();

        foreach (var member in typeof(PartStyle).GetProperties().Where(p => p.CanWrite && p.Name != "EqualityContract"))
        {
            if (member.Name is nameof(PartStyle.Shape) or nameof(PartStyle.Disabled)) continue;
            if (typeof(ContentStyle).GetProperty(member.Name) is { } contentMember && typeof(BoxStyle).GetProperty(member.Name) is null)
            {
                if (box.Content is null || contentMember.GetValue(box.Content) is null) unset.Add($"Content.{member.Name}");
                continue;
            }
            var own = typeof(BoxStyle).GetProperty(member.Name)!;
            if (Equals(own.GetValue(box), own.GetValue(plain))) unset.Add($"BoxStyle.{member.Name}");
        }
        unset.Should().BeEmpty("ApplyTo lays every member the look carries over the box");

        // A state's diff: each member of a PartDiff arrives on the StyleDiff it resolves to, a step of the shape scale as the
        // corners it names.
        var diff = (PartDiff)Distinct(typeof(PartDiff));
        var resolved = diff.Resolve(theme);
        typeof(PartDiff).GetProperties().Where(p => p.CanWrite && p.Name != "EqualityContract")
            .Where(p => p.Name is not (nameof(PartDiff.Shape) or nameof(PartDiff.Role)) && typeof(StyleDiff).GetProperty(p.Name)!.GetValue(resolved) is null)
            .Select(p => p.Name).Should().BeEmpty("a diff resolves every member it carries");
        box.Hover.Should().NotBeNull();
        box.Focus.Should().NotBeNull();
        box.Pressed.Should().NotBeNull();
    }

    /// <summary>
    /// Every member the disabled condition can state is drawn: over the look at rest, and over what the control's text lays
    /// on it. The members are read off <see cref="PartDiff"/>, so one a later slice adds fails here until both read it. The
    /// type and its role were dropped at rest, and over a populated look the corners, the size and the type were (#3010).
    /// </summary>
    [Fact]
    public void EveryMemberADisabledLookStates_IsDrawn_AtRestAndPopulated()
    {
        var theme = PhotonTheme.Instance;
        var every = (PartDiff)Distinct(typeof(PartDiff));
        var atRest = new List<string>();
        var populated = new List<string>();
        foreach (var member in typeof(PartDiff).GetProperties().Where(p => p.CanWrite && p.Name != "EqualityContract"))
        {
            var stated = new PartDiff();
            member.SetValue(stated, member.GetValue(every));
            if (new PartStyle { Disabled = stated }.ApplyTo(default, theme, disabled: true)
                .Equals(new PartStyle { Disabled = new PartDiff() }.ApplyTo(default, theme, disabled: true)))
                atRest.Add(member.Name);

            var other = new PartDiff();
            member.SetValue(other, Another(member.GetValue(every)!));
            var shown = new PartStyle { Populated = other, Disabled = stated }.ApplyTo(default, theme, disabled: true).Populated;
            // A motion is laid by channel over the one beneath it, so the condition's is asked of a channel both name.
            var condition = stated.Transition is { } motion ? shown?.Transition?.MotionOf(StyleChannels.Colors) == motion : Same(shown, stated.Resolve(theme));
            if (!condition) populated.Add(member.Name);
        }

        atRest.Should().BeEmpty("a member the disabled condition states is laid over the look at rest");
        populated.Should().BeEmpty("a member both the condition and the populated look state is the condition's");
    }

    /// <summary>Whether two resolved diffs state the same, a list of shadows by what it holds: resolving one makes a new list.</summary>
    private static bool Same(StyleDiff? shown, StyleDiff expected) => shown is not null
        && (shown.Shadows ?? []).SequenceEqual(expected.Shadows ?? [])
        && (shown with { Shadows = null }).Equals(expected with { Shadows = null });

    /// <summary>A value of a member that is not the one <see cref="Distinct"/> gives it.</summary>
    private static object Another(object value) => value switch
    {
        ThemeColor => (ThemeColor)ColorRole.TextPrimary,
        ThemeBrush => (ThemeBrush)ColorRole.TextPrimary,
        ThemeBorder => new ThemeBorder(4, ColorRole.TextPrimary),
        float number => number / 2,
        int number => number + 1,
        CornerRadii => new CornerRadii(9),
        TypeStyle => TypeStyle.OfSize(27, FontWeight.Medium, 0f, TypeScaling.Linear(1, 1.3f)),
        Enum step => Enum.GetValues(step.GetType()).GetValue(2)!,
        IReadOnlyList<ThemeShadow> => new ThemeShadow[] { new(0, 8, 9, 0, ColorRole.TextPrimary) },
        TransitionSpec => TransitionSpec.Colors(300),
        _ => throw new NotSupportedException($"{value.GetType().Name} has no other value here"),
    };

    /// <summary>An instance of <paramref name="type"/> with every writable member set to a value that is not its default.</summary>
    private static object Distinct(Type type)
    {
        var instance = Activator.CreateInstance(type)!;
        foreach (var property in type.GetProperties().Where(p => p.CanWrite && p.Name != "EqualityContract"))
        {
            var underlying = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            object value = underlying switch
            {
                _ when underlying == typeof(ThemeColor) => (ThemeColor)ColorRole.Surface,
                _ when underlying == typeof(ThemeBrush) => (ThemeBrush)ColorRole.Surface,
                _ when underlying == typeof(ThemeBorder) => new ThemeBorder(1, ColorRole.Surface),
                _ when underlying == typeof(float) => property.Name == nameof(PartStyle.IconSize) ? 20f : 0.5f,
                _ when underlying == typeof(int) => 3,
                _ when underlying == typeof(EdgeInsets) => EdgeInsets.All(7),
                _ when underlying == typeof(CornerRadii) => new CornerRadii(5),
                _ when underlying == typeof(SizeValue) => SizeValue.Fixed(40),
                _ when underlying == typeof(TypeStyle) => TypeStyle.OfSize(15, FontWeight.Bold, 0f, TypeScaling.Linear(1, 1.3f)),
                _ when underlying == typeof(TransitionSpec) => TransitionSpec.Colors(),
                { IsEnum: true } => Enum.GetValues(underlying).GetValue(1)!,
                _ when underlying == typeof(PartDiff) => Distinct(typeof(PartDiff)),
                _ when underlying == typeof(IReadOnlyList<ThemeShadow>) =>
                    new ThemeShadow[] { new(0, 1, 2, 0, ColorRole.Surface) },
                _ => throw new NotSupportedException($"{type.Name}.{property.Name} is a {underlying.Name}, which this test cannot set"),
            };
            property.SetValue(instance, value);
        }
        return instance;
    }
}
