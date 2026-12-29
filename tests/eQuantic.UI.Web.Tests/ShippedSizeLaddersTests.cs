using System.Reflection;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A shipped theme states a ladder for every size or for none (#2570): a rung left null is answered by the layer beneath,
/// which for a language's theme is another language's number at that one size.
/// <para>
/// A/B (<c>docs/PROVING.md</c>): a ladder of Material's left at four rungs, as <c>OneSize</c> was before the extra small,
/// fails naming it.
/// </para>
/// </summary>
public class ShippedSizeLaddersTests
{
    public static TheoryData<string> Themes() => new() { "Photon", "Material" };

    [Theory]
    [MemberData(nameof(Themes))]
    public void EverySizeLadderOfAShippedTheme_StatesEverySize(string name)
    {
        var theme = name == "Photon" ? (IAppTheme)PhotonTheme.Instance : MaterialTheme.Instance;
        var ladders = new List<(string Path, Func<SizeVariant, bool> States)>();
        foreach (var slot in typeof(IAppTheme).GetProperties().Where(property => property.PropertyType.Name.EndsWith("Theme", StringComparison.Ordinal)))
            Walk($"{name}.{slot.Name}", slot.GetValue(theme), ladders, depth: 0);

        // Photon states them for every control and Material for its buttons.
        var paths = ladders.Select(found => found.Path).ToList();
        paths.Should().Contain(path => path.EndsWith(".Controls.Height.Comfortable", StringComparison.Ordinal), "a walk that reaches no ladder of sizes holds nothing");
        paths.Should().Contain(path => path.EndsWith(".Controls.Gap", StringComparison.Ordinal), "nor does one that reaches no ladder of distances");
        var partial = ladders
            .Where(found => Enum.GetValues<SizeVariant>().Any(size => !found.States(size))
                            && Enum.GetValues<SizeVariant>().Any(size => found.States(size)))
            .Select(found => found.Path);

        partial.Should().BeEmpty("a ladder states every size or none");
    }

    private static void Walk(string path, object? value, List<(string, Func<SizeVariant, bool>)> ladders, int depth)
    {
        if (value is null || depth > 4) return;
        Func<SizeVariant, bool>? states = value switch
        {
            SizeLadder sizes => size => sizes.Of(size) is not null,
            SpaceLadder distances => size => distances.Of(size) is not null,
            _ => null,
        };
        if (states is not null)
        {
            ladders.Add((path, states));
            return;
        }
        if (value.GetType().Assembly != typeof(IAppTheme).Assembly || value.GetType().IsEnum) return;
        foreach (var member in value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(property => property.GetIndexParameters().Length == 0 && property.PropertyType.IsClass))
            Walk($"{path}.{member.Name}", member.GetValue(value), ladders, depth + 1);
    }
}
