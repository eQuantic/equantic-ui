using System.Reflection;
using System.Text.Json;
using eQuantic.UI.Primitives;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A theme's own values on a served page (#2464): a page reads a record the app's theme carries while the server
/// renders it, and the record crosses to the browser in the theme's data, under its type's full name and in the wire a
/// Server Action's result is written in. A string a record holds cannot end the script the data is read as.
/// </summary>
public class ThemeValuesShellTests
{
    /// <summary>A record of an app's own, with text that would close a script element written raw.</summary>
    public sealed record Notes
    {
        public string Motto { get; init; } = "</script><script>alert(1)</script>";

        public ColorToken Ink { get; init; } = new ColorToken(Color.FromRgb(0x1B, 0x5E, 0x4B))
            .WithMore(Color.FromRgb(0x0B, 0x3A, 0x2E), Color.FromRgb(0x0B, 0x3A, 0x2E));
    }

    [Page("/theme-values")]
    public sealed class NotesPage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Text($"motto:{context.Theme.Value<Notes>().Motto.Length}", TypeRole.BodyM);
    }

    private const string Prefix = "window.__EQ_THEME__ = ";

    [Fact]
    public async Task ARecordOfTheTheme_IsReadOnTheServer_AndCrossesInTheThemesData()
    {
        var notes = new Notes();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(Assembly.GetExecutingAssembly())
            .UseTheme(Material.MaterialTheme.Instance.With(values: [notes])));
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        var client = app.GetTestClient();

        var page = await client.GetStringAsync("/theme-values");
        var data = await client.GetStringAsync(ShellSheet.ThemeDataUrl(page)
            ?? throw new InvalidOperationException("a theme the runtime does not carry crosses as data"));

        page.Should().Contain($"motto:{notes.Motto.Length}", "the page read the record while the server rendered it");
        data.Should().StartWith(Prefix).And.EndWith(";\n");
        data.Should().NotContain("</script>", "a string of a record cannot close the script it is read in");
        using var json = JsonDocument.Parse(data[Prefix.Length..^2]);
        var written = json.RootElement.GetProperty("values").GetProperty(typeof(Notes).FullName!);
        written.GetProperty("motto").GetString().Should().Be(notes.Motto, "escaped, the text is still the record's");
        written.GetProperty("ink").EnumerateObject().Select(leg => leg.Name).Should().Equal(
            ["light", "dark", "moreLight", "moreDark"], "a token that steps up at More crosses with its More legs");
    }

    /// <summary>A token that does not step up at More crosses with its two legs only: the browser reads a More leg's
    /// presence as the token switching at More, and would write a contrast switch the server did not.</summary>
    [Fact]
    public void AToken_CrossesWithItsMoreLegs_OnlyWhereItStepsUp()
    {
        var plain = new ColorToken(Color.FromRgb(1, 2, 3), Color.FromRgb(4, 5, 6));
        var stepped = plain.WithMore(Color.FromRgb(7, 8, 9), Color.FromRgb(4, 5, 6));

        JsonSerializer.Serialize(plain, Json.EqJson.Options).Should().Be(
            "{\"light\":{\"r\":1,\"g\":2,\"b\":3,\"a\":255},\"dark\":{\"r\":4,\"g\":5,\"b\":6,\"a\":255}}");
        var written = JsonSerializer.Serialize(stepped, Json.EqJson.Options);
        written.Should().Contain("\"moreLight\":{\"r\":7,\"g\":8,\"b\":9,\"a\":255}").And.Contain("\"moreDark\":{\"r\":4,");
        JsonSerializer.Deserialize<ColorToken>(written, Json.EqJson.Options).Should().Be(stepped,
            "read back, the More legs are kept, where the record's constructor dropped them");
        JsonSerializer.Deserialize<ColorToken>(
                "{\"light\":{\"r\":1,\"g\":2,\"b\":3,\"a\":255},\"dark\":{\"r\":4,\"g\":5,\"b\":6,\"a\":255},\"differsAtMore\":false}",
                Json.EqJson.Options)
            .Should().Be(plain, "a member that is no leg is skipped");
    }
}
