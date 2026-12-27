using System.Reflection;
using System.Text.RegularExpressions;
using eQuantic.UI.Codegen;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web.Build;

/// <summary>
/// Generates the TypeScript module that NAMES every member a page may read of a vocabulary type on its hand-written
/// twin (<c>src/shared/twin-members.generated.ts</c>), so the runtime's own type check fails on a member the twin
/// lacks, or holds in another shape.
/// <para>
/// A member JavaScript does not find is <c>undefined</c>, with no error at the build: eqc compiles the read, because the
/// C# type has the member, and bun strips the types without checking them. A spreadsheet measured a cell's room as its
/// width minus <c>CellPadding.Horizontal</c>, compared against <c>NaN</c>, and drew a number that did not fit (#2193).
/// The shape matters as much: <c>VectorPaint.None</c> is a field in C#, its twin declared a static METHOD, and the
/// realizer read <c>kind</c> off the function itself and drew nothing, in 79 places of one site, all of them right from
/// the server and wrong once hydrated.
/// </para>
/// <para>
/// The comparison is <c>tsc</c>'s rather than a pattern over the twins' text, so a member is found where TypeScript finds
/// it: declared, inherited, a constructor's <c>readonly</c> parameter or a getter. Nothing imports the module, so it ships
/// nothing.
/// </para>
/// </summary>
public static class TwinMembersTsGenerator
{
    /// <summary>What a page never reads off a twin by its name: the members every C# type has, which eqc writes as calls
    /// into the runtime (equality, a hash, text), a record's deconstruction, which it writes as reads, and an indexer.</summary>
    private static readonly HashSet<string> WrittenOtherwise =
        ["Equals", "GetHashCode", "ToString", "<Clone>$", "Deconstruct", "Item"];

    /// <summary>Where a node was written, which only a design-mode compilation sets and only the design host, a .NET
    /// process, reads.</summary>
    private static readonly HashSet<string> SetByADesignHost = [nameof(VisualNode.Origin), nameof(VisualNode.OriginLabel)];

    /// <param name="modules">The runtime's modules a twin may be declared in, each file's path from <c>src/shared</c>
    /// without its extension (<c>devices/app-lifecycle</c>, <c>../router/navigator</c>) and its text: which module
    /// declares a twin, and as what, is read from them.</param>
    public static string Generate(IReadOnlyDictionary<string, string> modules)
    {
        var twins = Twins(modules).ToList();
        var ts = new CodeWriter();
        ts.AppendLine("/**");
        ts.AppendLine(" * GENERATED — do not edit. Every member a page may read of a C# vocabulary type, named on its twin, so");
        ts.AppendLine(" * `tsc` fails on one the twin lacks or holds in another shape: a member JavaScript does not find is");
        ts.AppendLine(" * `undefined`, and nothing else says so. Nothing imports this module, so it ships nothing.");
        ts.AppendLine(" * Regenerate: EQ_UPDATE_TWIN_MEMBERS_TS=1 dotnet test eQuantic.UI.Web.Tests");
        ts.AppendLine(" * (TwinMembersTsGeneratorTests pins this file byte-for-byte against the generator).");
        ts.AppendLine(" *");
        ts.AppendLine(" * An error here names the member: write it on the twin, or mark it `[ServerOnly]` in C# where a page has");
        ts.AppendLine(" * no use for it, and eqc refuses the read (EQ2010).");
        ts.AppendLine(" */");
        foreach (var module in twins.GroupBy(twin => twin.Module).OrderBy(group => group.Key, StringComparer.Ordinal))
            ts.AppendLine($"import type {{ {string.Join(", ", module.Select(twin => twin.Name))} }} from '{(module.Key.StartsWith("../", StringComparison.Ordinal) ? "" : "./")}{module.Key}';");
        ts.AppendLine();
        ts.AppendLine("type Callable = (...args: never[]) => unknown;");
        ts.AppendLine();
        ts.AppendLine("/** Whether a member may hold nothing. One whose type is `unknown` says nothing of it, and is taken. */");
        ts.AppendLine("type MayBeNothing<V> = unknown extends V ? false : undefined extends V ? true : null extends V ? true : false;");
        ts.AppendLine();
        ts.AppendLine("/** Members C# reads as values and never finds null: a method in their place hands the page the function itself, and");
        ts.AppendLine(" * an optional member reads as undefined, where C# finds the type's default. */");
        ts.AppendLine("type Reads<T, K extends { [M in keyof T]-?: MayBeNothing<T[M]> extends true ? never : Extract<T[M], Callable> extends never ? M : never }[keyof T]> = T[K];");
        ts.AppendLine();
        ts.AppendLine("/** Members C# reads as values that may be null, and a page asks for one with `is null`, which finds undefined too. */");
        ts.AppendLine("type MayRead<T, K extends { [M in keyof T]-?: Extract<T[M], Callable> extends never ? M : never }[keyof T]> = T[K];");
        ts.AppendLine();
        ts.AppendLine("/** Members C# calls: a value in their place is no function. */");
        ts.AppendLine("type Calls<T, K extends { [M in keyof T]-?: T[M] extends Callable ? M : never }[keyof T]> = T[K];");
        ts.AppendLine();
        ts.AppendLine("/** Members that hold a delegate, a value that is a function on both sides, and never null in C#. */");
        ts.AppendLine("type Holds<T, K extends { [M in keyof T]-?: MayBeNothing<T[M]> extends true ? never : M }[keyof T]> = T[K];");
        ts.AppendLine();
        ts.AppendLine("/** Members that hold a delegate or null. */");
        ts.AppendLine("type MayHold<T, K extends keyof T> = T[K];");
        foreach (var twin in twins)
        {
            ts.AppendLine();
            using (ts.BeginBlock($"export type {twin.Name}Members = [", "];"))
                foreach (var use in twin.Uses)
                    ts.AppendLine($"{use.Kind}<{use.Of}, {string.Join(" | ", use.Members.Select(member => $"'{member}'"))}>,");
        }

        return ts.ToString();
    }

    /// <summary>The public types of the vocabulary no module of <paramref name="modules"/> declares, by name: what
    /// <see cref="Generate"/> holds nothing of.</summary>
    public static IReadOnlyList<string> WithoutATwin(IReadOnlyDictionary<string, string> modules) =>
        [.. Vocabulary().Where(type => Declared(NameOf(type), modules) is null).Select(NameOf)];

    private static IEnumerable<Type> Vocabulary() =>
        typeof(VisualNode).Assembly.GetExportedTypes()
            .Where(type => !type.IsEnum && !type.IsInterface && !typeof(Delegate).IsAssignableFrom(type)
                && !typeof(Attribute).IsAssignableFrom(type) && !StaysOnTheServer(type))
            .OrderBy(NameOf, StringComparer.Ordinal);

    /// <summary>Whether a page may not name the type (EQ2010): it is marked, or the type that holds it is.</summary>
    private static bool StaysOnTheServer(Type? type) =>
        type is not null && (type.IsDefined(typeof(ServerOnlyAttribute), inherit: false) || StaysOnTheServer(type.DeclaringType));

    /// <summary>Every public type of the vocabulary with a twin written in <paramref name="modules"/>, by its name. A type
    /// may be a class in one module and a table of constants in another, as <see cref="Space"/>'s steps are in the
    /// generated design system: its twin is the class, the one whose instances a page holds.</summary>
    /// <exception cref="InvalidOperationException">Two modules declare the twin of one type alike, so neither can be told
    /// to be it.</exception>
    private static IEnumerable<Twin> Twins(IReadOnlyDictionary<string, string> modules)
    {
        foreach (var type in Vocabulary())
        {
            var name = NameOf(type);
            if (Declared(name, modules) is not { } declared) continue;
            if (declared.Count > 1)
                throw new InvalidOperationException($"{name} has a twin in each of {string.Join(" and ", declared.Select(d => d.Module))}: "
                    + "which one a page holds cannot be told, so one of them takes another name.");
            var (module, match) = declared[0];
            var instance = match.Groups[1].Value != "class" ? null
                : match.Groups[2].Success ? $"{name}<{string.Join(", ", type.GetGenericArguments().Select(_ => "unknown"))}>"
                : name;
            if (Uses(type, name, instance) is { Count: > 0 } uses) yield return new Twin(name, module, uses);
        }
    }

    /// <summary>The declarations of the twin called <paramref name="name"/>, a class's before a constant's, or null.</summary>
    private static List<(string Module, Match Match)>? Declared(string name, IReadOnlyDictionary<string, string> modules) =>
        modules.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => (Module: pair.Key, Match: Regex.Match(pair.Value,
                $@"^export (?:abstract )?(class|const) {name}\b(<[^>{{]*>)?", RegexOptions.Multiline)))
            .Where(candidate => candidate.Match.Success)
            .GroupBy(candidate => candidate.Match.Groups[1].Value)
            .OrderBy(kind => kind.Key == "class" ? 0 : 1)
            .FirstOrDefault()?.ToList();

    /// <summary>
    /// The members of <paramref name="type"/> a page may read, in the groups the module names them in.
    /// <paramref name="instance"/> is the instance type of the twin called <paramref name="name"/>, or null where the
    /// browser holds the type as data (<see cref="TwinIsDataAttribute"/>) or as one constant: the export then carries the
    /// type's statics alone, and its members are <c>VocabularyValueConformanceTests</c>'s to hold.
    /// </summary>
    private static List<MemberUse> Uses(Type type, string name, string? instance) =>
        type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(IsReadByAPage)
            .Select(member => (Name: char.ToLowerInvariant(member.Name[0]) + member.Name[1..], Kind: KindOf(member), IsStatic: IsStatic(member)))
            .Where(member => member.IsStatic || instance is not null)
            .Distinct()
            .GroupBy(member => (member.IsStatic, member.Kind))
            .OrderBy(group => group.Key.IsStatic).ThenByDescending(group => group.Key.Kind, StringComparer.Ordinal)
            .Select(group => new MemberUse(group.Key.Kind, group.Key.IsStatic ? $"typeof {name}" : instance!,
                [.. group.Select(member => member.Name).Order(StringComparer.Ordinal)]))
            .ToList();

    private static bool IsReadByAPage(MemberInfo member) =>
        member is PropertyInfo or FieldInfo { IsLiteral: false } or MethodInfo { IsSpecialName: false }
        && member.DeclaringType!.Assembly == typeof(VisualNode).Assembly
        && !WrittenOtherwise.Contains(member.Name) && !SetByADesignHost.Contains(member.Name)
        && member.GetCustomAttribute<ServerOnlyAttribute>() is null;

    private static string KindOf(MemberInfo member)
    {
        if (member is MethodInfo) return "Calls";
        var (type, nullability) = member is PropertyInfo property
            ? (property.PropertyType, new NullabilityInfoContext().Create(property))
            : (((FieldInfo)member).FieldType, new NullabilityInfoContext().Create((FieldInfo)member));
        var nullable = nullability.ReadState != NullabilityState.NotNull;
        return typeof(Delegate).IsAssignableFrom(type) ? nullable ? "MayHold" : "Holds" : nullable ? "MayRead" : "Reads";
    }

    private static bool IsStatic(MemberInfo member) => member switch
    {
        MethodInfo method => method.IsStatic,
        FieldInfo field => field.IsStatic,
        PropertyInfo property => property.GetAccessors()[0].IsStatic,
        _ => false,
    };

    private static string NameOf(Type type) => type.Name.Split('`')[0];

    private sealed record Twin(string Name, string Module, IReadOnlyList<MemberUse> Uses);

    private sealed record MemberUse(string Kind, string Of, IReadOnlyList<string> Members);
}
