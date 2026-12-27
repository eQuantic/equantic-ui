using System.Text.Json;
using eQuantic.Samples;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;
using eQuantic.UI.Web;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The samples' brand (<see cref="BrandInks"/>, compiled into the dashboard and linked into the desktop sample) states a
/// Medium pair between its Standard and More ones (#2480), so the theme that carries it writes both pairs of each ink
/// and the browser revives the token Photon draws. The legs are written under the record's name, in the wire a Server
/// Action's result is written in.
/// </summary>
public class TheSamplesBrandCrossesWithItsMediumPairTests
{
    [Fact]
    public void TheThemesJson_CarriesTheMediumPairOfEachInk()
    {
        var theme = PhotonTheme.Instance.With(values: [new BrandInks()]);
        var brand = new BrandInks();

        using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(theme,
            record => JsonSerializer.Serialize(record, record.GetType(), EqJson.Options)));

        var written = json.RootElement.GetProperty("values").GetProperty(typeof(BrandInks).FullName!);
        foreach (var (name, token) in new[] { ("ink", brand.Ink), ("wash", brand.Wash) })
        {
            var ink = written.GetProperty(name);
            ink.EnumerateObject().Select(leg => leg.Name).Should().Equal(
                ["light", "dark", "moreLight", "moreDark", "mediumLight", "mediumDark"], $"the {name} states a pair at each level");
            ink.GetProperty("mediumLight").GetProperty("r").GetInt32().Should().Be(token.MediumLight.R);
            ink.GetProperty("mediumDark").GetProperty("b").GetInt32().Should().Be(token.MediumDark.B);
            ink.GetProperty("moreLight").GetProperty("r").GetInt32().Should().Be(token.MoreLight.R);
        }
    }
}
