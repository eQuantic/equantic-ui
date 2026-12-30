using System.Security.Cryptography;
using System.Text;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// THE CENSUS OF THE LOOKS A CATALOG WRITES (#2567). It draws every control in every cell under a probe theme and under
/// the same theme with every slot record moved, compares the two built trees node by node, and names every look that
/// does not move. It also asks the other direction: for each leaf member of each slot record, a theme that moves that
/// member alone is drawn against the probe theme over the components the record styles, and a member that changes no
/// built tree in any cell is named.
/// <para>
/// A moved theme is one per RANK: a leaf has several second values (a component may clamp one away), and a look is
/// unmoved only when no rank moved it. A value a component REFUSES (a size that is no size, a field with
/// no small size) is no verdict on any look: the census finds which leaf's value it was, by halving the set of leaves
/// moved at that rank until one is left, drops that value for that leaf, and draws the rank again. A cell no rank could
/// draw is <see cref="Unmeasured"/>, and the census's test fails on it, so a refusal never passes as "unmoved".
/// </para>
/// </summary>
internal sealed class LookCensus
{
    private readonly IReadOnlyList<Control> _controls;
    private readonly IReadOnlyList<ControlForm> _forms;
    private readonly IReadOnlyList<ThemeSlot> _slots;
    private readonly object[] _values;
    private readonly LookWalk _walk;
    private readonly ProbeTheme _probe;
    private readonly int _ranks;
    private readonly IReadOnlyList<Type> _choices;
    private readonly Dictionary<string, IReadOnlyList<object>> _candidates = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Leaf, int Index), string> _refused = [];
    private readonly HashSet<string> _stated = new(StringComparer.Ordinal);
    private readonly Dictionary<int, MovedTheme> _themes = [];

    /// <summary>The census of <paramref name="controls"/>, whose slots are <paramref name="slots"/>; a record the theme
    /// carries in its values is among both and handed in <paramref name="values"/>.</summary>
    public LookCensus(IEnumerable<Control> controls, IReadOnlyList<ThemeSlot> slots, params object[] values)
    {
        _controls = [.. controls];
        _forms = [.. _controls.SelectMany(control => ControlForm.Of(control, Dropped))];
        _slots = slots;
        _values = values;
        _probe = new ProbeTheme(values);
        _walk = new LookWalk(new LookReader(ProbeColors.Instance), _controls.Select(control => control.Type).ToHashSet());
        foreach (var slot in slots)
            foreach (var leaf in slot.Leaves)
            {
                var stated = leaf.Read(slot.StatedBy(_probe));
                if (stated is not null) _stated.Add(leaf.Path);
                _candidates[leaf.Path] = leaf.Candidates(stated);
            }
        _ranks = _candidates.Values.Select(candidates => candidates.Count).DefaultIfEmpty(1).Max();
        _choices = [.. slots.SelectMany(slot => slot.Leaves).Where(leaf => _stated.Contains(leaf.Path) && leaf.Type.IsEnum)
            .Select(leaf => leaf.Type).Distinct()];
    }

    /// <summary>The controls the census draws.</summary>
    public IReadOnlyList<Control> Controls => _controls;

    /// <summary>Every way the census draws them: plain, filled, and a switch flipped.</summary>
    public IReadOnlyList<ControlForm> Forms => _forms;

    /// <summary>The forms a control refused whole, with why.</summary>
    public List<string> Dropped { get; } = [];

    /// <summary>How many moved themes each look is asked against: the most second values any leaf has.</summary>
    public int Ranks => _ranks;

    /// <summary>The controls built in at least one cell under the probe theme.</summary>
    public HashSet<Type> Built { get; } = [];

    /// <summary>The controls whose built trees hold no look at all, in any form and cell: nothing a slot could move.</summary>
    public HashSet<Type> Silent { get; } = [];

    /// <summary>Each cell the probe theme could not draw, with why: the variant matrix's to say.</summary>
    public List<string> Undrawn { get; } = [];

    /// <summary>Each cell the probe theme drew and no moved theme could, with why: no verdict on its looks.</summary>
    public List<string> Unmeasured { get; } = [];

    /// <summary>The second values a component refused, as <c>Record.Member at index</c> and the refusal's first line.</summary>
    public IReadOnlyDictionary<(string Leaf, int Index), string> Refused => _refused;

    /// <summary>Slot members whose every second value a component refused: no verdict, so no "moves nothing".</summary>
    public List<string> UnmeasuredLeaves { get; } = [];

    /// <summary>
    /// What the census could not see, each with why: a form a control refused whole (its looks are not read, and a baseline line for
    /// one would read as no longer found), a cell no theme could draw, a slot member every value of which was refused, and a cell the
    /// probe theme could not draw that no line of the variant matrix's baseline (<paramref name="cannotExist"/>) says cannot exist.
    /// While any is listed the census is blind to something, and neither its test nor the regenerator may go on.
    /// </summary>
    public IReadOnlyList<string> Blind(IReadOnlyCollection<string> cannotExist) =>
    [
        .. Dropped.Select(line => $"a form refused whole: {line}"),
        .. Unmeasured.Select(line => $"no theme could draw: {line}"),
        .. UnmeasuredLeaves.Select(line => $"every second value refused: {line}"),
        .. Undrawn.Where(line => !cannotExist.Any(listed => listed.StartsWith($"{line[..line.IndexOf(" [", StringComparison.Ordinal)]} · ", StringComparison.Ordinal)))
            .Select(line => $"a cell the matrix does not list: {line}"),
    ];

    /// <summary>The probe theme the census draws with.</summary>
    public ProbeTheme Probe => _probe;

    /// <summary>The theme with every leaf of every slot at its <paramref name="rank"/>-th second value.</summary>
    public MovedTheme Moved(int rank) => At(rank, _ => true);

    private MovedTheme At(int rank, Func<SlotLeaf, bool> moves) =>
        // A record under which nothing moves is left as the theme states it: an empty one in its place would state a part.
        new(_slots.Select(slot => (slot, slot.Moved(slot.StatedBy(_probe),
            leaf => moves(leaf) && IndexAt(leaf, rank) is not null, (leaf, _) => Pick(leaf, rank)))), _values);

    /// <summary>The value a rank moves a leaf to: the rank-th of the second values not refused, the last when it has fewer.</summary>
    private object? Pick(SlotLeaf leaf, int rank)
    {
        var index = IndexAt(leaf, rank);
        return index is { } at ? _candidates[leaf.Path][at] : null;
    }

    /// <summary>The rank under 0 that moves, as rank 0 does, every leaf the theme states but those of the choice at
    /// <paramref name="held"/>.</summary>
    private static int Holding(int held) => -1 - held;

    private int? IndexAt(SlotLeaf leaf, int rank)
    {
        if (rank < 0)
        {
            if (leaf.Type == _choices[-1 - rank] || !_stated.Contains(leaf.Path)) return null;
            rank = 0;
        }
        var open = Enumerable.Range(0, _candidates[leaf.Path].Count).Where(index => !_refused.ContainsKey((leaf.Path, index))).ToList();
        return open.Count == 0 ? null : open[Math.Min(rank, open.Count - 1)];
    }

    private MovedTheme Theme(int rank) => _themes.TryGetValue(rank, out var held) ? held : _themes[rank] = Moved(rank);

    /// <summary>Every look no slot moves, as <c>Component  Node.Member  Value</c>.</summary>
    public SortedSet<string> Unmoved()
    {
        // Each look at its position in its cell, and whether any rank moved it.
        var looks = new Dictionary<string, (string Entry, bool Moved)>(StringComparer.Ordinal);
        var drawn = new HashSet<Type>();
        foreach (var form in _forms)
        {
            foreach (var cell in CellsOf(form))
            {
                if (!TryBuild(form, cell, _probe, out var probe, out var undrawn))
                {
                    Undrawn.Add($"{form.Label} · {cell}: {undrawn}");
                    continue;
                }
                Built.Add(form.Control.Type);
                // What the data decides is layout: a look that differs when only the data does is moved by nothing the theme holds.
                if (form.Twin is { } twin)
                {
                    if (TryBuild(twin, cell, _probe, out var other, out var refusedData))
                        foreach (var occurrence in _walk.Compare(probe!, other!).Where(occurrence => occurrence.Moved))
                            MarkMoved(looks, form, cell, occurrence);
                    else Unmeasured.Add($"{twin.Label} · {cell}: {refusedData!.Split('\n')[0]}");
                }
                var measured = false;
                for (var rank = 0; rank < _ranks; rank++)
                {
                    if (!TryMoved(form, cell, rank, out var moved)) continue;
                    measured = true;
                    foreach (var occurrence in _walk.Compare(probe!, moved!))
                    {
                        drawn.Add(form.Control.Type);
                        MarkMoved(looks, form, cell, occurrence);
                    }
                }
                // A choice between forms (a label above its field or inside it) changes the shape of what is drawn, and so does a
                // part the theme states nothing for, which a moved one then draws: a node of one shape has no partner in another.
                // One more moved theme for each kind of choice moves only what the theme states, all but that kind.
                for (var held = 0; held < _choices.Count; held++)
                    if (TryMoved(form, cell, Holding(held), out var shaped))
                        foreach (var occurrence in _walk.Compare(probe!, shaped!))
                            MarkMoved(looks, form, cell, occurrence);
                if (!measured) Unmeasured.Add($"{form.Label} · {cell}");
            }
        }
        Silent.UnionWith(Built.Where(type => !drawn.Contains(type)));
        return new SortedSet<string>(looks.Values.Where(look => !look.Moved).Select(look => look.Entry), StringComparer.Ordinal);
    }

    private static void MarkMoved(Dictionary<string, (string Entry, bool Moved)> looks, ControlForm form, Cell cell, LookOccurrence occurrence)
    {
        var key = $"{form.Label}|{cell}|{occurrence.Key}";
        looks[key] = looks.TryGetValue(key, out var held)
            ? (held.Entry, held.Moved || occurrence.Moved)
            : (occurrence.Entry, occurrence.Moved);
    }

    /// <summary>The cell under the theme moved at <paramref name="rank"/>; when a component refuses it, the value it refused is
    /// found and dropped, and the rank is drawn again.</summary>
    private bool TryMoved(ControlForm form, Cell cell, int rank, out BuiltTree? tree)
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            if (TryBuild(form, cell, Theme(rank), out tree, out var why)) return true;
            if (!Learn(form, cell, rank, why!)) return false;
        }
        tree = null;
        return false;
    }

    /// <summary>Halves the leaves moved at a rank until the one whose value the cell refuses is left, and refuses that value.</summary>
    private bool Learn(ControlForm form, Cell cell, int rank, string why)
    {
        var set = _slots.SelectMany(slot => slot.Leaves).Where(leaf => IndexAt(leaf, rank) is not null).ToList();
        while (set.Count > 1)
        {
            var first = set.Take(set.Count / 2).ToList();
            var second = set.Skip(set.Count / 2).ToList();
            bool Fails(List<SlotLeaf> half) =>
                !TryBuild(form, cell, At(rank, half.Contains), out _, out _);
            if (Fails(first)) set = first;
            else if (Fails(second)) set = second;
            else return false;
        }
        if (set.Count == 0) return false;
        var culprit = set[0];
        // The one leaf alone must fail too, or the failure is an interaction between values this census cannot name.
        if (!TryBuild(form, cell, At(rank, leaf => leaf == culprit), out _, out var alone)) why = alone!;
        else return false;
        _refused[(culprit.Path, IndexAt(culprit, rank)!.Value)] = why.Split('\n')[0];
        _themes.Clear();
        return true;
    }

    /// <summary>The cells a form is drawn in: every one, or for a switch the first the form draws in.</summary>
    private IEnumerable<Cell> CellsOf(ControlForm form)
    {
        var cells = ControlMatrix.CellsOf(form.Control);
        return form.FirstCellOnly ? cells.Where(cell => TryBuild(form, cell, _probe, out _, out _)).Take(1) : cells;
    }

    private static bool TryBuild(ControlForm form, Cell cell, IAppTheme theme, out BuiltTree? tree, out string? why)
    {
        try
        {
            tree = BuiltTree.Of(ControlMatrix.InTheCulture(() => form.Build(cell)), form.Control.Type, theme, cell.Density);
            why = null;
            return true;
        }
        catch (Exception thrown)
        {
            var inner = thrown is System.Reflection.TargetInvocationException { InnerException: { } cause } ? cause : thrown;
            tree = null;
            why = $"{inner.GetType().Name}: {inner.Message}";
            return false;
        }
    }

    /// <summary>The components a slot record styles: those whose <c>Style</c> is the record, and for the control ladder every
    /// control that has a size.</summary>
    public IEnumerable<Control> StyledBy(ThemeSlot slot) => _controls.Where(control => slot.Record == typeof(ControlsTheme)
        ? control.Size is not null
        : control.Type.GetProperty("Style")?.PropertyType == slot.Record);

    /// <summary>Every leaf member of every slot that changes no built tree of a component its record styles, in any form and
    /// cell at any of its second values, as the slot and <c>Record.Member</c>.</summary>
    public IReadOnlyList<(ThemeSlot Slot, string Leaf)> MovesNothing()
    {
        var dead = new List<(ThemeSlot, string)>();
        var drawn = new Dictionary<string, List<DrawnCell>>(StringComparer.Ordinal);
        List<DrawnCell> Drawn(ControlForm form)
        {
            if (drawn.TryGetValue(form.Label, out var held)) return held;
            return drawn[form.Label] = [.. CellsOf(form).Select(cell => new DrawnCell(form, cell, Fingerprint(form, cell, _probe, out _) ?? ""))
                .Where(cell => cell.Print.Length > 0)];
        }
        foreach (var slot in _slots)
        {
            var styled = StyledBy(slot).Select(control => control.Type).ToHashSet();
            // A record no component names as its style (the control ladder's is every sized control, the spreadsheet's and the
            // sortable's are read from the theme) is asked of every component there is: "moves nothing" must be true of all of them.
            var forms = styled.Count == 0 ? _forms : _forms.Where(form => styled.Contains(form.Control.Type));
            dead.AddRange(DeadOf(slot, [.. forms.SelectMany(Drawn)]).Select(leaf => (slot, leaf.Path)));
        }
        return dead;
    }

    /// <summary>A cell of a form, and the print of what the probe theme draws in it.</summary>
    private sealed record DrawnCell(ControlForm Form, Cell Cell, string Print)
    {
        public string Print { get; set; } = Print;
    }

    /// <summary>
    /// Whether the member that made <paramref name="moved"/> draw <paramref name="print"/> is what changed the cell. A form that
    /// draws the day (a calendar rings today's) is drawn otherwise once midnight passes, whatever the theme says, so the probe
    /// theme draws it again first, and the cell keeps that print from then on.
    /// </summary>
    private bool Moves(DrawnCell at, MovedTheme moved, string print)
    {
        if (print == at.Print) return false;
        var again = Fingerprint(at.Form, at.Cell, _probe, out _) ?? "";
        if (again == at.Print) return true;
        at.Print = again;
        return Fingerprint(at.Form, at.Cell, moved, out _) != again;
    }

    /// <summary>
    /// The leaves of a slot no second value of which changes any of <paramref name="cells"/>, one every value of which was refused
    /// left out: a refusal is no verdict, so it is listed as unmeasured, and never as dead.
    /// <para>
    /// A cell is asked about every leaf still open AT ONCE, and a group that changes it is halved until each leaf that does is alone,
    /// which is then asked no more. So a cell costs one tree where nothing new reaches it, and not one for each leaf: the fields' slot has
    /// sixteen thousand (#815). Two leaves moved together can undo each other, so the ones left are asked again in groups that part
    /// every two of them: for each bit of a leaf's place, the leaves that have it, and then the ones that do not.
    /// </para>
    /// </summary>
    private IReadOnlyList<SlotLeaf> DeadOf(ThemeSlot slot, IReadOnlyList<DrawnCell> cells)
    {
        var stated = slot.StatedBy(_probe);
        var open = slot.Leaves.ToHashSet();
        var refused = new HashSet<(SlotLeaf Leaf, int Index)>();
        var ranks = slot.Leaves.Select(leaf => _candidates[leaf.Path].Count).DefaultIfEmpty(0).Max();

        MovedTheme With(IEnumerable<SlotLeaf> group, int index) =>
            new([(slot, slot.Moved(stated, group.ToHashSet().Contains, (leaf, _) => _candidates[leaf.Path][index]))], _values);

        void Halve(IReadOnlyList<SlotLeaf> group, int index, DrawnCell at)
        {
            foreach (var half in new[] { group.Take(group.Count / 2).ToList(), group.Skip(group.Count / 2).ToList() })
            {
                if (half.Count == 0) continue;
                var moved = With(half, index);
                var print = Fingerprint(at.Form, at.Cell, moved, out _);
                if (print == at.Print) continue;
                if (half.Count > 1) Halve(half, index, at);
                else if (print is null) refused.Add((half[0], index));
                else if (Moves(at, moved, print)) open.Remove(half[0]);
            }
        }

        void Ask(IEnumerable<SlotLeaf> asked, int index)
        {
            bool Asked(SlotLeaf leaf) => open.Contains(leaf) && index < _candidates[leaf.Path].Count && !refused.Contains((leaf, index));
            var group = asked.Where(Asked).ToList();
            MovedTheme? moved = null;
            foreach (var at in cells)
            {
                if (group.Count == 0) return;
                if (Fingerprint(at.Form, at.Cell, moved ??= With(group, index), out _) == at.Print) continue;
                // A group of one is halved into itself and nothing.
                Halve(group, index, at);
                if (group.RemoveAll(leaf => !Asked(leaf)) > 0) moved = null;
            }
        }

        for (var index = 0; index < ranks; index++) Ask(slot.Leaves, index);
        var left = slot.Leaves.Where(open.Contains).ToList();
        for (var bit = 1; bit == 1 || bit < left.Count; bit <<= 1)
            foreach (var side in new[] { 0, bit })
                for (var index = 0; index < ranks; index++)
                    Ask(left.Where((_, place) => (place & bit) == side), index);

        // A value one cell refuses may change another, and is asked alone: it would refuse the group it is in.
        foreach (var (leaf, index) in refused.ToList())
        {
            var moved = With([leaf], index);
            if (open.Contains(leaf) && cells.Any(at => Fingerprint(at.Form, at.Cell, moved, out _) is { } print && Moves(at, moved, print))) open.Remove(leaf);
        }

        var dead = new List<SlotLeaf>();
        foreach (var leaf in slot.Leaves.Where(open.Contains))
        {
            var values = _candidates[leaf.Path].Count;
            if (Enumerable.Range(0, values).Any(index => !refused.Contains((leaf, index)))) dead.Add(leaf);
            else UnmeasuredLeaves.Add($"{leaf.Path}: every one of its {values} second values was refused by a component it styles");
        }
        return dead;
    }

    private static string? Fingerprint(ControlForm form, Cell cell, IAppTheme theme, out string? why)
    {
        if (!TryBuild(form, cell, theme, out var tree, out why)) return null;
        var text = new StringBuilder();
        var reader = new LookReader(ProbeColors.Instance, ReadScope.Everything);
        void Visit(Element at, string position)
        {
            foreach (var look in reader.Read(at.Configuration)) text.Append(position).Append(' ').Append(look.Path).Append('=').Append(look.Value).Append('\n');
            for (var slot = 0; at.ChildAt(slot) is { } child; slot++) Visit(child, $"{position}.{slot}");
        }
        Visit(tree!.Root, "");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }
}
