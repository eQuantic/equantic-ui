using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Testing;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Dialogs, notices, the empty state, the avatar and the tooltip take the developer's own content (#1613), on both
/// targets: the web's lowering through <see cref="ComponentTester"/>, and Photon's semantics and layout through
/// <see cref="PhotonHost"/>. A dialog is named by its title's part, whatever the title is and whatever fields stand in
/// its content; a control is named by the words inside it, so an action that is a component of the app's own still
/// names its button, where a helper reading the words at the control's build would find none; and each component states
/// the look it drew its text in on the box around the content, so what the developer hands is drawn as the string was.
/// The web's markup is read in <c>DialogsAndNoticesTakeTheDevelopersContentRealizerTests</c>.
/// </summary>
public class DialogsAndNoticesTakeTheDevelopersContentTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    public enum Target
    {
        Web,
        Photon,
    }

    /// <summary>An app's own component, whose words exist only once it is built.</summary>
    private sealed class Words(string words, TypeRole role = TypeRole.BodyM) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text(words, role);
    }

    /// <summary>An app's own component holding two entries that name nothing.</summary>
    private sealed class TwoEntries : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: Space.S2);
            column.Add(new TextEntry("", _ => { }));
            column.Add(new TextEntry("", _ => { }));
            return column;
        }
    }

    private sealed record Stop(SemanticRole Role, string Name);

    private static IReadOnlyList<Stop> Stops(Target target, VisualNode root)
    {
        if (target == Target.Web)
        {
            using var tester = new ComponentTester(Theme);
            tester.Pump(root);
            return [.. tester.Semantics.Select(stop => new Stop(stop.Role, stop.Name))];
        }
        var host = new PhotonHost(root, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return [.. host.Semantics().Select(stop => new Stop(stop.Role, stop.Label ?? ""))];
    }

    private static Stop Layer(IReadOnlyList<Stop> stops) =>
        stops.Single(stop => stop.Role is SemanticRole.Dialog or SemanticRole.AlertDialog);

    private static DialogAction[] Actions() =>
        [new DialogAction("Keep", null, Variant.Ghost), new DialogAction("Delete", null, Variant.Destructive)];

    private static DialogAction[] Plain() => [new DialogAction("OK")];

    // ---- a dialog is named by its title --------------------------------------------------------

    [Theory]
    [InlineData(Target.Web)]
    [InlineData(Target.Photon)]
    public void ATitleThatIsAComponentNamesTheDialog(Target target)
    {
        // The title's words exist only once the component is built, so a name read from the node at the dialog's
        // build would find none: the title's part names the layer wherever its words come from.
        var layer = Layer(Stops(target, new Dialog(new Words("Delete card?", TypeRole.Title), "It goes for good.", Actions())));

        layer.Name.Should().Be("Delete card?");
    }

    [Theory]
    [InlineData(Target.Web)]
    [InlineData(Target.Photon)]
    public void ADialogInTheFlowNamesNothingAroundIt(Target target)
    {
        // Drawn in the flow, the dialog is a card with no layer to name, so its title is no part: it would reach the
        // group around the card in the page as a second name.
        var section = new Column(gap: Space.S2);
        section.Add(new LabelPart(new Text("Settings", TypeRole.Label)));
        section.Add(new InFlow(new Dialog("Delete?", "Sure?", Plain())));

        var stops = Stops(target, new Group(section));

        stops.Single(stop => stop.Role == SemanticRole.Group).Name.Should().Be("Settings");
        stops.Where(stop => stop.Role is SemanticRole.Dialog or SemanticRole.AlertDialog).Should().BeEmpty(
            "a dialog drawn in the flow is no layer");
    }

    [Theory]
    [InlineData(Target.Web)]
    [InlineData(Target.Photon)]
    public void AnUnlabelledFieldInTheContentDoesNotTakeTheTitle(Target target)
    {
        var stops = Stops(target, new Dialog("Rename file", new TextEntry("", _ => { }), Plain()));

        Layer(stops).Name.Should().Be("Rename file");
        stops.Single(stop => stop.Role == SemanticRole.TextField).Name.Should().BeEmpty(
            "the title names the dialog, never a field in its content");
    }

    [Theory]
    [InlineData(Target.Web)]
    [InlineData(Target.Photon)]
    public void TwoUnlabelledFieldsInAComponentsContentRefuseNothing(Target target)
    {
        // Two fields beside a plain part make the realizer refuse the guess; a part that names a container is
        // never refused, and the content's own component is laid out in place like any other.
        var stops = Stops(target, new Dialog("Sign in", new TwoEntries(), Plain()));

        Layer(stops).Name.Should().Be("Sign in");
        stops.Count(stop => stop.Role == SemanticRole.TextField).Should().Be(2);
    }

    [Theory]
    [InlineData(Target.Web)]
    [InlineData(Target.Photon)]
    public void ALabelledFieldInTheContentKeepsItsOwnName(Target target)
    {
        var stops = Stops(target, new Dialog("Rename file", new TextInput("", _ => { }, title: "Name"), Plain()));

        Layer(stops).Name.Should().Be("Rename file");
        stops.Single(stop => stop.Role == SemanticRole.TextField).Name.Should().Be("Name");
    }

    // ---- an action is named by its content -------------------------------------------------------

    [Theory]
    [InlineData(Target.Web)]
    [InlineData(Target.Photon)]
    public void AnActionThatIsAComponentNamesItsButton(Target target)
    {
        var stops = Stops(target, new Dialog("Delete card?", "It goes for good.",
            [new DialogAction(new Words("Keep"), null, Variant.Ghost), new DialogAction(new Words("Delete"), null, Variant.Destructive)]));

        stops.Where(stop => stop.Role == SemanticRole.Button && stop.Name != SdkStrings.Dismiss).Select(stop => stop.Name)
            .Should().Equal("Keep", "Delete");
    }

    [Theory]
    [InlineData(Target.Web)]
    [InlineData(Target.Photon)]
    public void ADestructiveActionStillMakesTheLayerAnAlert_AndAPlainOneDoesNot(Target target)
    {
        Layer(Stops(target, new Dialog("Delete card?", "Gone.", Actions()))).Role.Should().Be(SemanticRole.AlertDialog);
        Layer(Stops(target, new Dialog("Rename?", "Fine.", [new DialogAction("Keep", null, Variant.Ghost), new DialogAction("Rename")])))
            .Role.Should().Be(SemanticRole.Dialog);
    }

    private static IEnumerable<MeasuredNode> Measured(MeasuredNode node) =>
        node.Children.SelectMany(Measured).Prepend(node);

    [Fact]
    public void TheGhostActionStillCarriesTheInitialFocusMarker_OnPhoton()
    {
        // The host lands the focus on the Pressable marked to take it first. Exactly one action is marked, the safe one,
        // and the content it holds is the action's node.
        using var tester = new PhotonTester(Theme, width: 800, height: 600);
        tester.Pump(new Dialog("Delete card?", "Gone.", [new DialogAction(new Words("Keep"), null, Variant.Ghost),
            new DialogAction("Delete", null, Variant.Destructive)]));

        var marked = tester.Layers.SelectMany(Measured).Where(node => node.Node is Pressable { InitialFocus: true }).ToArray();
        marked.Should().HaveCount(1);
        Measured(marked[0]).Select(node => node.Node).OfType<Text>().Select(text => text.PlainContent).Should().Equal("Keep");
    }

    // ---- the notices ----------------------------------------------------------------------------

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    /// <summary>The frame's layout, and the bars a frame with no text service draws for its text, one per line. A frame
    /// is drawn after the layers' entrance has run, so a toast is where it rests.</summary>
    private static (LayoutNode Root, IReadOnlyList<DrawCommand> Commands) Draw(VisualNode tree)
    {
        var host = new PhotonHost(tree, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 1000);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 2000);
        return (host.LastFrame!.Root, builder.Build().Commands.ToArray());
    }

    /// <summary>The text node holding <paramref name="words"/>, and the colour its bars are painted in.</summary>
    private static (LayoutNode Node, Color Ink) Painted(LayoutNode root, IReadOnlyList<DrawCommand> commands, string words)
    {
        var node = Walk(root).Single(n => n.Source is Text text && text.PlainContent == words);
        var bar = commands.First(c => c.Kind == DrawCommandKind.FillRRect && node.Bounds.Contains(c.Shape.Rect.Center));
        return (node, bar.Paint.Color);
    }

    private static Color Faded(ColorToken token) =>
        token.Resolve(ThemeMode.Light, ContrastLevel.Standard).WithOpacity(0.30f);

    [Fact]
    public void AToastsContentKeepsItsStyledParts_OnPhoton()
    {
        // "Sent " names no look and takes the toast's (BodyM, inverse); the amount names its role and keeps it, and
        // takes the colour. The toast is a layer, so its boxes come from the tester and its bars from the frame.
        var toast = () =>
        {
            var content = new Row(gap: 0);
            content.Add(new Text("Sent "));
            content.Add(new Text("€120.00", TypeRole.Label));
            return new Toast(content);
        };
        using var tester = new PhotonTester(Theme, width: 800, height: 600);
        tester.Pump(toast());
        var texts = tester.Layers.SelectMany(Measured).Where(node => node.Node is Text).ToDictionary(node => ((Text)node.Node).PlainContent);

        texts["Sent "].Text!.LineHeight.Should().Be(Theme.Type(TypeRole.BodyM).LineHeight, "the toast's role, which the text names not");
        texts["€120.00"].Text!.LineHeight.Should().Be(Theme.Type(TypeRole.Label).LineHeight, "the role the amount names");

        var (_, commands) = Draw(toast());
        foreach (var node in texts.Values)
            commands.Where(c => c.Kind == DrawCommandKind.FillRRect && node.Bounds.Contains(c.Shape.Rect.Center)
                    && c.Shape.Rect.Width <= node.Bounds.Width + 0.5f && c.Shape.Rect.Height <= node.Bounds.Height + 0.5f)
                .Select(c => c.Paint.Color).Should().NotBeEmpty($"\"{((Text)node.Node).PlainContent}\" is drawn inside its bounds")
                .And.OnlyContain(ink => ink == Faded(Theme.TextInverse), "both are in the pill's inverse colour");
        commands.Should().Contain(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == Faded(Theme.TextInverse));
    }

    [Theory]
    [InlineData(Target.Web)]
    [InlineData(Target.Photon)]
    public void AToastActionThatIsAComponentNamesItsButton(Target target)
    {
        var stops = Stops(target, new Toast("Card removed", Variant.Info, new Words("Undo", TypeRole.Label), () => { }));

        stops.Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Name).Should().Equal("Undo");
    }

    [Fact]
    public void ABannersContentWithALink_KeepsTheLinksLook_AndTheRestTakesTheBanners_OnPhoton()
    {
        var link = new Text("Terms", TypeRole.Label, Theme.Colors(Variant.Primary).Base);
        var content = new Row(gap: 0);
        content.Add(new Text("See the "));
        content.Add(new Link("/terms", link));
        var (root, commands) = Draw(new Banner(Variant.Info, "Notice", content));

        var (rest, restInk) = Painted(root, commands, "See the ");
        var (terms, termsInk) = Painted(root, commands, "Terms");
        rest.Text!.LineHeight.Should().Be(18f, "the banner's own type style on the rest, which the text names not");
        restInk.Should().Be(Faded(Theme.Colors(Variant.Info).OnSubtle));
        terms.Text!.LineHeight.Should().Be(Theme.Type(TypeRole.Label).LineHeight, "the link keeps its own role");
        termsInk.Should().Be(Faded(Theme.Colors(Variant.Primary).Base), "and its own colour");
    }

    [Fact]
    public void ABannersTitleThatIsANodeWithAStyledPart_KeepsThePartsLook_AndTheRestTakesTheTitles_OnPhoton()
    {
        var title = new Row(gap: 0);
        title.Add(new Text("Heads up: "));
        title.Add(new Text("scheduled", TypeRole.Label, Theme.Colors(Variant.Primary).Base));
        var (root, commands) = Draw(new Banner(Variant.Info, title, "Something needs attention"));

        var (rest, restInk) = Painted(root, commands, "Heads up: ");
        var (part, partInk) = Painted(root, commands, "scheduled");
        rest.Text!.LineHeight.Should().Be(18f, "the banner's own type style on the title, which the text names not");
        restInk.Should().Be(Faded(Theme.Colors(Variant.Info).OnSubtle), "and its colour");
        part.Text!.LineHeight.Should().Be(Theme.Type(TypeRole.Label).LineHeight, "the part keeps its own role");
        partInk.Should().Be(Faded(Theme.Colors(Variant.Primary).Base), "and its own colour");
    }

    /// <summary>A consent card answers only while a consent capability stands in the scope the page is built in.</summary>
    private sealed class FakeConsent : IConsent
    {
        public ConsentState State => ConsentState.Unknown;
        public void Grant() { }
        public void Deny() { }
    }

    private static T InTheScope<T>(CultureInfo culture, Func<T> read)
    {
        var outer = CapabilityScope.Current;
        var was = CultureInfo.CurrentUICulture;
        CapabilityScope.Current = type => type == typeof(IConsent) ? new FakeConsent() : null;
        CultureInfo.CurrentUICulture = culture;
        try { return read(); }
        finally
        {
            CapabilityScope.Current = outer;
            CultureInfo.CurrentUICulture = was;
        }
    }

    private static string[] WordsOf(Target target, VisualNode card, CultureInfo culture) => InTheScope(culture, () =>
    {
        if (target == Target.Web)
        {
            using var tester = new ComponentTester(Theme, culture);
            tester.Pump(card);
            return tester.Semantics.Where(stop => stop.Role is SemanticRole.Button or SemanticRole.StaticText or SemanticRole.Link)
                .Select(stop => stop.Name).ToArray();
        }
        var host = new PhotonHost(card, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return Walk(host.LastFrame!.Root).Select(node => node.Source).OfType<Text>().Select(text => text.PlainContent).ToArray();
    });

    [Fact]
    public void AConsentCardsContentWithALink_KeepsTheLinksLook_AndTheRestTakesTheCards_OnPhoton()
    {
        var content = new Row(gap: 0);
        content.Add(new Text("We use cookies. "));
        content.Add(new Link("/terms", new Text("Terms", TypeRole.Label, Theme.Colors(Variant.Primary).Base)));
        var (root, commands) = InTheScope(CultureInfo.GetCultureInfo("en"), () => Draw(new CookieConsent(content: content)));

        var (rest, restInk) = Painted(root, commands, "We use cookies. ");
        var (terms, termsInk) = Painted(root, commands, "Terms");
        rest.Text!.LineHeight.Should().Be(Theme.Type(TypeRole.BodyM).LineHeight, "the card's role, which the text names not");
        restInk.Should().Be(Faded(Theme.TextSecondary));
        terms.Text!.LineHeight.Should().Be(Theme.Type(TypeRole.Label).LineHeight, "the link keeps its own role");
        termsInk.Should().Be(Faded(Theme.Colors(Variant.Primary).Base), "and its own colour");
    }

    [Fact]
    public void AConsentCardsTitleThatIsANodeWithAStyledPart_KeepsThePartsLook_AndTheRestTakesTheTitles_OnPhoton()
    {
        var title = new Row(gap: 0);
        title.Add(new Text("Your "));
        title.Add(new Text("choices", TypeRole.Caption, Theme.Colors(Variant.Primary).Base));
        var (root, commands) = InTheScope(CultureInfo.GetCultureInfo("en"), () => Draw(new CookieConsent(title: title)));

        var (rest, restInk) = Painted(root, commands, "Your ");
        var (part, partInk) = Painted(root, commands, "choices");
        rest.Text!.LineHeight.Should().Be(Theme.Type(TypeRole.Label).LineHeight, "the card's title role, which the text names not");
        restInk.Should().Be(Faded(Theme.TextPrimary));
        part.Text!.LineHeight.Should().Be(Theme.Type(TypeRole.Caption).LineHeight, "the part keeps its own role");
        partInk.Should().Be(Faded(Theme.Colors(Variant.Primary).Base), "and its own colour");
    }

    [Theory]
    [InlineData(Target.Web)]
    [InlineData(Target.Photon)]
    public void TheConsentCardKeepsItsLocalizedDefaults(Target target)
    {
        var portuguese = CultureInfo.GetCultureInfo("pt-BR");
        var english = CultureInfo.GetCultureInfo("en");
        var title = InTheScope(portuguese, () => SdkStrings.CookieConsentTitle);
        var accept = InTheScope(portuguese, () => SdkStrings.AcceptCookies);
        var reject = InTheScope(portuguese, () => SdkStrings.RejectCookies);
        var policy = InTheScope(portuguese, () => SdkStrings.PrivacyPolicy);
        title.Should().NotBe(InTheScope(english, () => SdkStrings.CookieConsentTitle), "the case reads a translation, or it proves nothing");

        // No text named: every word is the SDK's, in the visitor's culture.
        var plain = WordsOf(target, new CookieConsent("/privacy"), portuguese);
        plain.Should().Contain([title, accept, reject, policy]);

        // One named: only that button's words are the developer's.
        var named = WordsOf(target, new CookieConsent("/privacy", accept: "Allow all"), portuguese);
        named.Should().Contain("Allow all").And.Contain([title, reject, policy]);
        named.Should().NotContain(accept);
    }

    // ---- the empty state, the avatar and the tooltip -------------------------------------------

    private static IEnumerable<IconGlyph> LaidGlyphs(VisualNode tree) =>
        Walk(LayoutEngine.Layout(tree, 800, 600, new LayoutContext(Theme, ApproximateTextMeasurer.Instance)))
            .Select(node => node.Source).OfType<Icon>().Select(icon => icon.Glyph);

    /// <summary>The size Photon lays out for the one <see cref="Icon"/> of the well in an empty state.</summary>
    private static float WellIconSize(VisualNode icon)
    {
        var laid = LayoutEngine.Layout(new EmptyState(icon, "Inbox zero"), 800, 600,
            new LayoutContext(Theme, ApproximateTextMeasurer.Instance));
        return Walk(laid).Single(node => node.Source is Icon).Bounds.Width;
    }

    [Fact]
    public void AnEmptyStatesIconTakesTheWellsLook_OnPhoton()
    {
        WellIconSize(new Icon(Icons.Search)).Should().Be(IconSize.Lg, "an icon that names no size is drawn at the well's");
        WellIconSize(new Icon(Icons.Search, IconSize.Sm)).Should().Be(IconSize.Sm, "one that names its own keeps it");

        var plain = Draw(new EmptyState(new Icon(Icons.Search), "Inbox zero"));
        plain.Commands.Should().Contain(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == Faded(Theme.TextMuted),
            "the well's muted colour on the glyph that names none");
        var own = Draw(new EmptyState(new Icon(Icons.Search, IconSize.Sm, Theme.Colors(Variant.Success).Base), "Inbox zero"));
        own.Commands.Should().Contain(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == Faded(Theme.Colors(Variant.Success).Base),
            "and the colour a glyph names is its own");
    }

    private static readonly Variant[] Palette =
        [Variant.Primary, Variant.Success, Variant.Info, Variant.Warning, Variant.Destructive];

    /// <summary>The tint an avatar is drawn in, by the fill of its circle on Photon.</summary>
    private static Variant TintOnPhoton(VisualNode avatar)
    {
        var (_, commands) = Draw(avatar);
        return Palette.Single(variant => commands.Any(c => c.Kind == DrawCommandKind.FillRRect
            && c.Paint.Color == Theme.Colors(variant).Subtle.Resolve(ThemeMode.Light, ContrastLevel.Standard)));
    }

    /// <summary>The tint an avatar is drawn in, by the subtle fill the web's sheet holds.</summary>
    private static Variant TintOnTheWeb(VisualNode avatar)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(avatar);
        return Palette.Single(variant => tester.Css.Contains($"--eq-color-{variant.ToString().ToLowerInvariant()}-subtle",
            StringComparison.Ordinal));
    }

    private static Variant Tint(Target target, VisualNode avatar) =>
        target == Target.Web ? TintOnTheWeb(avatar) : TintOnPhoton(avatar);

    /// <summary>The widths Chrome gives a small avatar's letters: "MWM" is 28.2 dp in a circle of 24, "WW" 20.2.</summary>
    private sealed class AsWideAsChromes : ITextMeasurer
    {
        public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
        {
            var natural = content switch { "MWM" => 28.2f, "WW" => 20.2f, _ => throw new ArgumentException(content) };
            return new TextMeasurement(MathF.Min(natural, maxWidth), style.LineHeight, style.LineHeight,
                [new MeasuredLine(MathF.Min(natural, maxWidth), natural > maxWidth)]);
        }
    }

    /// <summary>Letters wider than the circle end at its edge, where they are cut, and those that fit stand in its middle, as
    /// the web draws both (#2596).</summary>
    [Theory]
    [InlineData("MWM", 0, 24)]
    [InlineData("WW", 1.9, 20.2)]
    public void AnAvatarsLetters_StayInsideItsCircle(string letters, float start, float width)
    {
        var laid = LayoutEngine.Layout(new Avatar(letters, SizeVariant.Small), 24, 24, new LayoutContext(Theme, new AsWideAsChromes()));

        var text = laid;
        while (text.Source is not Text) text = text.Children.Single();
        text.Bounds.X.Should().BeApproximately(start, 0.01f);
        text.Bounds.Width.Should().BeApproximately(width, 0.01f);
    }

    [Theory]
    [InlineData(Target.Web)]
    [InlineData(Target.Photon)]
    public void AnAvatarDrawsItsChildWhole(Target target)
    {
        // Drawn whole, on one line: the component no longer cuts a node to its first two characters.
        WordsDrawnIn(target, new Avatar("ABC", SizeVariant.Large)).Should().Equal("ABC");

        // The fallbacks below read Photon's frame. The web's are the server's lowering cases
        // (AnAvatarsChild_IsWrittenWhole_AndNoChildIsThePersonGlyph, AnAvatarHandedEmptyInitials_DrawsThePersonGlyph) and the
        // browser twin's parity case avatar-empty-initials.
        if (target != Target.Photon)
        {
            Tint(target, new Avatar("A", name: "Ana")).Should().Be(Tint(target, new Avatar("ABC", name: "Ana")));
            return;
        }

        // No child draws the person glyph on the neutral fill.
        var glyph = Draw(new Avatar(size: SizeVariant.Large));
        LaidGlyphs(new Avatar(size: SizeVariant.Large)).Should().Equal([(IconGlyph)Icons.Person]);
        glyph.Commands.Should().Contain(c => c.Kind == DrawCommandKind.FillRRect
            && c.Paint.Color == Theme.SurfaceSubtle.Resolve(ThemeMode.Light, ContrastLevel.Standard));

        // A person whose initials are missing: the empty string falls back to the person glyph on the neutral fill.
        LaidGlyphs(new Avatar("", SizeVariant.Large)).Should().Equal([(IconGlyph)Icons.Person]);
        Draw(new Avatar("", SizeVariant.Large)).Commands.Should().Contain(c => c.Kind == DrawCommandKind.FillRRect
            && c.Paint.Color == Theme.SurfaceSubtle.Resolve(ThemeMode.Light, ContrastLevel.Standard));

        // Two avatars named alike, given "A" and "ABC", share a tint: the name seeds it ahead of the child's words.
        Tint(target, new Avatar("A", name: "Ana")).Should().Be(Tint(target, new Avatar("ABC", name: "Ana")));
    }

    private static string[] WordsDrawnIn(Target target, VisualNode tree)
    {
        if (target == Target.Web)
        {
            using var tester = new ComponentTester(Theme);
            tester.Pump(tree);
            return [.. tester.Semantics.Where(stop => stop.Role == SemanticRole.StaticText).Select(stop => stop.Name)];
        }
        var (root, _) = Draw(tree);
        var texts = Walk(root).Where(node => node.Source is Text).ToArray();
        texts.Should().OnlyContain(node => node.Text!.Lines.Count == 1 && !node.Text.Lines[0].Ellipsized, "on one line, uncut");
        return [.. texts.Select(node => ((Text)node.Source).PlainContent)];
    }

    [Theory]
    [InlineData(Target.Web)]
    [InlineData(Target.Photon)]
    public void AnAvatarKeepsTodaysTint(Target target)
    {
        // The tint was the length of the seed over the palette (the name, else the initials): "AB" is two, so Info.
        Tint(target, new Avatar("AB")).Should().Be(Palette[2 % Palette.Length]);
        // A name seeds it ahead of the words, as before.
        Tint(target, new Avatar("AB", name: "Ana")).Should().Be(Palette[3 % Palette.Length]);
        // A child with no words to read at the avatar's build takes the palette's first tint.
        Tint(target, new Avatar(new Words("AB"))).Should().Be(Palette[0]);
    }

    private static (LayoutNode Root, DisplayList List) Hover(VisualNode tree, bool hovered)
    {
        var host = new PhotonHost(tree, Theme, TestSettings.Light, 500, 500);
        host.RenderFrame(new DisplayListBuilder(), 0);
        if (hovered) host.PointerMove(20, 20);
        host.RenderFrame(new DisplayListBuilder(), 16);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 32);
        return (host.LastFrame!.Root, builder.Build());
    }

    [Fact]
    public void ATooltipWhoseMessageIsAComponent_DrawsItsWordsInThePill_WhenHovered_OnPhoton()
    {
        // With no text service a text draws as bars in its ink: the words of a component the tooltip was handed are
        // drawn in the pill's inverse colour once the pill is shown, and nowhere before.
        var anchor = new Box(new BoxStyle { Width = 120, Height = 40, Background = Theme.Surface });
        var tooltip = () => new Tooltip(anchor, new Words("Search", TypeRole.Label));
        static bool InInverseInk(DisplayList list) => list.Commands.ToArray().Any(c => c.Kind == DrawCommandKind.FillRRect
            && c.Paint.Color == Faded(Theme.TextInverse));

        InInverseInk(Hover(tooltip(), hovered: false).List).Should().BeFalse("a hover panel is built while it is shown");
        InInverseInk(Hover(tooltip(), hovered: true).List).Should().BeTrue("the component's words are drawn in the pill");
    }
}
