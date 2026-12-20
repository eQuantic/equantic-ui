using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Calendar = eQuantic.UI.Components.Calendar;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Photon's half of #2019 and #2020; the web's is in <c>CalendarTests</c> and <c>DatePickerTests</c>.
/// <list type="bullet">
/// <item>A pt-PT calendar heads its columns with the culture's short day names, each whole in its column,
/// where its abbreviated names, whole words, were cut to "domi…".</item>
/// <item>An app names the day its weeks start on, and the culture's day stands when it names none.</item>
/// <item>A date picker opens its calendar in a sheet in a compact window, and in the anchored panel from a
/// medium window up.</item>
/// </list>
/// </summary>
public class ACalendarFitsItsColumnsAndAPhoneTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly DateOnly December1 = new(2026, 12, 1);
    private static readonly ColorToken Ink = new(Color.FromRgb(0x12, 0x34, 0x56));

    /// <summary>pt-PT's short day names, "dom.", "seg.", from the table the SDK carries on every host
    /// (<c>CalendarNamesFixtureTests</c> pins them, #2032).</summary>
    private static readonly string[] PtPt = [.. CalendarNames.DayNamesShortFor(new CultureInfo("pt-PT"))];

    /// <summary>Runs under both halves of .NET's culture pair, for the host's whole life: a frame builds the
    /// calendar, and the calendar reads its names when it builds.</summary>
    private static T Under<T>(string culture, Func<T> body)
    {
        var previousFormat = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        var asked = new CultureInfo(culture);
        try
        {
            CultureInfo.CurrentCulture = asked;
            CultureInfo.CurrentUICulture = asked;
            return body();
        }
        finally
        {
            CultureInfo.CurrentCulture = previousFormat;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    /// <summary>The header's seven names as laid out, start to end: the calendar's only caption texts.</summary>
    private static List<LayoutNode> Header(RealizeResult frame) =>
        Walk(frame.Root).Where(node => node.Source is Text { Role: TypeRole.Caption }).OrderBy(node => node.Bounds.X).ToList();

    private static string Content(LayoutNode node) => ((Text)node.Source).Content;

    /// <summary>A calendar's frame, its text measured by <paramref name="measurer"/>: the host's approximate
    /// measurer, or the system's own where a test asks whether a name fits.</summary>
    private static RealizeResult DrawCalendar(Calendar calendar, float width, ITextMeasurer? measurer = null) =>
        new PhotonHost(calendar, Theme, TestSettings.Light, width, 900, measurer).RenderFrame(new DisplayListBuilder());

    [Fact]
    public void APtPtHeader_ReadsTheShortNames()
    {
        var header = Under("pt-PT", () => Header(DrawCalendar(new Calendar(December1), 390)));

        header.Select(Content).Should().Equal(PtPt,
            "the header reads the host .NET's shortest names, and pt-PT's week starts on Sunday");
    }

    /// <summary>Measured in the system's font, CoreText's, as the macOS shell sets the header: the
    /// approximate measurer a test host uses fits any name in a column.</summary>
    [MacTheory]
    [InlineData(390)]
    [InlineData(1280)]
    public void APtPtHeader_IsWholeInItsColumns_InTheSystemsFont(float width)
    {
        var header = Under("pt-PT", () => Header(DrawCalendar(new Calendar(December1), width, new CoreTextService())));

        header.Should().HaveCount(7);
        header.Where(name => name.Text!.Lines[^1].Ellipsized).Select(Content).Should().BeEmpty(
            "each name is whole in its column: the abbreviated ones, \"domingo\" and \"segunda\", were cut to \"domi…\"");
    }

    /// <summary>A culture whose names are long in every table .NET has still cuts what does not fit, as it did
    /// before: no table is shorter, and a name is never cut by a length the SDK guesses.</summary>
    [MacFact]
    public void ACultureLongInEveryTable_StillCutsWhatDoesNotFit()
    {
        var header = Under("nds-DE", () => Header(DrawCalendar(new Calendar(December1), 1280, new CoreTextService())));

        header.Should().HaveCount(7);
        header.Single(name => Content(name) == "Middeweken").Text!.Lines[^1].Ellipsized.Should().BeTrue();
    }

    [Fact]
    public void APtPtWeek_StartsWhereTheAppSays()
    {
        var frame = Under("pt-PT", () => DrawCalendar(new Calendar(December1, firstDayOfWeek: DayOfWeek.Monday), 390));
        var header = Header(frame);

        header.Select(Content).Should().Equal(PtPt.Skip(1).Append(PtPt[0]));
        // The 1st of December 2026 is a Tuesday: under "ter.", the second column of a week that starts on Monday.
        var first = Walk(frame.Root).Single(node => node.Source is Text { Content: "1" });
        Centre(first).Should().BeApproximately(Centre(header[1]), 0.5f);
    }

    private static float Centre(LayoutNode node) => node.Bounds.X + node.Bounds.Width / 2;

    /// <summary>A date picker on a page as wide as the window, its calendar open.</summary>
    private static PhotonHost OpenPicker(float width, Action<DateOnly>? onChanged = null, CalendarTheme? style = null)
    {
        var page = new Box(new BoxStyle { Width = SizeValue.Fill, Padding = EdgeInsets.All(16) },
            new DatePicker(new DateOnly(2026, 11, 27), onChanged ?? (_ => { }), title: "Delivery", calendarStyle: style));
        var host = new PhotonHost(page, Theme, TestSettings.Light, width, 844);
        host.RenderFrame(new DisplayListBuilder());
        var opener = host.Semantics().Single(node => node.Expanded is not null);
        host.Activate(opener.Id).Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder(), 16);
        return host;
    }

    /// <summary>The month's title, wherever the calendar was opened.</summary>
    private static LayoutNode Title(PhotonHost host) =>
        host.LastFrame!.OverlayRoots.SelectMany(Walk).Single(node => node.Source is Text { Content: "November 2026" });

    [Fact]
    public void APhone_OpensTheCalendarInASheetAtTheBottomEdge()
    {
        var host = Under("en-US", () => OpenPicker(390));

        host.Semantics().Should().Contain(node => node.Role == SemanticRole.Dialog && node.Label == SdkStrings.ChooseDate,
            "the sheet is a dialog named for what it does");
        Title(host).Bounds.Y.Should().BeGreaterThan(844 / 2f, "the calendar rises from the bottom edge, not under the field");
    }

    [Theory]
    [InlineData(768)]
    [InlineData(1280)]
    public void ADesk_OpensTheCalendarInThePanelUnderTheField(float width)
    {
        var host = Under("en-US", () => OpenPicker(width));

        host.Semantics().Should().NotContain(node => node.Role == SemanticRole.Dialog && node.Label == SdkStrings.ChooseDate,
            "no sheet opens on a desk");
        Title(host).Bounds.Y.Should().BeLessThan(200, "the calendar hangs under the field at the top of the page");
    }

    [Fact]
    public void ADayPickedInTheSheet_IsReported_AndClosesIt()
    {
        DateOnly? reported = null;
        var host = Under("en-US", () =>
        {
            var opened = OpenPicker(390, day => reported = day);
            var day = opened.Semantics().First(node => node.Role == SemanticRole.GridCell);
            opened.Activate(day.Id).Should().BeTrue();
            opened.RenderFrame(new DisplayListBuilder(), 32);
            return opened;
        });

        reported.Should().Be(new DateOnly(2026, 11, 1));
        host.Semantics().Should().NotContain(node => node.Role == SemanticRole.Dialog, "the sheet closed with the choice");
        host.LastFrame!.OverlayRoots.SelectMany(Walk).Any(node => node.Source is Text { Content: "November 2026" })
            .Should().BeFalse("no calendar is left open");
    }

    /// <summary>The sheet closed with Esc gives the focus back to the calendar button that opened it, as the web
    /// does once its leaving layer stops being a trap (#2020).</summary>
    [Fact]
    public void TheSheetClosedWithEscape_GivesTheFocusBackToItsOpener()
    {
        var host = Under("en-US", () =>
        {
            var page = new Box(new BoxStyle { Width = SizeValue.Fill, Padding = EdgeInsets.All(16) },
                new DatePicker(new DateOnly(2026, 11, 27), _ => { }, title: "Delivery"));
            var phone = new PhotonHost(page, Theme, TestSettings.Light, 390, 844);
            Settle(phone);
            for (var i = 0; i < 6 && phone.Focused?.Label != SdkStrings.ChooseDate; i++)
            {
                phone.FocusNext();
                Settle(phone);
            }
            (phone.Focused?.Label).Should().Be(SdkStrings.ChooseDate);

            phone.ActivateFocused().Should().BeTrue();
            Settle(phone);
            phone.Semantics().Should().Contain(node => node.Role == SemanticRole.Dialog && node.Label == SdkStrings.ChooseDate);

            phone.KeyDown("Escape");
            Settle(phone);
            return phone;
        });

        host.Semantics().Should().NotContain(node => node.Role == SemanticRole.Dialog, "Esc closed the sheet");
        (host.Focused?.Label).Should().Be(SdkStrings.ChooseDate, "the focus is back on the button that opened it");
    }

    private static void Settle(PhotonHost host)
    {
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder());
    }

    /// <summary>The calendar style's fill is the panel's on a desk and the sheet's on a phone.</summary>
    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public void ThePanelFill_FillsTheSheetAndThePanel(float width)
    {
        var host = Under("en-US", () => OpenPicker(width, style: new CalendarTheme { PanelFill = Ink }));
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 48);

        var ink = Ink.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        builder.Build().Commands.ToArray().Should().Contain(command =>
            command.Kind == DrawCommandKind.FillRRect && command.Paint.Color == ink && command.Shape.Rect.Width > 300);
    }
}
