using System.Collections;
using System.Globalization;
using System.Reflection;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// WHAT A BUILT NODE SAYS, as (path, value) pairs (#2567). One reader, written once, for every node of the vocabulary:
/// <list type="bullet">
/// <item>a node with no child (<see cref="StyleSurface.Nodes"/>) says every member it declares that is not anatomy, a
/// word or a glyph: the members the style surface enumerates for it, a size, a colour, a type and the typographic flags;</item>
/// <item>a node that holds children says its style values (a <see cref="Box"/>'s <see cref="BoxStyle"/>, whole) and the
/// colours, corners, insets, distances and fixed sizes it carries, which that surface leaves out because a realizer cannot
/// fail to draw them;</item>
/// <item>every style value is descended into by reflection, member by member, a list's elements by position.</item>
/// </list>
/// What is <see cref="Anatomy"/> is not read; a size that fills or hugs is not a look; a word is content, and a glyph, a
/// drawing or a page inside a frame is content. A member at its type's default, and a value the probe theme names, are told as they are. A node or
/// a value with no reader fails naming the type, which is the question to answer when the vocabulary grows.
/// </summary>
internal sealed class LookReader(ProbeColors colors, ReadScope scope = ReadScope.Looks)
{
    private static readonly Anatomy Anatomy = new();
    private static readonly Assembly Vocabulary = typeof(VisualNode).Assembly;
    private static readonly HashSet<Type> Content = [typeof(string), typeof(IconGlyph), typeof(VectorDrawing), typeof(WebContent)];

    private bool Looks => scope == ReadScope.Looks;

    /// <summary>The looks of one node, without its children's.</summary>
    public IReadOnlyList<Look> Read(VisualNode node)
    {
        var looks = new List<Look>();
        var type = node.GetType();
        var name = type.Name;
        if (node is UiComponent or InheritedComponent)
        {
            if (!Looks) looks.Add(new Look(name, type.FullName!));
            return looks;
        }

        var childless = StyleSurface.Instance.Nodes.Contains(type);
        foreach (var member in Members(type))
        {
            if (member.GetValue(node) is not { } value) continue;
            var core = Nullable.GetUnderlyingType(member.PropertyType) ?? member.PropertyType;
            if (IsStructural(core)) continue;
            if (Looks && Anatomy.Is(member.Name, core, type)) continue;
            // A box's style is the box: its members are read as the node's own.
            var path = core == typeof(BoxStyle) ? name : $"{name}.{member.Name}";
            if (Looks && !childless && !IsLookKind(core)) continue;
            Describe(path, value, core, member.Name, looks, Says(member.PropertyType));
        }
        return looks;
    }

    /// <summary>The members of a node type to read: every public property its own type declares, which <see cref="Read"/> then
    /// keeps or leaves by what the member is.</summary>
    private static IEnumerable<PropertyInfo> Members(Type type)
    {
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.DeclaringType != typeof(VisualNode) && property.GetIndexParameters().Length == 0
                && property.GetMethod is { IsPublic: true })
            .OrderBy(property => property.MetadataToken);
    }

    /// <summary>A member a node holds as a child or answers by a handler: read through the tree, not here.</summary>
    private static bool IsStructural(Type type) => StyleSurface.IsStructural(type)
        || typeof(IEnumerable).IsAssignableFrom(type) && type != typeof(string) && StyleSurface.ElementOf(type) is null
        || (type.IsInterface && type.Assembly == Vocabulary);

    /// <summary>The kinds a node that holds children is read for: a colour, a corner, an inset, a size, a distance, a type,
    /// and the style values the vocabulary's roots reach.</summary>
    private static bool IsLookKind(Type type) =>
        type == typeof(ColorToken) || type == typeof(Color) || type == typeof(float) || type == typeof(double)
        || type == typeof(int) || type == typeof(TypeRole) || type == typeof(EdgeInsets) || type == typeof(SizeValue)
        || StyleValues.Contains(type);

    /// <summary>Every value of the vocabulary the style roots reach, to any depth: the values a node's style is made of.</summary>
    private static readonly HashSet<Type> StyleValues = Reach();

    private static HashSet<Type> Reach()
    {
        var reached = new HashSet<Type>();
        void Visit(Type type)
        {
            var core = Nullable.GetUnderlyingType(type) ?? type;
            if (StyleSurface.ElementOf(core) is { } element) core = Nullable.GetUnderlyingType(element) ?? element;
            if (core.Assembly != Vocabulary || core.IsEnum || typeof(VisualNode).IsAssignableFrom(core)
                || typeof(Delegate).IsAssignableFrom(core) || !reached.Add(core)) return;
            foreach (var member in StyleSurface.MembersOf(core)) Visit(member.PropertyType);
            // A closed set's kinds (a brush's) are values of the vocabulary too, with members of their own.
            if (core.IsClass && core.IsAbstract)
                foreach (var kind in Vocabulary.GetExportedTypes().Where(kind => !kind.IsAbstract && core.IsAssignableFrom(kind)))
                    Visit(kind);
        }
        foreach (var root in StyleSurface.Roots) Visit(root);
        return reached;
    }

    /// <summary>Whether a member can say it was written: a member that can be unset (nullable, or a reference) holds a value only
    /// when something wrote it, so a zero, a false or the first value of an enum on it IS a look; one that cannot be unset holds
    /// its default whether or not anything wrote it, and the default says nothing.</summary>
    private static bool Says(Type declared) => !declared.IsValueType || Nullable.GetUnderlyingType(declared) is not null;

    private void Describe(string path, object value, Type type, string member, List<Look> into, bool says)
    {
        type = Nullable.GetUnderlyingType(type) is { } underlying ? underlying : type;
        if (value is null) return;
        if (value is ColorToken token) { into.Add(new Look(path, colors.Name(token))); return; }
        if (value is Color color) { into.Add(new Look(path, colors.Name(new ColorToken(color)))); return; }
        if (value is SizeValue size) { DescribeSize(path, size, into); return; }
        if (value is TransitionSpec motion) value = Drawn(motion);
        // A colour laid where every colour is reads as that colour: what a fill of one colour looks like (#2528).
        if (value is SolidBrush { Area: BoxArea.Border, ClipTo: BoxArea.Border } solid) { into.Add(new Look(path, colors.Name(solid.Color))); return; }
        // Another brush is read as the kind it is, and a line or a radius as the form it takes, which no member of theirs says.
        if (value is Brush) type = value.GetType();
        if (value is GradientLine or RadialExtent) { into.Add(new Look(path, StyleSample.Label(value))); return; }
        if (Content.Contains(type)) { if (!Looks && value is string words) into.Add(new Look(path, words)); return; }
        if (type == typeof(bool)) { if (!Looks || says || (bool)value) into.Add(new Look(path, value.ToString()!)); return; }
        if (value is float f) { if (f != 0 || says || !Looks) into.Add(new Look(path, Number(f))); return; }
        if (value is double d) { if (d != 0 || says || !Looks) into.Add(new Look(path, Number(d))); return; }
        if (type.IsPrimitive && value is IConvertible integer)
        {
            var number = Convert.ToDouble(integer, CultureInfo.InvariantCulture);
            if (number != 0 || says || !Looks) into.Add(new Look(path, Number(number)));
            return;
        }
        if (type.IsEnum)
        {
            if (Looks && !says && Equals(value, Enum.ToObject(type, 0)) && type != typeof(TypeRole)) return;
            into.Add(new Look(path, value.ToString()!));
            return;
        }
        if (value is EdgeInsets insets)
        {
            if (insets != default || says || !Looks)
                into.Add(new Look(path, $"{Number(insets.Start)},{Number(insets.Top)},{Number(insets.End)},{Number(insets.Bottom)}"));
            return;
        }
        if (value is TypeScaling scaling)
        {
            if (scaling != default || says || !Looks) into.Add(new Look(path, Growth(scaling)));
            return;
        }
        if (value is IEnumerable and not string && StyleSurface.ElementOf(type) is { } element)
        {
            var index = 0;
            foreach (var item in (IEnumerable)value)
            {
                if (item is not null) Describe($"{path}[{index}]", item, element, member, into, true);
                index++;
            }
            return;
        }
        if (type.Assembly == Vocabulary && !typeof(VisualNode).IsAssignableFrom(type) && !typeof(Delegate).IsAssignableFrom(type))
        {
            DescribeValue(path, value, type, into);
            return;
        }
        if (!Looks) { into.Add(new Look(path, value.GetType().Name)); return; }
        throw new InvalidOperationException(
            $"{path}: the look reader has no form for a {type.FullName} (member {member}). Say whether it is a look, anatomy or content.");
    }

    /// <summary>A value of the vocabulary, member by member, the ones it holds at a default it cannot tell from unwritten left out.</summary>
    private void DescribeValue(string path, object value, Type type, List<Look> into)
    {
        var fresh = Fresh(type);
        var members = StyleSurface.MembersOf(type).ToList();
        // A value built only by its factories has no member a style can set, and would read as no look at all. Read for the
        // tree and not for its looks, it is data a node is handed (a table's axis, a layout's rule): the type it is, and each
        // number and flag that type answers.
        if (members.Count == 0 && !Looks)
        {
            into.Add(new Look(path, value.GetType().Name));
            foreach (var answer in Members(value.GetType()).Where(property => property.PropertyType.IsPrimitive || property.PropertyType.IsEnum))
                Describe($"{path}.{answer.Name}", answer.GetValue(value)!, answer.PropertyType, answer.Name, into, says: true);
            return;
        }
        if (members.Count == 0)
            throw new InvalidOperationException($"{path}: the look reader finds no member in a {type.FullName}. Give it a form of its own in Describe.");
        foreach (var member in members)
        {
            if (member.GetValue(value) is not { } held) continue;
            var core = Nullable.GetUnderlyingType(member.PropertyType) ?? member.PropertyType;
            if (IsStructural(core)) continue;
            if (Looks && Anatomy.Is(member.Name, core, type)) continue;
            if (Looks && fresh is not null && Equals(held, member.GetValue(fresh))) continue;
            Describe($"{path}.{member.Name}", held, core, member.Name, into, Says(member.PropertyType));
        }
    }

    /// <summary>
    /// The entries of a motion that a channel glides on (<see cref="TransitionSpec.MotionOf"/>): a theme's motion is laid over
    /// the default's by channel and both stay in the list, so an entry every channel of which a later one covers is no look.
    /// </summary>
    private static TransitionSpec Drawn(TransitionSpec motion)
    {
        var first = new TransitionSpec(motion.Channels, motion.DurationMs, motion.DelayMs) { Easing = motion.Easing };
        TransitionSpec? drawn = null;
        var covered = default(StyleChannels);
        foreach (var entry in (motion.Others ?? []).Reverse().Append(first))
        {
            if ((entry.Channels & ~covered) == 0) continue;
            covered |= entry.Channels;
            // An entry over the size glides the corners too, which are a part of it.
            if (entry.Channels.HasFlag(StyleChannels.Size)) covered |= StyleChannels.Corners;
            drawn = drawn is { } nearer ? entry.And(nearer) : entry;
        }
        return drawn ?? motion;
    }

    private void DescribeSize(string path, SizeValue size, List<Look> into)
    {
        if (size.Kind is SizeKind.Hug or SizeKind.Fill)
        {
            if (!Looks) into.Add(new Look(path, size.Kind.ToString()));
            return;
        }
        into.Add(new Look(path, size.Kind == SizeKind.Fixed ? Number(size.Value) : $"{size.Kind}({Number(size.Value)})"));
    }

    /// <summary>How a type grows with the person's text size, as one look: a scaling is built by its factories and states no
    /// member a style can set, so it is read whole, a table's stops included.</summary>
    private static string Growth(TypeScaling scaling) => scaling.Kind switch
    {
        TypeScalingKind.Linear when scaling.Ceiling is { } ceiling => $"Linear({Number(scaling.Growth)},{Number(ceiling)})",
        TypeScalingKind.Linear => $"Linear({Number(scaling.Growth)})",
        TypeScalingKind.Stops => $"Stops({string.Join(',', scaling.Table!.Select(stop => $"{Number(stop.Scale)}:{Number(stop.Size)}/{Number(stop.LineHeight)}"))})",
        _ => scaling.Kind.ToString(),
    };

    /// <summary>A new value of the type with its own defaults, or null when it cannot be made with none.</summary>
    private static object? Fresh(Type type)
    {
        try { return type.GetConstructor(Type.EmptyTypes) is not null || type.IsValueType ? Activator.CreateInstance(type) : null; }
        catch (Exception) { return null; }
    }

    private static string Number(double value) => Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture);
}
