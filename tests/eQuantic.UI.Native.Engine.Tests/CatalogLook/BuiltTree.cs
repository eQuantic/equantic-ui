using System.Collections;
using System.Reflection;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A COMPONENT BUILT AS A HOST HOLDS IT AFTER A FRAME, before any realizer (#2567): the element tree of the vocabulary's
/// own <see cref="BuildOwner"/>, every position's component built through the contained boundary every host builds with,
/// and no layout, no paint, no markup. The web, Photon and an email realize this same tree, so what is read here is read
/// once for all three. Each position says which component's build made its node
/// (<see cref="ComponentElement.Component"/>), which is how a look is named for the component that wrote it.
/// <para>
/// It also holds what the developer HANDED the component: every node reachable by reference from the component
/// instance's members (a constructor's argument kept as a property or a field, an item's icon, a builder's pre-built
/// node), which a walk skips whole, since a <c>Text</c> the developer built keeps the role they gave it under any theme
/// and is not the component's look.
/// </para>
/// </summary>
internal sealed class BuiltTree
{
    private BuiltTree(Element root, HashSet<VisualNode> handed)
    {
        Root = root;
        Handed = handed;
    }

    /// <summary>The root position.</summary>
    public Element Root { get; }

    /// <summary>The nodes the developer handed the component, compared by reference.</summary>
    public HashSet<VisualNode> Handed { get; }

    /// <summary>Builds <paramref name="root"/>, whose subject (the component the tree is drawn for) is the first
    /// instance of <paramref name="subject"/> reachable from it, under a theme and a density.</summary>
    public static BuiltTree Of(VisualNode root, Type? subject, IAppTheme theme, Density density, float width = 480f)
    {
        var handed = new HashSet<VisualNode>(ReferenceEqualityComparer.Instance);
        if (subject is not null && Find(root, subject, new HashSet<object>(ReferenceEqualityComparer.Instance)) is { } instance)
            new Collector(handed).Members(instance);
        // Built as it comes, with no boundary to contain a component that throws: the failure surface a boundary puts in its
        // place is a tree of its own, which a comparison would read as every look moved. A build that did not happen
        // surfaces as the exception.
        var owner = BuildOwner.Structural((component, context, _) => component.Build(context));
        var element = owner.Build(root, new ComponentContext(theme, density: density), width, rebuildAll: true);
        ShowLayers(element);
        return new BuiltTree(element, handed);
    }

    /// <summary>
    /// What a realizer does between the build and the layout, for the layers a tree holds: an overlay's child and an anchored node's
    /// panel are shown in the deferred slot of their position, so the components in them are built. A layer shown may hold layers of
    /// its own. A CLOSED layer is shown too, which a realizer does not (a tooltip's panel is built only while it is open): the census
    /// reads what a component writes for its panel, and a look written for a panel nobody has opened is as much a look. A layout
    /// builder's and an animated builder's child need a room and a clock, which only a layout has, and are not shown here.
    /// </summary>
    private static void ShowLayers(Element root)
    {
        var pending = new Stack<Element>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var at = pending.Pop();
            if (at is NodeElement holder)
            {
                switch (at.Configuration)
                {
                    case Overlay overlay:
                        pending.Push(holder.ShowDeferred(overlay.Child));
                        break;
                    case Anchored anchored:
                        pending.Push(holder.ShowDeferred(anchored.Panel));
                        break;
                }
            }
            for (var slot = 0; at.ChildAt(slot) is { } child; slot++) pending.Push(child);
        }
    }

    /// <summary>The first instance of <paramref name="subject"/> among the nodes <paramref name="at"/> is or holds: the root, or a
    /// node of the page a test puts a component on.</summary>
    private static VisualNode? Find(object? at, Type subject, HashSet<object> seen)
    {
        if (at is null || at is string || !seen.Add(at)) return null;
        if (subject.IsInstanceOfType(at)) return (VisualNode)at;
        if (at is IEnumerable items)
        {
            foreach (var item in items)
                if (Find(item, subject, seen) is { } inItems) return inItems;
            return null;
        }
        if (at is not VisualNode) return null;
        foreach (var held in new Collector(null).Held(at))
            if (Find(held, subject, seen) is { } found) return found;
        return null;
    }

    /// <summary>Reads the nodes an object holds, by reflection, to any depth, through the types of this repository's own libraries.</summary>
    private sealed class Collector(HashSet<VisualNode>? into)
    {
        private readonly HashSet<object> _seen = new(ReferenceEqualityComparer.Instance);

        /// <summary>Every node the members of <paramref name="owner"/> hold, and what they hold.</summary>
        public void Members(object owner)
        {
            _seen.Add(owner);
            foreach (var held in Held(owner)) Consider(held, 0);
        }

        private void Consider(object? value, int depth)
        {
            if (value is null || depth > 8) return;
            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum || value is string || value is Delegate || value is Type) return;
            if (!type.IsValueType && !_seen.Add(value)) return;
            if (value is VisualNode node)
            {
                into?.Add(node);
                foreach (var held in Held(node)) Consider(held, depth + 1);
                return;
            }
            if (value is IEnumerable items)
            {
                foreach (var item in items) Consider(item, depth + 1);
                return;
            }
            if (type.Assembly.GetName().Name?.StartsWith("eQuantic.", StringComparison.Ordinal) == true)
                foreach (var held in Held(value)) Consider(held, depth + 1);
        }

        /// <summary>The values of every field of an object, and of every property that answers without an argument.</summary>
        public IEnumerable<object?> Held(object owner)
        {
            for (var type = owner.GetType(); type is not null && type != typeof(object); type = type.BaseType)
            {
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    yield return field.GetValue(owner);
                foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
                {
                    if (property.GetIndexParameters().Length > 0 || property.GetMethod is null) continue;
                    object? value;
                    try { value = property.GetValue(owner); }
                    catch (Exception) { continue; }
                    yield return value;
                }
            }
        }
    }
}
