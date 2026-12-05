using eQuantic.UI.Primitives;
// The SDK puts the factories in scope in every file of an app. Named here as well because Photon's tests compile this
// file outside the SDK (FocusNodeHostTests), the way they compile the dashboard's own gesture recognizer.
using static eQuantic.UI.Components.UI;

namespace eQuantic.Console;

/// <summary>
/// The keyboard focus moved from code (#1897): a search field wrapped in a <c>Focus</c> holding a
/// <see cref="FocusNode"/>, and under it a <c>FocusScope</c> of results, each wrapped in a <c>Focus</c> with a node of
/// its own. Enter in the field gives the first result the keyboard, the arrows walk the results through their nodes'
/// <c>NextFocus()</c> and <c>PreviousFocus()</c> and go on past the last one as Tab does, since the scope hands the walk
/// back to the page at its edge, and Escape gives the field the keyboard back. The line under the heading says what
/// holds the keyboard, told by each <c>Focus</c>'s <c>onFocusChange</c>.
/// <para>
/// One manager decides every move, written once in C#: the browser runs it transpiled and Photon runs this class
/// (<c>tests/e2e/tests/focus.spec.ts</c> on the web, <c>FocusNodeHostTests</c> on Photon, the same keys on both).
/// </para>
/// </summary>
[Page("/focus", Title = "Focus — eQuantic Console")]
public sealed class FocusScreen : StatefulComponent
{
    private static readonly string[] Cities = ["Lisbon", "Madrid", "Paris", "Rome", "Vienna"];

    /// <summary>The search field's node, held across every build like a controller.</summary>
    private readonly FocusNode _field = new();

    /// <summary>One node per city, at the city's index.</summary>
    private readonly FocusNode[] _results = [.. Cities.Select(_ => new FocusNode())];

    private string _query = "";

    /// <summary>What holds the keyboard, as the last <c>onFocusChange</c> told it, or null.</summary>
    private string? _holder;

    private string _chosen = "No city chosen yet.";

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var shown = Enumerable.Range(0, Cities.Length).Where(Matches).ToArray();

        VisualNode results = Column(gap: Space.S2, children: [.. shown.Select(Result)]);
        // Written with `new`: the `Shortcut` factory takes no `focusScoped` yet (#2074).
        results = new Shortcut(results, KeyChord.ArrowDown, () => Step(forward: true)) { FocusScoped = true };
        results = new Shortcut(results, KeyChord.ArrowUp, () => Step(forward: false)) { FocusScoped = true };
        results = new Shortcut(results, KeyChord.Escape, _field.RequestFocus) { FocusScoped = true };

        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = theme.Background,
            Padding = EdgeInsets.All(Space.S6),
        },
        Column(gap: Space.S4, children: [
            Text("Focus", TypeRole.Heading, theme.TextPrimary),
            Text("Search a city and press Enter: the first result takes the keyboard. The arrows walk the results "
                + "and on past the last one, and Escape goes back to the field.", TypeRole.BodyM, theme.TextSecondary),
            Group(Text(_holder is null ? "Nothing here has the keyboard." : $"The keyboard is on {_holder}.",
                TypeRole.BodyL, theme.TextPrimary), "Keyboard"),
            Focus(SearchField(_query, query => SetState(() => _query = query), "Search a city", onSubmit: OpenResults),
                focusNode: _field, onFocusChange: hasFocus => Heard("the search field", hasFocus)),
            Group(FocusScope(results, traversalEdgeBehavior: TraversalEdgeBehavior.ParentScope), "Results"),
            Focus(Button("Start over", Variant.Secondary, onPressed: StartOver),
                onFocusChange: hasFocus => Heard("Start over", hasFocus)),
            Group(Text(_chosen, TypeRole.BodyL, theme.TextPrimary), "Chosen"),
        ]));
    }

    private bool Matches(int city) => Cities[city].Contains(_query, StringComparison.OrdinalIgnoreCase);

    private VisualNode Result(int city) =>
        Focus(Button(Cities[city], Variant.Secondary, onPressed: () => SetState(() => _chosen = $"Chosen: {Cities[city]}")),
            focusNode: _results[city], onFocusChange: hasFocus => Heard(Cities[city], hasFocus));

    /// <summary>Enter in the field: the first city shown takes the keyboard, once the frame has drawn it.</summary>
    private void OpenResults()
    {
        for (var city = 0; city < Cities.Length; city++)
        {
            if (!Matches(city)) continue;
            _results[city].RequestFocus();
            return;
        }
    }

    /// <summary>An arrow inside the results: the result that has the keyboard hands it on, as Tab would.</summary>
    private void Step(bool forward)
    {
        foreach (var node in _results)
        {
            if (!node.HasPrimaryFocus) continue;
            if (forward) node.NextFocus();
            else node.PreviousFocus();
            return;
        }
    }

    private void StartOver() => SetState(() =>
    {
        _query = "";
        _chosen = "No city chosen yet.";
        _field.RequestFocus();
    });

    /// <summary>A <c>Focus</c> heard its node gain or lose the keyboard. Of two that change in one move, the one that
    /// lost it may be told after the one that gained it, so a loss clears only its own name.</summary>
    private void Heard(string holder, bool hasFocus) => SetState(() =>
    {
        if (hasFocus) _holder = holder;
        else if (_holder == holder) _holder = null;
    });
}
