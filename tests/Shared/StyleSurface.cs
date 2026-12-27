using System.Collections;
using System.Reflection;
using System.Text.Json.Serialization;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Tests;

/// <summary>
/// The style vocabulary, read from the assembly of <c>eQuantic.UI.Primitives</c> by three rules (#2527):
/// <list type="number">
/// <item>the style values: every public settable member (init-only and positional, and a constructor's parameter
/// that sets a member with no setter) of <see cref="BoxStyle"/>, and of every vocabulary value it reaches, to any
/// depth, a list's element included;</item>
/// <item>a member whose type is an enum, or a value its factories make in a closed set of forms
/// (<see cref="StyleSample.Cases"/>), is asked once per value, and a member whose type is an abstract record of the
/// vocabulary once per concrete kind the assembly holds, whose own members follow by rule 1: a brush's, and a list's
/// element's. A set a kind holds of its own (a layered brush's layers) is asked as one value, with one of each other
/// kind, and not descended again;</item>
/// <item>every concrete node with no child: its optional constructor parameters and its init-only members, each by
/// name, and the members of a vocabulary value one of them holds, by rule 1.</item>
/// </list>
/// A value with a sample (<see cref="StyleSample.IsWhole"/>: a number, a colour, a size, a face) is asked as one
/// value; any other value of the vocabulary is descended into. A member whose type is a delegate or a node is not a
/// style member and is skipped, the only skip there is. The five roots (<see cref="Roots"/>) are the names the suite
/// holds, and its first test asserts that each of their members is reached.
/// </summary>
internal sealed class StyleSurface
{
    /// <summary>The style values whose every member the enumeration must reach.</summary>
    public static readonly Type[] Roots =
        [typeof(BoxStyle), typeof(StyleDiff), typeof(ContentStyle), typeof(TypeStyle), typeof(TextRun)];

    private static readonly Assembly Vocabulary = typeof(BoxStyle).Assembly;

    private readonly List<StylePath> _paths = [];

    private StyleSurface()
    {
        Walk(typeof(BoxStyle), [], nameof(BoxStyle), typeof(BoxStyle), 0);
        Nodes = Vocabulary.GetExportedTypes()
            .Where(type => type is { IsAbstract: false, IsPublic: true } && typeof(VisualNode).IsAssignableFrom(type))
            .Where(HoldsNoChild)
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .ToList();
        foreach (var node in Nodes)
            foreach (var (name, type) in NodeMembers(node))
                Visit(type, [new StyleStep(name, node, type)], $"{node.Name}.{name}", node, 0);
        Paths = _paths.OrderBy(path => path.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>The vocabulary's style surface, read once.</summary>
    public static StyleSurface Instance { get; } = new();

    /// <summary>Every member path, ordered by name.</summary>
    public IReadOnlyList<StylePath> Paths { get; }

    /// <summary>The nodes of rule 3: every concrete node with no child.</summary>
    public IReadOnlyList<Type> Nodes { get; }

    /// <summary>The element type of a list type, or null for a type that is not one.</summary>
    public static Type? ElementOf(Type type)
    {
        if (type == typeof(string)) return null;
        if (type.IsArray) return type.GetElementType();
        var list = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>)
            ? type
            : type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IReadOnlyList<>));
        return list?.GetGenericArguments()[0];
    }

    /// <summary>
    /// The members of a style value: its public settable properties, and the parameters of its widest public
    /// constructor that set a property with no setter. Each by its property's name, in declaration order.
    /// </summary>
    public static IEnumerable<PropertyInfo> MembersOf(Type type)
    {
        var parameters = WidestConstructor(type)?.GetParameters().Select(p => p.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase)
            ?? [];
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0)
            .Where(property => IsSet(property) || parameters.Contains(property.Name))
            .OrderBy(property => property.MetadataToken);
    }

    /// <summary>A property a value is given: one with a public setter, or one an app reaches through a method of the value
    /// (<see cref="TransitionSpec.And"/>) and the wire writes, which says so with <see cref="JsonIncludeAttribute"/>.</summary>
    public static bool IsSet(PropertyInfo property) =>
        property.SetMethod is { } setter && (setter.IsPublic || property.IsDefined(typeof(JsonIncludeAttribute)));

    /// <summary>The public constructor with the most parameters, which every member of a value can be handed to.</summary>
    public static ConstructorInfo? WidestConstructor(Type type) =>
        type.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .OrderByDescending(constructor => constructor.GetParameters().Length)
            .FirstOrDefault();

    /// <summary>
    /// The members of a node of rule 3: the optional parameters of its widest constructor, by their names, and the
    /// init-only properties its own type declares (never <see cref="VisualNode"/>'s identity) that no parameter sets.
    /// </summary>
    public static IEnumerable<(string Name, Type Type)> NodeMembers(Type node)
    {
        var constructor = WidestConstructor(node);
        var parameters = constructor?.GetParameters() ?? [];
        foreach (var parameter in parameters.Where(p => p.HasDefaultValue))
            yield return (parameter.Name!, parameter.ParameterType);
        var named = parameters.Select(p => p.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var property in node.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(property => property.DeclaringType != typeof(VisualNode)
                                        && property.SetMethod is { IsPublic: true }
                                        && !named.Contains(property.Name))
                     .OrderBy(property => property.MetadataToken))
            yield return (char.ToLowerInvariant(property.Name[0]) + property.Name[1..], property.PropertyType);
    }

    /// <summary>A delegate or a node, which no style member is.</summary>
    public static bool IsStructural(Type type)
    {
        var core = Nullable.GetUnderlyingType(type) ?? type;
        if (typeof(Delegate).IsAssignableFrom(core) || typeof(VisualNode).IsAssignableFrom(core)) return true;
        return ElementOf(core) is { } element && IsStructural(element);
    }

    private static IEnumerable<Type> KindsOf(Type family) => Vocabulary.GetExportedTypes()
        .Where(type => !type.IsAbstract && family.IsAssignableFrom(type))
        .OrderBy(type => type.Name, StringComparer.Ordinal);

    private static bool HoldsNoChild(Type node)
    {
        if (typeof(IEnumerable).IsAssignableFrom(node)) return false;
        var constructor = WidestConstructor(node);
        if (constructor is null) return false;
        return !constructor.GetParameters().Any(p => IsStructuralChild(p.ParameterType))
               && !node.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                   .Where(p => p.DeclaringType != typeof(VisualNode))
                   .Any(p => IsStructuralChild(p.PropertyType));
    }

    /// <summary>A node, a list of nodes, or a delegate that answers one: what a node holds as a child.</summary>
    private static bool IsStructuralChild(Type type)
    {
        var core = Nullable.GetUnderlyingType(type) ?? type;
        if (typeof(VisualNode).IsAssignableFrom(core)) return true;
        if (typeof(Delegate).IsAssignableFrom(core))
            return core.GetMethod("Invoke") is { } invoke && Mentions(invoke.ReturnType);
        return ElementOf(core) is { } element && IsStructuralChild(element);
    }

    private static bool Mentions(Type type) =>
        typeof(VisualNode).IsAssignableFrom(Nullable.GetUnderlyingType(type) ?? type)
        || (type.IsGenericType && type.GetGenericArguments().Any(Mentions))
        || (ElementOf(type) is { } element && Mentions(element));

    private void Walk(Type owner, IReadOnlyList<StyleStep> steps, string name, Type root, int depth)
    {
        foreach (var member in MembersOf(owner))
        {
            if (IsStructural(member.PropertyType)) continue;
            Visit(member.PropertyType, [.. steps, new StyleStep(member.Name, owner, member.PropertyType)],
                $"{name}.{member.Name}", root, depth + 1);
        }
    }

    private void Visit(Type type, IReadOnlyList<StyleStep> steps, string name, Type root, int depth)
    {
        if (depth > 8) throw new InvalidOperationException($"{name}: the style surface nests deeper than any value should.");
        var core = Nullable.GetUnderlyingType(type) ?? type;
        if (StyleSample.Cases(core) is { } cases)
        {
            foreach (var value in cases)
                _paths.Add(new StylePath($"{name}={StyleSample.Label(value)}", root, steps, value));
            return;
        }

        if (core.IsClass && core.IsAbstract && core.Assembly == Vocabulary)
        {
            var member = steps[^1];
            foreach (var kind in KindsOf(core))
                Walk(kind, [.. steps.Take(steps.Count - 1), member with { Kind = kind }], $"{name}:{kind.Name}", root, depth);
            return;
        }

        if (!StyleSample.IsWhole(core) && ElementOf(core) is { } element)
        {
            var last = steps[^1];
            // A list of a value's own kind (a transition's further entries, none holding a list) is asked as one value.
            if (element == last.Owner)
            {
                _paths.Add(new StylePath(name, root, steps, null));
                return;
            }
            if (element.IsAbstract && element.Assembly == Vocabulary)
            {
                if (element.IsAssignableFrom(last.Owner))
                {
                    _paths.Add(new StylePath(name, root, steps, null));
                    return;
                }

                foreach (var kind in KindsOf(element))
                    Walk(kind, [.. steps.Take(steps.Count - 1), last with { Each = true, Kind = kind }], $"{name}[]:{kind.Name}", root, depth);
                return;
            }

            if (!StyleSample.IsWhole(element) && element.Assembly == Vocabulary)
            {
                Walk(element, [.. steps.Take(steps.Count - 1), last with { Each = true }], $"{name}[]", root, depth);
                return;
            }
        }

        if (StyleSample.IsWhole(core) || core.Assembly != Vocabulary || !MembersOf(core).Any())
        {
            // A value the suite has no sample for, and a value with no member to descend into, is still asked about:
            // its sample fails naming its type.
            _paths.Add(new StylePath(name, root, steps, null));
            return;
        }

        Walk(core, steps, name, root, depth);
    }
}
