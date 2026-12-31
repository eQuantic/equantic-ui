using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Which nameable each <see cref="LabelPart"/> and <see cref="DescriptionPart"/> of a frame reaches, and the words each
/// nameable is named and described by (#1916; the web's twins: <c>NamingParts</c> and <c>naming-parts.ts</c>, whose
/// summary says why the rule is what it is).
///
/// <para>
/// The same rule, over the laid-out tree instead of the lowering: a part reaches the first ancestor that IS a nameable,
/// or that HOLDS a nameable control no nearer part already reached. The pass keeps the parts that reached nothing yet
/// and the nameable controls it met, in reading order, and each node takes a mark of both before its children: what lies
/// past the mark after them is its subtree's. A node holding two candidate controls refuses, in the web's words.
/// </para>
///
/// <para>
/// Photon lays each layer out under a root of its own, so the frame's pass reads the page, then each layer the page did
/// not read in place: a modal, open overlay's root is the dialog it names (<see cref="SemanticsVisitor.AnnounceOverlay"/>),
/// and an anchored panel is read where its anchor stands, its <see cref="Positioned"/> part the dialog when the panel is
/// one, as the semantics walk reads both. Any other layer is a boundary: a part inside it names nothing.
/// </para>
/// </summary>
internal sealed class NamedByParts
{
    private readonly Dictionary<LayoutNode, Names> _named = new(ReferenceEqualityComparer.Instance);
    private readonly List<Pending> _pending = [];
    private readonly List<Candidate> _controls = [];
    private readonly IReadOnlyDictionary<Element, LayoutNode> _panels;

    private NamedByParts(IReadOnlyDictionary<Element, LayoutNode> panels) => _panels = panels;

    /// <summary>The parts of <paramref name="frame"/>, settled: the page, then each layer it did not read in place.</summary>
    internal static NamedByParts Of(RealizeResult frame, IReadOnlyDictionary<Element, LayoutNode> panels)
    {
        var parts = new NamedByParts(panels);
        var readInPlace = new HashSet<LayoutNode>(panels.Values, ReferenceEqualityComparer.Instance);
        parts.Walk(frame.Root);
        for (var i = 0; i < frame.OverlayRoots.Count; i++)
        {
            var root = frame.OverlayRoots[i];
            if (readInPlace.Contains(root)) continue;
            var mark = parts.Begin();
            parts.Walk(root);
            if (i < frame.OverlayLayers.Count && frame.OverlayLayers[i] is { Modal: true, Open: true })
                parts.Container(mark, root);
            else
                parts.Boundary(mark);
        }
        return parts;
    }

    /// <summary>What the parts that reach <paramref name="nameable"/> say, joined in reading order, or null when no part
    /// reaches it or they say nothing: the nameable is then named by its own string, as the browser falls through an
    /// empty <c>aria-labelledby</c> to <c>aria-label</c>.</summary>
    internal string? LabelOf(LayoutNode nameable) =>
        _named.TryGetValue(nameable, out var names) ? Joined(names.Labels) : null;

    /// <summary>The parts that name <paramref name="nameable"/>, in reading order, each with what it says.</summary>
    internal IReadOnlyList<Said> LabelsOf(LayoutNode nameable) =>
        _named.TryGetValue(nameable, out var names) ? names.Labels : [];

    /// <summary>The parts that describe <paramref name="nameable"/>, in reading order, each with what it says.</summary>
    internal IReadOnlyList<Said> DescriptionsOf(LayoutNode nameable) =>
        _named.TryGetValue(nameable, out var names) ? names.Descriptions : [];

    /// <summary>What the parts that describe <paramref name="nameable"/> say, joined in reading order, or null.</summary>
    internal string? DescriptionOf(LayoutNode nameable) =>
        _named.TryGetValue(nameable, out var names) ? Joined(names.Descriptions) : null;

    private static string? Joined(IEnumerable<Said> parts) =>
        string.Join(" ", parts.Select(said => said.Words)) is { Length: > 0 } joined ? joined : null;

    /// <summary>Whether <paramref name="part"/> stands inside <paramref name="around"/>.</summary>
    internal static bool Holds(LayoutNode around, LayoutNode part)
    {
        foreach (var child in around)
            if (ReferenceEquals(child, part) || Holds(child, part)) return true;
        return false;
    }

    private void Walk(LayoutNode node)
    {
        var mark = Begin();
        if (node.Source is Anchored anchored && node.Element is { } at && _panels.TryGetValue(at, out var layer))
        {
            foreach (var anchor in node) Walk(anchor);
            // The panel's layer is a scope of its own, as on the web: a dialog panel takes the parts inside it, and any
            // other panel drops them.
            foreach (var part in layer)
            {
                var inPanel = Begin();
                Walk(part);
                if (anchored.PanelRole == AnchorPanelRole.Dialog && part.Source is Positioned) Container(inPanel, part);
                else Boundary(inPanel);
            }
        }
        else
        {
            foreach (var child in node) Walk(child);
        }
        Settle(node, mark);
    }

    /// <summary>What <paramref name="node"/> is to the parts laid out under it, in the web's terms (<c>Settle</c>).</summary>
    private void Settle(LayoutNode node, Mark mark)
    {
        switch (node.Source)
        {
            case LabelPart part:
                Part(mark, describes: false, node, part.NamesContainer);
                break;
            case DescriptionPart:
                Part(mark, describes: true, node, containerOnly: false);
                break;
            case Group or LiveRegion:
                Container(mark, node);
                break;
            case Overlay:
                // The page keeps an overlay's place, and its layer is read under a root of its own (Of).
                Boundary(mark);
                break;
            case TextEntry entry:
                Control(mark, node, named: entry.Label is { Length: > 0 });
                break;
            case Pressable { Role: PressableRole.Checkbox or PressableRole.Radio or PressableRole.Switch } pressable:
                Control(mark, node, named: pressable.Label is { Length: > 0 });
                break;
            case Adjustable { Role: AdjustableRole.Radiogroup } group:
                // A radio group is named as a field is, by the one part beside it, its heading (web twin: Settle, #1607).
                Control(mark, node, named: group.Label is { Length: > 0 });
                break;
            // A combobox: the trigger a listbox hangs from, announced on its own laid-out node (web twin, #2061).
            case Anchored { PanelRole: AnchorPanelRole.Listbox, Anchor: Pressable trigger }
                when node.Children.FirstOrDefault(child => ReferenceEquals(child.Source, trigger)) is { } laidTrigger:
                Control(mark, laidTrigger, named: trigger.Label is { Length: > 0 });
                break;
            default:
                Other(mark, node.Source.NodeKind);
                break;
        }
    }

    private readonly record struct Mark(int Parts, int Controls);

    private Mark Begin() => new(_pending.Count, _controls.Count);

    /// <summary>A part, read as the words it holds: a part inside it is already among them, so it waits no more
    /// (web twin: <c>NamingParts.Part</c>). A part that <paramref name="containerOnly"/>
    /// (<see cref="LabelPart.NamesContainer"/>) is born naming only a container.</summary>
    private void Part(Mark at, bool describes, LayoutNode part, bool containerOnly)
    {
        _pending.RemoveRange(at.Parts, _pending.Count - at.Parts);
        _controls.RemoveRange(at.Controls, _controls.Count - at.Controls);
        _pending.Add(new Pending(describes, new Said(part, SemanticsVisitor.TextWithin(part))) { ContainerOnly = containerOnly });
    }

    private void Container(Mark at, LayoutNode target)
    {
        Reach(at, target);
        _controls.RemoveRange(at.Controls, _controls.Count - at.Controls);
    }

    /// <summary>A nameable control, claimed when a part inside it reached it, and against the naming parts alone when it
    /// carries a label of its own (web twin: <c>NamingParts.Control</c>, #1609).</summary>
    private void Control(Mark at, LayoutNode target, bool named)
    {
        var claimed = _pending.Count > at.Parts;
        Reach(at, target);
        _controls.RemoveRange(at.Controls, _controls.Count - at.Controls);
        _controls.Add(new Candidate(target) { Claimed = claimed, Named = named });
    }

    private void Boundary(Mark at)
    {
        _pending.RemoveRange(at.Parts, _pending.Count - at.Parts);
        _controls.RemoveRange(at.Controls, _controls.Count - at.Controls);
    }

    private void Other(Mark at, string kind)
    {
        if (_pending.Count == at.Parts) return;
        Candidate? only = null;
        var count = 0;
        for (var i = at.Controls; i < _controls.Count; i++)
        {
            if (_controls[i].Claimed || _controls[i].Named) continue;
            only ??= _controls[i];
            count++;
        }
        // Only a part that may still name a control reaches one, or is refused for two.
        Pending? seeking = null;
        for (var i = at.Parts; i < _pending.Count && seeking is null; i++)
            if (!_pending[i].ContainerOnly) seeking = _pending[i];
        if (count > 1 && seeking is not null)
            throw new InvalidOperationException(Refusal(seeking.Describes, kind, count));
        if (count == 1 && seeking is not null)
        {
            Reach(at, only!.Target, byCandidate: true);
            only.Claimed = true;
        }
        // A control that names itself, the node's one control, is described by the description parts beside it
        // (web twin: NamingParts.Other).
        else if (count == 0 && _controls.Count - at.Controls == 1 && _controls[at.Controls] is { Claimed: false, Named: true } named
                 && Describing(at))
        {
            Reach(at, named.Target, byCandidate: true, describesOnly: true);
            named.Claimed = true;
        }
        // A node holding a control, claimed or not, leaves what still waits to a container alone: the controls beside
        // those parts named themselves, and a control in another branch further up is not theirs.
        if (_controls.Count > at.Controls)
            for (var i = at.Parts; i < _pending.Count; i++) _pending[i].ContainerOnly = true;
    }

    /// <summary>The web's words for two candidates (<c>NamingParts.Refusal</c>, <c>refusal</c>), so a developer meets
    /// one sentence on every target.</summary>
    internal static string Refusal(bool describes, string kind, int count) =>
        $"A {(describes ? "DescriptionPart" : "LabelPart")} reaches a {kind} holding {count} controls it could "
        + $"{(describes ? "describe" : "name")}, and it {(describes ? "describes" : "names")} none of them: give each "
        + "field its own Column or Group, with its label and its control inside (#1916).";

    private bool Describing(Mark at)
    {
        for (var i = at.Parts; i < _pending.Count; i++)
            if (_pending[i] is { Describes: true, ContainerOnly: false }) return true;
        return false;
    }

    private void Reach(Mark at, LayoutNode target, bool byCandidate = false, bool describesOnly = false)
    {
        if (_pending.Count == at.Parts) return;
        if (!_named.TryGetValue(target, out var names)) _named[target] = names = new Names();
        var kept = new List<Pending>();
        for (var i = at.Parts; i < _pending.Count; i++)
        {
            var part = _pending[i];
            if (byCandidate && (part.ContainerOnly || (describesOnly && !part.Describes)))
            {
                kept.Add(part);
                continue;
            }
            // A part of spaces says nothing, as the browser gathers no text from it.
            if (string.IsNullOrWhiteSpace(part.Said.Words)) continue;
            (part.Describes ? names.Descriptions : names.Labels).Add(part.Said);
        }
        _pending.RemoveRange(at.Parts, _pending.Count - at.Parts);
        _pending.AddRange(kept);
    }

    /// <summary>A part and the words it says, or words an inner merge joined, which no part says alone
    /// (<see cref="MergedParts"/>).</summary>
    internal readonly record struct Said(LayoutNode? Part, string Words);

    private sealed record Pending(bool Describes, Said Said)
    {
        public bool ContainerOnly { get; set; }
    }

    private sealed class Candidate(LayoutNode target)
    {
        public LayoutNode Target { get; } = target;

        public bool Claimed { get; set; }

        public bool Named { get; init; }
    }

    private sealed class Names
    {
        public List<Said> Labels { get; } = [];

        public List<Said> Descriptions { get; } = [];
    }
}
