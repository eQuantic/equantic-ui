using System.Runtime.CompilerServices;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What Tab does with an element (#2124): each case of <c>tab-stops.fixture.json</c>, which says what the browsers do, is
/// read the same way by the server's lowering, from the element it wrote and from the node that element renders to. The
/// runtime reads the same cases in <c>tab-stops.spec.ts</c>, and <c>tests/e2e/tests/tab-stops.spec.ts</c> asks the browser.
/// </summary>
public class ATabStopIsReadAsTheBrowserReadsItTests
{
    public static TheoryData<string> Names()
    {
        var names = new TheoryData<string>();
        foreach (var name in Cases().Keys) names.Add(name);
        return names;
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void AnElementIsAStop_WhereTheBrowserStops(string name)
    {
        var expected = Cases()[name];
        var element = Element(expected.GetProperty("tree"));
        var tab = expected.GetProperty("tab").GetBoolean();

        Focusables.Holds(element).Should().Be(tab, "that is what Tab does in the browser with the element");
        Focusables.Holds(element.Render()).Should().Be(tab, "and with what the element renders to");
    }

    private static Dictionary<string, JsonElement> Cases() =>
        JsonDocument.Parse(File.ReadAllText(FixturePath())).RootElement.GetProperty("cases").EnumerateArray()
            .ToDictionary(one => one.GetProperty("name").GetString()!);

    private static DynamicElement Element(JsonElement tree)
    {
        var element = new DynamicElement
        {
            TagName = tree.GetProperty("tag").GetString()!,
            CustomAttributes = tree.GetProperty("attributes").EnumerateObject()
                .ToDictionary(attribute => attribute.Name, attribute => attribute.Value.GetString()!),
        };
        if (tree.TryGetProperty("children", out var children))
            foreach (var child in children.EnumerateArray()) element.Children.Add(Element(child));
        return element;
    }

    private static string FixturePath([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "eQuantic.UI.Runtime", "src",
            "shared", "tab-stops.fixture.json"));
}
