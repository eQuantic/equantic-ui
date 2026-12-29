using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The selection controls write no look of their own (#2998): each part's is its slot's, so none of the four reads a
/// colour of the theme or a variant's colours.
/// </summary>
public class SelectionControlsWriteNoLookTests
{
    [Theory]
    [InlineData("Checkbox")]
    [InlineData("RadioGroup")]
    [InlineData("Switch")]
    [InlineData("Slider")]
    public void TheComponent_ReadsNoColourOfTheTheme(string component)
    {
        // Every member of the theme that answers a colour, by its type, and the variant's colours by their method.
        var colours = typeof(IAppTheme).GetProperties()
            .Where(property => property.PropertyType == typeof(ColorToken))
            .Select(property => property.Name + @"\b")
            .Append(nameof(IAppTheme.Colors) + @"\(");
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root!.FullName, "Directory.Build.props"))) root = root.Parent;

        var source = File.ReadAllText(Path.Combine(root.FullName, "src", "eQuantic.UI.Components", component + ".cs"));

        Regex.Matches(source, $@"\b[Tt]heme\??\.({string.Join("|", colours)})").Select(match => match.Value)
            .Should().BeEmpty($"{component}.cs takes every colour from its slot");
    }
}
