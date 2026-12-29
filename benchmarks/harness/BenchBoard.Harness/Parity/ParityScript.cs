using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Parity;

/// <summary>
/// The gestures the three apps must answer alike. Each segment starts on a freshly loaded route, after its
/// first working click (so the page is interactive, and that click's effect is the same one everywhere),
/// and every step reads the DOM by id once it has settled.
/// </summary>
public sealed class ParityScript
{
    private static ParityStep Loaded() => new("loaded", _ => Task.CompletedTask);

    public IReadOnlyList<ParitySegment> Segments { get; init; } =
    [
        new("items", Route.Items,
        [
            Loaded(),
            new("toggle item 5", page => page.ClickAsync("item-5-toggle")),
            new("toggle item 5 again", page => page.ClickAsync("item-5-toggle")),
            new("filter 'item 00'", page => page.FillAsync("filter", "item 00")),
            new("filter 'ALDER'", page => page.FillAsync("filter", "ALDER")),
            new("filter cleared", page => page.FillAsync("filter", "")),
            new("sort ascending", page => page.ClickAsync("sort")),
            new("sort descending", page => page.ClickAsync("sort")),
            new("add item", page => page.ClickAsync("add")),
            new("add item again", page => page.ClickAsync("add")),
            new("filter 'added'", page => page.FillAsync("filter", "added")),
            new("toggle an added item", page => page.ClickAsync("item-101-toggle")),
        ]),
        new("grid", Route.Grid,
        [
            Loaded(),
            new("sort by qty descending", page => page.ClickAsync("sort-qty")),
            new("sort by name", page => page.ClickAsync("sort-name")),
            new("sort by name descending", page => page.ClickAsync("sort-name")),
            new("sort by total", page => page.ClickAsync("sort-total")),
            new("select row 3", page => page.ClickAsync("select-3")),
            new("select row 7", page => page.ClickAsync("select-7")),
            new("unselect row 3", page => page.ClickAsync("select-3")),
            new("open the quantity of row 2", page => page.ClickAsync("cell-2-qty")),
            new("type a number that is not one", page => page.FillAsync("edit-input", "abc")),
            new("save it", page => page.ClickAsync("edit-save")),
            new("type 17", page => page.FillAsync("edit-input", "17")),
            new("save 17", page => page.ClickAsync("edit-save")),
            new("sort by total again", page => page.ClickAsync("sort-total")),
        ]),
        new("form", Route.Form,
        [
            Loaded(),
            new("submit empty again", page => page.ClickAsync("submit")),
            new("name and a bad email", async page =>
            {
                await page.FillAsync("f-name", "A");
                await page.FillAsync("f-email", "not an email");
                await page.ClickAsync("submit");
            }),
            new("a valid entry without the terms", async page =>
            {
                await page.FillAsync("f-name", "Ada Lovelace");
                await page.FillAsync("f-email", "ada@example.com");
                await page.FillAsync("f-age", "36");
                await page.FillAsync("f-city", "London");
                await page.FillAsync("f-country", "United Kingdom");
                await page.FillAsync("f-company", "Analytical Engines");
                await page.FillAsync("f-message", "A message that is long enough");
                await page.ClickAsync("submit");
            }),
            new("accept the terms and submit", async page =>
            {
                await page.ClickAsync("f-terms");
                await page.ClickAsync("submit");
            }),
        ]),
        new("navigation", Route.Items,
        [
            Loaded(),
            new("go to the grid", page => page.ClickAsync("nav-grid")),
            new("go to the form", page => page.ClickAsync("nav-form")),
            new("go back to the list", page => page.ClickAsync("nav-home")),
        ]),
    ];
}
