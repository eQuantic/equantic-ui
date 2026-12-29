using System.Text.RegularExpressions;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A control's parts follow whether its entry holds text, and a state changes the type of the text a box hands down
/// (#3010). The TypeScript twin is <c>populated-state.spec.ts</c>, and Photon's half <c>PopulatedStateNativeTests</c>.
/// </summary>
public class PopulatedStateRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static (HtmlElement Root, string Css) Lowered(VisualNode node)
    {
        var sink = new StyleSink();
        var root = WebRealizer.Lower(node, Theme, TypeScale.None, sink);
        return (root, sink.Css);
    }

    private static HtmlElement Child(HtmlElement element, int at = 0) =>
        element.Children.OfType<HtmlElement>().ElementAt(at);

    private static HtmlElement Input(HtmlElement root) => Inputs(root).Single();

    private static IEnumerable<HtmlElement> Inputs(HtmlElement element) =>
        element.Render().Tag is "input" or "textarea"
            ? [element]
            : element.Children.OfType<HtmlElement>().SelectMany(Inputs);

    private static string[] Classes(HtmlElement element) =>
        (element.ClassName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private static string[] Rules(HtmlElement element, string css, string declaration) =>
        [.. css.Split('}').Where(rule => rule.Contains('{') && rule.EndsWith(declaration, StringComparison.Ordinal))
            .Select(rule => rule[..rule.LastIndexOf('{')])
            .Where(selector => Classes(element).Any(cls => selector.Contains("." + cls)))];

    private static BoxStyle Label() => new()
    {
        Height = 20,
        Populated = new StyleDiff { Opacity = 0.5f },
        Content = new ContentStyle { Role = TypeRole.BodyL },
    };

    [Fact]
    public void ABoxInAControl_AnswersToAnEntryOfItsOwnThatShowsAValue()
    {
        var (root, css) = Lowered(new Control(new Box(Label())));
        var box = Child(root);

        var rule = Rules(box, css, "opacity:0.5").Should().ContainSingle().Subject;
        var cls = Classes(box).Single(c => rule.Contains("." + c));
        rule.Should().Be("html body :where(:is(.eq-control, .eq-control-disabled):is(.eq-populated, :not(.eq-unpopulated)"
            + ":has(.eq-entry:is(:not(:placeholder-shown), :autofill):not("
            + ":is(.eq-control, .eq-control-disabled) :is(.eq-control, .eq-control-disabled) *)))) ."
            + $"{cls}:not(eq-none)");
    }

    [Fact]
    public void OutsideEveryControl_TheDiffNeverApplies()
    {
        var (root, css) = Lowered(new Box(Label()));

        Rules(root, css, "opacity:0.5").Should().BeEmpty();
    }

    [Theory]
    [InlineData(true, "eq-populated")]
    [InlineData(false, "eq-unpopulated")]
    public void AControlThatSaysSo_WritesIt(bool populated, string marker)
    {
        var (root, _) = Lowered(new Control(new Box(Label()), populated: populated));

        Classes(root).Should().Contain(marker);
    }

    [Fact]
    public void ANestedControl_SaysItsDepth_AndItsBoxesAnswerToIt()
    {
        var (root, css) = Lowered(new Control(new Box(default, new Control(new Box(Label())))));
        var inner = Child(Child(root));

        Classes(inner).Should().Contain("eq-control-2");
        Rules(Child(inner), css, "opacity:0.5").Should().ContainSingle()
            .Which.Should().Contain(".eq-control-2:is(.eq-populated");
    }

    /// <summary>A disabled control shows no state, so a hover pictured inside one is laid over nothing (#3296).</summary>
    [Theory]
    [InlineData(false, "opacity:0.75")]
    [InlineData(true, "opacity:0.5")]
    public void AHoverPicturedInAControl_IsLaidOverThePopulatedLook_UnlessItIsDisabled(bool disabled, string drawn)
    {
        var label = new Box(Label() with { Hover = new StyleDiff { Opacity = 0.75f } });
        var (root, css) = Lowered(new Control(new Simulated(SimulatedState.Hovered, label), disabled: disabled));

        Rules(Child(root), css, drawn).Should().Contain(rule => rule.Contains(":placeholder-shown"));
    }

    /// <summary>An empty placeholder is none to a browser: an empty entry that wrote one would read as populated.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void EveryEntryInAControl_WritesAPlaceholder_ASpaceWhereItHasNone(string? none)
    {
        var (root, _) = Lowered(new Control(new TextEntry("", placeholder: none)));

        Input(root).Render().Attributes["placeholder"].Should().Be(" ");
    }

    [Fact]
    public void AnEntry_TakesTheInkAndTheTypeItsBoxHandsDown()
    {
        var type = new TypeStyle(16f, 24f, FontWeight.Regular, 0f, TypeScaling.Fixed);
        var (root, css) = Lowered(new Box(new BoxStyle
        {
            Content = new ContentStyle { Type = type, Caret = new ColorToken(Color.FromRgb(1, 2, 3)) },
        }, new TextEntry("Ada")));
        var entry = Input(root);

        css.Should().Contain("caret-color:");
        Rules(entry, css, "color:inherit").Should().ContainSingle();
        Rules(entry, css, "font-size:16px").Should().ContainSingle();
    }

    [Fact]
    public void AStateThatChangesTheType_IsSaidByTheBox_AndInheritedByTheTextsThatStateNone()
    {
        var style = new BoxStyle
        {
            Content = new ContentStyle { Role = TypeRole.BodyL },
            Populated = new StyleDiff { Type = new TypeStyle(12f, 16f, FontWeight.Medium, 0f, TypeScaling.Fixed) },
        };
        var (root, css) = Lowered(new Control(new Box(style,
            new Column { new Text("Email"), new Text("own", role: TypeRole.BodyM) })));
        var box = Child(root);
        var column = Child(box);

        Classes(box).Should().Contain("eq-type-bodyl");
        Classes(Child(column)).Should().Contain("eq-type-inherit");
        Classes(Child(column, 1)).Should().Contain("eq-type-bodym");
        Rules(box, css, "font-size:12px").Should().ContainSingle();
    }

    /// <summary>No class of a role is on a text that inherits its type, so a clamped one says itself how far its ink goes past
    /// its box, for the type the box is in at rest (#3139).</summary>
    [Fact]
    public void AClampedTextThatInheritsItsType_SaysHowFarItsInkGoes()
    {
        string Margin(ContentStyle content)
        {
            var (root, css) = Lowered(new Control(new Box(new BoxStyle
            {
                Content = content, Populated = new StyleDiff { Type = new TypeStyle(12f, 16f, FontWeight.Medium, 0f, TypeScaling.Fixed) },
            }, new Text("Email", maxLines: 2))));
            var text = Child(Child(root));
            Classes(text).Should().Contain(["eq-type-inherit", WebLoweringVisitor.Clamp]);
            return Rules(text, css, "overflow-clip-margin:").Should().ContainSingle().Subject;
        }

        Margin(new ContentStyle { Role = TypeRole.BodyL }).Should().Contain(TokenCss.ClipMargin(PhotonTheme.Instance.Type(TypeRole.BodyL)));
        Margin(new ContentStyle { Type = new TypeStyle(16f, 18f, FontWeight.Regular, 0f) }).Should().Contain("0.0875em", "the line is tighter than the role's");
    }

    [Fact]
    public void AnEntryMayLeaveItsPlaceholderToTheField_AndSayItAllTheSame()
    {
        var (root, _) = Lowered(new TextEntry("", placeholder: "name@example.com", drawsPlaceholder: false));

        var entry = Input(root);
        entry.Render().Attributes["placeholder"].Should().Be("name@example.com");
        Classes(entry).Should().Contain("eq-quiet-placeholder");
    }

    [Fact]
    public void AReadOnlyEntry_SaysSo_AndAnswersNoEdit()
    {
        var (root, _) = Lowered(new TextEntry("Ada", _ => { }, readOnly: true));

        Input(root).Render().Attributes.Should().ContainKey("readonly");
        ((RealizedElement)Input(root)).CustomEvents.Should().NotContainKey("input");
        ((RealizedElement)Input(Lowered(new TextEntry("Ada", _ => { })).Root)).CustomEvents.Should().ContainKey("input");
    }

    [Fact]
    public void ADisabledControl_KeepsWhatBeingPopulatedChanges_InTheDisabledColours()
    {
        var ink = new ColorToken(Color.FromRgb(10, 20, 30));
        var look = new PartStyle { Populated = new PartDiff { Foreground = ink, Role = TypeRole.Caption } };

        var box = look.ApplyTo(default, Theme, disabled: true);

        box.Populated!.Foreground.Should().Be(ink.WithOpacity(Theme.DisabledOpacity));
        box.Populated.Type.Should().Be(Theme.Type(TypeRole.Caption), "a role is read as its type");
    }

    [Fact]
    public void AStatesTypeThatNamesNoFace_WritesNone_SoTheOneUnderItStays()
    {
        var (root, css) = Lowered(new Control(new Box(new BoxStyle
        {
            Content = new ContentStyle { Type = new TypeStyle(16f, 24f, FontWeight.Regular, 0f, TypeScaling.Fixed) },
            Populated = new StyleDiff
            {
                Type = new TypeStyle(12f, 16f, FontWeight.Regular, 0f, TypeScaling.Fixed, Italic: true, Family: new FontFamily("Brand")),
            },
            Focus = new StyleDiff { Type = new TypeStyle(13f, 16f, FontWeight.Regular, 0f, TypeScaling.Fixed) },
        }, new Text("Email"))));
        var box = Child(root);

        foreach (var property in new[] { "font-family:", "font-style:" })
            css.Split('}').Where(rule => rule.Contains("{" + property) && Classes(box).Any(cls => rule.Contains("." + cls)))
                .Should().ContainSingle(property).Which.Should().Contain(":placeholder-shown", "the populated state's alone names it");
    }

    [Fact]
    public void ACollapsedLook_CannotChangeTheType()
    {
        var collapsed = () => new BoxStyle
        {
            Collapsed = new StyleDiff { Type = new TypeStyle(12f, 16f, FontWeight.Medium, 0f, TypeScaling.Fixed) },
        };

        collapsed.Should().Throw<ArgumentException>().WithParameterName("Collapsed");
    }

    /// <summary>A header hands no type down, so one in its scrolled style would change no text on either target.</summary>
    [Fact]
    public void AHeadersScrolledStyle_CannotChangeTheType()
    {
        var header = () => new Pinned(new Text("a"))
        {
            ScrolledStyle = new StyleDiff { Type = new TypeStyle(12f, 16f, FontWeight.Medium, 0f, TypeScaling.Fixed) },
        };

        header.Should().Throw<ArgumentException>().WithParameterName("ScrolledStyle");
    }

    [Fact]
    public void AnEntrysValue_IsReadAlone_AndNoOtherInputInsideTheControl()
    {
        var inside = new Column(gap: 0);
        inside.Add(new Box(Label()));
        inside.Add(new TextEntry(""));
        inside.Add(new CodeSurface(new Box(), new CodeEditorController("var x")));
        inside.Add(new SheetSurface(new Box(), new SheetController(20, 6)));
        var (root, css) = Lowered(new Control(inside));
        // An input an app writes by hand: it shows no placeholder, and it is no entry of the control's.
        root.Children.Add(new DynamicElement
        {
            TagName = "input",
            CustomAttributes = new Dictionary<string, string> { ["type"] = "checkbox" },
        });

        var all = Inputs(root).ToList();
        all.Should().HaveCount(4);
        // What the selector asks to show a value, less the pseudo-class that says it does.
        var shown = Regex.Match(css, @":has\((.*?):is\(:not\(:placeholder-shown\)").Groups[1].Value;
        all.Where(element => Matches(element, shown)).Should().ContainSingle()
            .Which.ClassName.Should().Contain("eq-entry");
    }

    // The two forms the selector's subject takes: a class, or a list of tags.
    private static bool Matches(HtmlElement element, string selector) => selector.StartsWith('.')
        ? Classes(element).Contains(selector[1..])
        : selector.StartsWith(":is(", StringComparison.Ordinal)
          && selector[4..^1].Split(", ").Contains(element.Render().Tag);
}
