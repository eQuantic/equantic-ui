using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A table's selection column draws checkboxes with no words beside them, so each is named for what it does, on every
/// target (#2432): the header's selects every row, and a row's selects that row, by its place among the rows. axe found
/// all six nameless on the dashboard's <c>/</c> (<c>button-name</c>, critical), and a reader heard "checkbox, not
/// checked".
/// </summary>
public class ATablesSelectionCheckboxesAreNamedTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static readonly DataColumn[] Columns = [new("Name", GridTrack.Flex()), new("Size", GridTrack.Fixed(120))];

    private static VisualNode Table() => new DataTable(Columns,
    [
        new DataRow("a", [new Text("alpha"), new Text("1")]),
        new DataRow("b", [new Text("beta"), new Text("2")]),
    ])
    {
        Selection = ["b"],
        OnToggleRow = _ => { },
        OnToggleAll = () => { },
    };

    private static T InEnglish<T>(Func<T> read)
    {
        var (culture, ui) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        try
        {
            return read();
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, ui);
        }
    }

    private static IReadOnlyList<string> Web() => InEnglish(() =>
    {
        using var tester = new ComponentTester(Theme, CultureInfo.GetCultureInfo("en"));
        tester.Pump(Table());
        return (IReadOnlyList<string>)[.. tester.Semantics.Where(stop => stop.Role == SemanticRole.Checkbox).Select(stop => stop.Name)];
    });

    private static IReadOnlyList<string> Photon() => InEnglish(() =>
    {
        var host = new PhotonHost(Table(), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return (IReadOnlyList<string>)[.. host.Semantics().Where(stop => stop.Role == SemanticRole.Checkbox).Select(stop => stop.Label)];
    });

    [Fact]
    public void EveryCheckboxOfTheSelectionColumn_IsNamedForWhatItSelects_OnTheWeb()
    {
        Web().Should().Equal(["Select all rows", "Select row 1", "Select row 2"]);
    }

    [Fact]
    public void EveryCheckboxOfTheSelectionColumn_IsNamedForWhatItSelects_OnPhoton()
    {
        Photon().Should().Equal(["Select all rows", "Select row 1", "Select row 2"]);
    }

    [Fact]
    public void TheNameIsTheCulturesOwn()
    {
        var (culture, ui) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("pt-BR");
        try
        {
            var host = new PhotonHost(Table(), Theme, TestSettings.Light, 800, 600);
            host.RenderFrame(new DisplayListBuilder());
            host.Semantics().Where(stop => stop.Role == SemanticRole.Checkbox).Select(stop => stop.Label)
                .Should().Equal(["Selecionar todas as linhas", "Selecionar a linha 1", "Selecionar a linha 2"]);
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, ui);
        }
    }

    [Fact]
    public void ANamedCheckbox_IsNamedSo_WhereverItIsDrawn()
    {
        static VisualNode Box() => new Checkbox(false, () => { }) { Label = "Accept the terms" };

        using var tester = new ComponentTester(Theme);
        tester.Pump(Box());
        tester.Semantics.Where(stop => stop.Role == SemanticRole.Checkbox).Select(stop => stop.Name)
            .Should().Equal(["Accept the terms"]);

        var host = new PhotonHost(Box(), Theme, TestSettings.Light, 400, 200);
        host.RenderFrame(new DisplayListBuilder());
        host.Semantics().Where(stop => stop.Role == SemanticRole.Checkbox).Select(stop => stop.Label)
            .Should().Equal(["Accept the terms"]);
    }
}
