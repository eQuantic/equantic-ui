using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The config each class of the hand-written mirror takes holds what its C# class lets an object initializer set,
/// and nothing C# does not have (#1823). A transpiled initializer is typed against the config the twin's constructor
/// takes, so a member the config lacks is a TS2353 the runtime's `tsc` raises only once some component first sets
/// it: `BoxStyleConfig` lacked `foreground`, carried by `BoxStyle` since #614, until a slice of #1606 set it and had
/// to stop and repair the mirror. A member the config declares and C# no longer has would never be met at all.
/// <para>
/// A config is a named interface (<c>BoxStyleConfig</c>), or a literal the constructor writes in place, alone or
/// intersected with interfaces (<c>VisualNodeConfig &amp; { … }</c>), and what a node's wire shape (<c>nodes.ts</c>)
/// declares it is written ONCE, there: <c>ConfigOf&lt;DraggableNode, 'child'&gt;</c> is the shape's own members, each
/// optional, less what every node has and what the constructor says in the class's own types, and a config that
/// names a wire shape (<c>StyleDiffValue</c>) takes all of its members. A config written from its own class is read
/// the same way: <c>Partial&lt;Omit&lt;BoxStyle, 'width' | 'height'&gt;&gt; &amp; { … }</c> holds the class's fields less the
/// ones named, and what its literal adds, so a member the class declares is declared once. <c>EqConfig</c>, a record of anything, takes
/// every member and so can lack none: a class that takes it is not read. Each config is read both ways: the C#
/// class's public settable members (set or init, inherited ones included) against the config's members, those it
/// extends or intersects included. A member the constructor also takes as a parameter is no exception: eqc writes
/// what an initializer sets into the config, wherever else the constructor could have taken it
/// (<c>new Image(src, 1, 2) { Label = "x" }</c> is <c>new Image(src, 1, 2, 'cover', '', { label: 'x' })</c>). A
/// member absent on purpose is named in <c>vocabulary-config.baseline.txt</c> with its reason, by its config or by
/// the C# type that declares it, and the list may only shrink: an entry that no longer differs fails until it is
/// removed.
/// </para>
/// </summary>
public class VocabularyConfigShapeTests
{
    private static string RepoRoot([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));

    private static string BaselinePath([CallerFilePath] string sourcePath = "") =>
        Path.Combine(Path.GetDirectoryName(sourcePath)!, "vocabulary-config.baseline.txt");

    /// <summary>A comment, which the reading skips: one naming <c>constructor(</c> or holding a brace would
    /// otherwise be read as code, and the class it sits in skipped or misread without a word. A line comment opens a
    /// line or follows a space, so a <c>//</c> inside a string or an address is left as it is.</summary>
    private static readonly Regex Comment = new(@"/\*[\s\S]*?\*/|(?<=^|\s)//[^\n]*", RegexOptions.Compiled | RegexOptions.Multiline);

    /// <summary>The hand-written mirrors, one text of them all, without their comments.</summary>
    private static string MirrorText() => Comment.Replace(string.Join("\n",
        HandWrittenMirrors.Paths(RepoRoot()).Select(File.ReadAllText)), "");

    /// <summary>
    /// The text between the bracket just before <paramref name="open"/> and the one that closes it: a brace by
    /// default, or the parenthesis of a parameter list.
    /// </summary>
    private static string Body(string text, int open, char opening = '{', char closing = '}')
    {
        var depth = 1;
        var index = open;
        while (index < text.Length && depth > 0)
        {
            if (text[index] == opening) depth++;
            else if (text[index] == closing) depth--;
            index++;
        }
        return text[open..(index - 1)];
    }

    /// <summary>The body of the class that constructs this one: its own, or the nearest one above it that declares a
    /// constructor, which a class that declares none inherits (<c>Row</c> and <c>Column</c>, one line's).</summary>
    private static string ConstructedBy(string text, Match declaration)
    {
        var body = Body(text, declaration.Index + declaration.Length);
        if (body.Contains("constructor(", StringComparison.Ordinal)
            || Regex.Match(declaration.Value, @"\bextends (\w+)") is not { Success: true } extends) return body;
        var above = Regex.Match(text, $@"(?:export )?(?:abstract )?\bclass {extends.Groups[1].Value}\b[^{{]*\{{");
        return above.Success ? ConstructedBy(text, above) : body;
    }

    private static string Camel(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    /// <summary>
    /// The members a type literal's body declares at its own level: whatever nests in braces, parentheses or
    /// brackets (a nested literal, a function type's parameters) is read as nothing.
    /// </summary>
    private static HashSet<string> TopLevelMembers(string body)
    {
        var top = new StringBuilder();
        var depth = 0;
        foreach (var character in body)
        {
            if (character is '{' or '(' or '[') depth++;
            else if (character is '}' or ')' or ']') depth--;
            else if (depth == 0) top.Append(character);
        }
        return Regex.Matches(top.ToString(), @"(?:^|[;,\n])\s*(?:readonly\s+)?['""]?([\w-]+)['""]?\??\s*:")
            .Select(member => member.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>
    /// The wire shapes of <c>nodes.ts</c>: each interface's own members, and those of the shapes it extends, such as the
    /// <c>SurfaceOffers</c> the code surface and the sheet surface share (#1024). What a config derives from one
    /// (<c>ConfigOf&lt;Wire&gt;</c>) is read here, never copied into the mirror. An interface that extends something else is
    /// not read.
    /// </summary>
    private static Dictionary<string, HashSet<string>> WireShapes()
    {
        var text = Comment.Replace(File.ReadAllText(
            Path.Combine(RepoRoot(), "src", "eQuantic.UI.Runtime", "src", "shared", "nodes.ts")), "");
        var declared = Regex.Matches(text, @"export interface (\w+)(?:\s+extends\s+([\w,\s]+?))?\s*\{").ToDictionary(
            shape => shape.Groups[1].Value,
            shape => (Parents: shape.Groups[2].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                Members: TopLevelMembers(Body(text, shape.Index + shape.Length))), StringComparer.Ordinal);

        HashSet<string>? Whole(string name)
        {
            if (!declared.TryGetValue(name, out var shape)) return null;
            var members = new HashSet<string>(shape.Members, StringComparer.Ordinal);
            foreach (var parent in shape.Parents)
            {
                if (Whole(parent) is not { } inherited) return null;
                members.UnionWith(inherited);
            }
            return members;
        }

        var shapes = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var name in declared.Keys)
            if (Whole(name) is { } members) shapes[name] = members;
        return shapes;
    }

    /// <summary>The parts of a type expression at its own level: what a bracket, a parenthesis or an angle holds is read as one.</summary>
    private static List<string> SplitTopLevel(string text, char separator)
    {
        var parts = new List<string>();
        var depth = 0;
        var from = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var character = text[i];
            if (character is '{' or '(' or '[' or '<') depth++;
            else if (character is '}' or ')' or ']' || (character == '>' && (i == 0 || text[i - 1] != '=')))
                depth--;
            else if (character == separator && depth == 0)
            {
                parts.Add(text[from..i].Trim());
                from = i + 1;
            }
        }
        parts.Add(text[from..].Trim());
        return parts.Where(part => part.Length > 0).ToList();
    }

    /// <summary>
    /// What a part of a config's type says when it is no named interface: <c>ConfigOf&lt;Wire, 'a' | 'b'&gt;</c>, the wire
    /// shape's own members less <c>VisualNodeValue</c>'s and the ones named, or null for any other part. A wire shape
    /// the reading cannot find fails, rather than reading as a config with no members.
    /// </summary>
    private static HashSet<string>? Derived(string part, Dictionary<string, HashSet<string>> shapes)
    {
        var derivation = Regex.Match(part, @"^ConfigOf<\s*(\w+)\s*(?:,\s*([^>]+?))?\s*>$");
        if (!derivation.Success) return null;
        var wire = derivation.Groups[1].Value;
        if (!shapes.TryGetValue(wire, out var members))
            throw new InvalidOperationException($"ConfigOf<{wire}> names a wire shape that nodes.ts does not declare as an interface of VisualNodeValue.");
        var derived = new HashSet<string>(members, StringComparer.Ordinal);
        derived.ExceptWith(shapes["VisualNodeValue"]);
        derived.ExceptWith(Regex.Matches(derivation.Groups[2].Value, @"'(\w+)'").Select(taken => taken.Groups[1].Value));
        return derived;
    }

    /// <summary>
    /// The fields a class of the mirror declares at its own level, typed or not (<c>minWidth = 0</c>): what a config
    /// written from the class holds. A method, whose name a parameter list follows, is no field, and neither is a
    /// static. A class the reading cannot find fails, rather than reading as a config with no members.
    /// </summary>
    private static HashSet<string> ClassFields(string text, string name)
    {
        var declaration = Regex.Match(text, $@"\bclass {name}\b[^{{]*\{{");
        if (!declaration.Success)
            throw new InvalidOperationException($"A config is written from {name}, which no class of the mirror declares.");
        var top = new StringBuilder();
        var depth = 0;
        foreach (var character in Body(text, declaration.Index + declaration.Length))
        {
            if (character is '{' or '(' or '[')
            {
                // A parameter list stays as its opening bracket, so the method it follows never reads as `name: type`.
                if (depth++ == 0 && character == '(') top.Append('(');
            }
            else if (character is '}' or ')' or ']') depth--;
            else if (depth == 0) top.Append(character);
        }
        return Regex.Matches(top.ToString(), @"(?:^|[;\n])\s*(?:readonly\s+)?(\w+)\??\s*[:=]")
            .Select(field => field.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>
    /// What a config written from its class holds (<c>Partial&lt;Omit&lt;BoxStyle, 'width' | 'height'&gt;&gt; &amp; { … }</c>):
    /// the class's fields less the ones named, and the members of its literal. Null for an alias written any other way
    /// (<c>EqConfig</c>), which a class that takes it then reports as no config of the mirror.
    /// </summary>
    private static HashSet<string>? FromClass(string text, string expression)
    {
        var members = new HashSet<string>(StringComparer.Ordinal);
        var fromClass = false;
        foreach (var part in SplitTopLevel(expression, '&'))
        {
            var derivation = Regex.Match(part, @"^Partial<\s*(?:Omit<\s*(\w+)\s*,\s*([^>]+?)\s*>|(\w+))\s*>$");
            if (part.StartsWith('{')) members.UnionWith(TopLevelMembers(part[1..^1]));
            else if (derivation.Success)
            {
                fromClass = true;
                var fields = ClassFields(text, derivation.Groups[1].Success ? derivation.Groups[1].Value : derivation.Groups[3].Value);
                fields.ExceptWith(Regex.Matches(derivation.Groups[2].Value, @"'(\w+)'").Select(taken => taken.Groups[1].Value));
                members.UnionWith(fields);
            }
            else return null;
        }
        return fromClass ? members : null;
    }

    /// <summary>
    /// Each config the mirror names, an interface or a type written from its class, with its own members (the ones it
    /// derives from a wire shape or a class included) and the interfaces it extends.
    /// </summary>
    private static Dictionary<string, (HashSet<string> Members, string[] Extends)> Interfaces(string text, Dictionary<string, HashSet<string>> shapes)
    {
        var configs = Regex.Matches(text, @"interface (\w+Config)(?:\s+extends\s+([^{]+?))?\s*\{")
            .ToDictionary(
                match => match.Groups[1].Value,
                match =>
                {
                    var members = TopLevelMembers(Body(text, match.Index + match.Length));
                    var extends = new List<string>();
                    foreach (var part in SplitTopLevel(match.Groups[2].Value, ','))
                    {
                        if (Derived(part, shapes) is { } derived) members.UnionWith(derived);
                        else extends.Add(part);
                    }
                    return (members, extends.ToArray());
                });
        foreach (Match alias in Regex.Matches(text, @"\btype (\w+Config)\s*=\s*"))
        {
            // The alias runs to the first semicolon at its own level.
            var expression = SplitTopLevel(text[(alias.Index + alias.Length)..], ';')[0];
            if (FromClass(text, expression) is { } members) configs.Add(alias.Groups[1].Value, (members, []));
        }
        return configs;
    }

    /// <summary>An interface's members with the ones it extends.</summary>
    private static HashSet<string> MembersOf(string name, Dictionary<string, (HashSet<string> Members, string[] Extends)> interfaces)
    {
        var (members, extends) = interfaces[name];
        var all = new HashSet<string>(members, StringComparer.Ordinal);
        foreach (var parent in extends.Where(interfaces.ContainsKey)) all.UnionWith(MembersOf(parent, interfaces));
        return all;
    }

    /// <summary>
    /// The config parameter of a class's constructor: its name, the interface itself when it is one alone and the class's
    /// own otherwise (<c>Image.config</c>), with its members, those of the interfaces it extends or intersects
    /// (<c>VisualNodeConfig &amp; { … }</c>) and those its literal writes in place.
    /// </summary>
    private static (string Name, HashSet<string> Members, string[] Named)? ConfigOf(
        string type, string body, Dictionary<string, (HashSet<string> Members, string[] Extends)> interfaces,
        Dictionary<string, HashSet<string>> shapes)
    {
        var constructor = body.IndexOf("constructor(", StringComparison.Ordinal);
        if (constructor < 0) return null;
        var parameters = Body(body, constructor + "constructor(".Length, '(', ')');
        var match = Regex.Match(parameters, @"\bconfig\??\s*:\s*");
        if (!match.Success) return null;
        // The type runs to the next comma at its own level, or to the end of the parameters.
        var rest = parameters[(match.Index + match.Length)..];
        var parts = SplitTopLevel(rest, ',').Take(1).SelectMany(expression => SplitTopLevel(expression, '&')).ToList();
        var members = new HashSet<string>(StringComparer.Ordinal);
        var named = new List<string>();
        var literal = false;
        foreach (var part in parts)
        {
            if (part.StartsWith('{'))
            {
                literal = true;
                members.UnionWith(TopLevelMembers(part[1..^1]));
            }
            else if (Derived(part, shapes) is { } derived)
            {
                literal = true;
                members.UnionWith(derived);
            }
            else if (shapes.TryGetValue(part, out var wire) && !interfaces.ContainsKey(part))
                members.UnionWith(wire);
            else
                named.Add(part);
        }
        foreach (var name in named.Where(interfaces.ContainsKey)) members.UnionWith(MembersOf(name, interfaces));
        var label = !literal && named.Count == 1 && parts.Count == 1 ? named[0] : $"{type}.config";
        return (label, members, named.ToArray());
    }

    /// <summary>Each line of the baseline that names a member and the reason it is absent.</summary>
    private static Dictionary<string, string> Baseline() =>
        File.ReadAllLines(BaselinePath())
            .Where(line => line.Trim().Length > 0 && !line.TrimStart().StartsWith('#'))
            .Select(line => line.Split('|', 2, StringSplitOptions.TrimEntries))
            .ToDictionary(parts => parts[0], parts => parts.Length > 1 ? parts[1] : "", StringComparer.Ordinal);

    [Fact]
    public void EveryConfig_HoldsWhatItsClassLetsAnInitializerSet_AndNothingElse()
    {
        var text = MirrorText();
        var shapes = WireShapes();
        var interfaces = Interfaces(text, shapes);
        // 5 once the layout nodes' knobs became arguments: every one the mirror names, so one the reading stops finding lowers it.
        interfaces.Should().HaveCountGreaterThanOrEqualTo(5, "every config interface of the mirror has to be read");
        var csharp = VocabularyTypesByTwinName.Get();
        var baseline = Baseline();
        baseline.Values.Should().NotContain(string.Empty, "every entry of the baseline says why the member is absent");
        var used = new HashSet<string>(StringComparer.Ordinal);
        var taken = new HashSet<string>(StringComparer.Ordinal);
        // A config typed as a record of anything (`EqConfig`) takes every member, so it can lack none.
        var open = Regex.Matches(text, @"export type (\w+) = Record<string, unknown>;")
            .Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
        open.Should().NotBeEmpty("the mirror's open config has to be recognised, or each class taking it reads as drift");
        var offenders = new List<string>();
        var read = 0;

        foreach (Match declaration in Regex.Matches(text, @"(?:export )?(?:abstract )?\bclass (\w+)[^{]*\{"))
        {
            var taker = declaration.Groups[1].Value;
            if (ConfigOf(taker, ConstructedBy(text, declaration), interfaces, shapes) is not var (name, members, named))
                continue;
            if (named.Any(open.Contains)) continue;
            read++;
            taken.UnionWith(named);
            foreach (var unknown in named.Where(type => !interfaces.ContainsKey(type)))
                offenders.Add($"{taker} takes its config as {unknown}, which is no config interface of the mirror");
            if (!csharp.TryGetValue(taker, out var type))
            {
                offenders.Add($"{taker} takes {name}, and mirrors no C# type");
                continue;
            }
            var settable = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.SetMethod is { IsPublic: true })
                .GroupBy(property => Camel(property.Name))
                .ToDictionary(group => group.Key, group => group.First().DeclaringType!.Name, StringComparer.Ordinal);

            foreach (var (member, declaredBy) in settable.Where(pair => !members.Contains(pair.Key)))
            {
                var byConfig = $"{name}.{member}";
                var byType = $"{declaredBy}.{member}";
                if (baseline.ContainsKey(byConfig)) used.Add(byConfig);
                else if (baseline.ContainsKey(byType)) used.Add(byType);
                else offenders.Add($"{byConfig}: {taker} lets an initializer set {declaredBy}.{member}, and the config lacks it");
            }
            foreach (var member in members.Where(member => !settable.ContainsKey(member)))
            {
                var byConfig = $"{name}.{member}";
                if (baseline.ContainsKey(byConfig)) used.Add(byConfig);
                else offenders.Add($"{byConfig}: the config declares it, and {taker} has no settable {member}");
            }
        }

        // 34 once the values built from their arguments took none: a class the reading stops finding lowers it, where a
        // floor far below would let it go.
        read.Should().BeGreaterThanOrEqualTo(34, "every class that takes a config has to be read, and one skipped is drift unseen");
        offenders.AddRange(interfaces.Keys
            .Where(name => !taken.Contains(name) && !interfaces.Values.Any(other => other.Extends.Contains(name)))
            .Select(name => $"{name} is taken by no class of the mirror, so nothing pins it to C#"));
        offenders.AddRange(baseline.Keys.Where(key => !used.Contains(key))
            .Select(key => $"{key} is in vocabulary-config.baseline.txt and no longer differs: remove it, the list may only shrink"));
        string.Join("\n", offenders).Should().BeEmpty("a transpiled initializer is typed against the config its twin takes, "
            + "so a member it lacks fails the runtime's tsc only once some component first sets it");
    }

    /// <summary>
    /// A node's twin takes its C# constructor's parameters, by the same names and in the same order, and its config
    /// after them (#2350). A transpiled <c>new Sortable(…)</c> hands every argument on by position, so a twin whose
    /// parameters stood in another order would set one knob from another's value, and two of one type would pass the
    /// runtime's <c>tsc</c>.
    /// </summary>
    [Fact]
    public void ANodesTwin_TakesItsConstructorsParameters_InTheirOrder()
    {
        var text = MirrorText();
        var csharp = VocabularyTypesByTwinName.Get();
        var read = new List<string>();
        var offenders = new List<string>();
        foreach (Match declaration in Regex.Matches(text, @"(?:export )?(?:abstract )?\bclass (\w+)[^{]*\{"))
        {
            var name = declaration.Groups[1].Value;
            if (!csharp.TryGetValue(name, out var type) || !typeof(Primitives.VisualNode).IsAssignableFrom(type)) continue;
            var body = ConstructedBy(text, declaration);
            var constructor = body.IndexOf("constructor(", StringComparison.Ordinal);
            if (constructor < 0 || type.GetConstructors().MaxBy(ctor => ctor.GetParameters().Length) is not { } widest) continue;
            read.Add(name);
            var twin = SplitTopLevel(Body(body, constructor + "constructor(".Length, '(', ')'), ',')
                .Select(parameter => Regex.Match(parameter, @"^(?:(?:public|private|readonly)\s+)*(\w+)").Groups[1].Value).ToList();
            var expected = widest.GetParameters().Select(parameter => parameter.Name!).ToList();
            if (twin.Contains("config")) expected.Add("config");
            if (!twin.SequenceEqual(expected))
                offenders.Add($"{name} takes ({string.Join(", ", twin)}), and C#'s takes ({string.Join(", ", expected)})");
        }

        read.Should().Contain(["Sortable", "TableViewport", "Listener", "Canvas", "Pressable", "Row", "Column"],
            "the scan must reach the twins it exists for, or the check below holds on nothing");
        string.Join("\n", offenders).Should().BeEmpty("a transpiled creation hands its arguments on by position");
    }

    /// <summary>
    /// A record or a struct whose twin is built from its constructor's arguments takes no config: eqc lays what an
    /// initializer sets over the built value, as C# assigns it after the constructor, and an argument of a type that
    /// takes several shapes of them (<c>new CornerRadii(20)</c>, one radius for four corners) decides nothing by its place.
    /// A twin that takes one again is a second way to build it, which no emitted code calls.
    /// </summary>
    [Fact]
    public void ATwinBuiltFromItsArguments_TakesNoConfig()
    {
        var built = Values().Where(twin => IsBuiltFromItsArguments(twin.Type)).ToList();
        built.Select(twin => twin.Type.Name).Should().Contain(["CornerRadii", "EdgeInsets", "Size", "Point", "Rect", "ShadowSpec"]);

        built.Where(twin => twin.TakesConfig).Select(twin => twin.Type.Name)
            .Should().BeEmpty("what an initializer sets on such a twin is laid over the built value (TwinIsBuiltFromItsArguments)");
    }

    /// <summary>
    /// And the other way: eqc hands every other record or struct what an initializer sets as a config, so a twin that
    /// takes none drops it without a word.
    /// </summary>
    [Fact]
    public void ATwinNotBuiltFromItsArguments_TakesAConfig()
    {
        var set = Values().Where(twin => !IsBuiltFromItsArguments(twin.Type)
            && twin.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Any(property => property.SetMethod is { IsPublic: true })).ToList();
        set.Select(twin => twin.Type.Name).Should().Contain(["BoxStyle", "StyleDiff"]);

        set.Where(twin => !twin.TakesConfig).Select(twin => twin.Type.Name).Should().BeEmpty();
    }

    /// <summary>The records and the structs of the vocabulary the mirror holds as classes with a constructor, and whether
    /// that constructor takes a config.</summary>
    private static IEnumerable<(Type Type, bool TakesConfig)> Values()
    {
        var text = MirrorText();
        var csharp = VocabularyTypesByTwinName.Get();
        foreach (Match declaration in Regex.Matches(text, @"(?:export )?(?:abstract )?\bclass (\w+)[^{]*\{"))
        {
            if (!csharp.TryGetValue(declaration.Groups[1].Value, out var type) || !IsAValue(type)) continue;
            var body = Body(text, declaration.Index + declaration.Length);
            var constructor = body.IndexOf("constructor(", StringComparison.Ordinal);
            if (constructor < 0) continue;
            yield return (type, Regex.IsMatch(Body(body, constructor + "constructor(".Length, '(', ')'), @"\bconfig\b"));
        }
    }

    private static bool IsAValue(Type type) => type.IsValueType || type.GetMethod("<Clone>$") is not null;

    /// <summary>The compiler's <c>TwinIsBuiltFromItsArguments</c>, asked of the type: a positional record or struct, or
    /// a record with no public constructor that takes nothing.</summary>
    private static bool IsBuiltFromItsArguments(Type type) =>
        type.GetMethod("Deconstruct") is not null || (!type.IsValueType && type.GetConstructor(Type.EmptyTypes) is null);
}
