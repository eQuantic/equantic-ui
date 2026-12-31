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
        var ladders = new List<(string Path, SizeLadder Ladder)>();
        foreach (var slot in typeof(IAppTheme).GetProperties().Where(property => property.PropertyType.Name.EndsWith("Theme", StringComparison.Ordinal)))
            Walk($"{name}.{slot.Name}", slot.GetValue(theme), ladders, depth: 0);

        ladders.Should().NotBeEmpty("a walk that reaches no ladder holds nothing");
        var partial = ladders
            .Where(found => Enum.GetValues<SizeVariant>().Any(size => found.Ladder.Of(size) is null)
                            && Enum.GetValues<SizeVariant>().Any(size => found.Ladder.Of(size) is not null))
            .Select(found => found.Path);

        partial.Should().BeEmpty("a ladder states every size or none");
    }

    private static void Walk(string path, object? value, List<(string, SizeLadder)> ladders, int depth)
    {
        if (value is null || depth > 4) return;
        if (value is SizeLadder ladder)
        {
            ladders.Add((path, ladder));
            return;
        }
        if (value.GetType().Assembly != typeof(IAppTheme).Assembly || value.GetType().IsEnum) return;
        foreach (var member in value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(property => property.GetIndexParameters().Length == 0 && property.PropertyType.IsClass))
            Walk($"{path}.{member.Name}", member.GetValue(value), ladders, depth + 1);
    }
}
