using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Measurement;

/// <summary>The six gestures of the report, grouped by the page they run on.</summary>
public sealed class GestureCatalog
{
    public IReadOnlyList<GestureGroup> Groups { get; } =
    [
        new(Route.Items,
        [
            new("toggle", "toggle", []),
            new("filter typing", "filter", []),
            new("route change", "routeGrid", [], Restore: "routeHome"),
        ]),
        new(Route.Grid,
        [
            new("sort 1,000 rows", "sort", []),
            new("inline edit", "editSave", ["editOpen", "editType"]),
        ]),
        new(Route.Form,
        [
            new("form submit", "formSubmit", ["formMessage"], Setup: "formFill"),
        ]),
    ];
}
