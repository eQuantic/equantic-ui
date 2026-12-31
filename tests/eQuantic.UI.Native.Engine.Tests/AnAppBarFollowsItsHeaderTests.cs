using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The app bar declares its scrolled look and does not carry a flag for it (#1558): its box rests with no fill and no
/// elevation and declares <see cref="BoxStyle.Scrolled"/> as the fill and the elevation of the theme's navigation slot,
/// so a bar inside any header follows that header's scroll (#1770), and the tree it builds is otherwise the one it always
/// built (the title a heading through <see cref="MergeSemantics"/> since #2157), now written with the toolbar the sliver
/// app bar shares. The tree is asserted whole, because the
/// extraction of the toolbar must move no output.
/// </summary>
public class AnAppBarFollowsItsHeaderTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static Box Built(AppBar bar) => (Box)bar.Build(new ComponentContext(Theme));

    [Fact]
    public void TheBarRestsWithNoFillAndNoElevation_AndDeclaresItsScrolledLookAsTheSlotsFillAndElevation()
    {
        var box = Built(new AppBar("Portfolio"));

        box.Style.Background.Should().BeNull("the bar draws nothing of its own until its header has scrolled");
        box.Style.Elevation.Should().Be(0);
        box.Style.Scrolled.Should().Be(new StyleDiff { Background = Theme.Surface, Elevation = 2 },
            "the surface under the content and the elevation the slot defaults to");
    }

    [Fact]
    public void TheScrolledLook_ComesFromTheNavigationSlot_ThatTheBarsOwnStyleOverrides()
    {
        var fill = new ColorToken(Color.FromRgb(0x12, 0x34, 0x56));

        var box = Built(new AppBar("Portfolio", style: new NavigationTheme { Background = fill, ScrolledElevation = 4 }));

        box.Style.Scrolled.Should().Be(new StyleDiff { Background = fill, Elevation = 4 });
        box.Style.Background.Should().BeNull("the slot's fill is the scrolled look, not the resting one");
    }

    [Fact]
    public void TheTreeItBuilds_IsABoxOfARowOfTheLeadingTheTitleAndTheActions()
    {
        var back = new IconButton(new Icon(Icons.ChevronLeft), "Back");
        var search = new IconButton(new Icon(Icons.Search), "Search");
        var mail = new IconButton(new Icon(Icons.Mail), "Mail");

        var box = Built(new AppBar("Portfolio", back, [search, mail]));

        box.Style.Width.Should().Be(SizeValue.Fill);
        box.Style.Height.Should().Be(SizeValue.Fixed(56));
        box.Style.Padding.Should().Be(EdgeInsets.Symmetric(4, 0));
        var row = box.Child.Should().BeOfType<Row>().Subject;
        row.Gap.Should().Be((Space)0);
        row.Width.Should().Be(SizeValue.Fill);
        row.Height.Should().Be(SizeValue.Fill);
        row.Cross.Should().Be(CrossAlign.Center);
        row.Children.Should().HaveCount(4);
        row.Children[0].Should().BeSameAs(back);
        var title = row.Children[1].Should().BeOfType<Flexible>().Subject.Child.Should().BeOfType<Box>().Subject;
        title.Style.Padding.Should().Be(new EdgeInsets(Space.S2, 0, Space.S2, 0),
            "with a leading slot the title's start is the gap, not the inset");
        title.Style.Content!.MaxLines.Should().Be(1);
        title.Style.Content.Role.Should().Be(TypeRole.Title);
        var heading = title.Child.Should().BeOfType<MergeSemantics>().Subject;
        heading.HeadingLevel.Should().Be(1, "the bar is the screen's name");
        heading.Child.Should().BeOfType<Text>().Which.Content.Should().Be("Portfolio");
        row.Children[2].Should().BeSameAs(search);
        row.Children[3].Should().BeSameAs(mail);
    }

    [Fact]
    public void ABarWithNoLeading_InsetsItsTitleFromTheStart()
    {
        var box = Built(new AppBar("Portfolio"));

        var row = (Row)box.Child!;
        row.Children.Should().HaveCount(1);
        ((Box)((Flexible)row.Children[0]).Child).Style.Padding.Should().Be(new EdgeInsets(Space.S3, 0, Space.S2, 0));
    }
}
