using System.Text.Json;
using eQuantic.UI.Design;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The theme the preview renders under is the JSON a served page is handed (#2464): Material's baseline carries
/// its colour roles as a record of its values, and the preview writes that record as the server writes it, so a
/// component that reads a role in the preview revives what a served page would. Written with no writer, the
/// theme could not be written at all.
/// </summary>
public sealed class ThemeTests
{
    [Fact]
    public void ThePreviewsTheme_CarriesMaterialsRoles_AsTheServerWritesThem()
    {
        using var theme = JsonDocument.Parse(new DesignSession().Theme());

        var roles = theme.RootElement.GetProperty("values").GetProperty(typeof(MaterialColorRoles).FullName!);

        roles.GetRawText().Should().Be(JsonSerializer.Serialize(
            MaterialTheme.Instance.Value<MaterialColorRoles>(), EqJson.Options),
            "the record is written by the wire a Server Action's result uses, the one the served page uses");
    }
}
