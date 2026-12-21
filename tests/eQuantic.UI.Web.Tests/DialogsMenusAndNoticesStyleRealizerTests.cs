using System.Reflection;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The web's half of #1612's style: every dialog, sheet, menu, notice and badge component takes its family's
/// slot record as <c>style</c>, and resolves it ahead of the theme's slot, member by member
/// (<c>docs/ELEMENT-TREE-PLAN.md</c> §3.10, the first step of the order). Read from the declarations the
/// lowering writes, in the atomic stylesheet and inline. Photon's half is
/// <c>DialogsMenusAndNoticesStyleTests</c>.
/// </summary>
public class DialogsMenusAndNoticesStyleRealizerTests
{
    private static readonly PhotonTheme Photon = PhotonTheme.Instance;

    /// <summary>A component built with no style and with its own, a theme whose slot names one value, and the
    /// declaration each value writes.</summary>
    public sealed record Case(string Component, Func<VisualNode> Plain, Func<VisualNode> Own, IAppTheme Theme,
        string Slot, string Mine)
    {
        public override string ToString() => Component;
    }

    private static string Padding(float all) => $"padding:{all}px {all}px {all}px {all}px";
    private static VisualNode Content() => new Box(new BoxStyle { Height = 100 });
    private static VisualNode Block() => new Box(new BoxStyle { Width = 50, Height = 20 });

    public static TheoryData<Case> Cases => new()
    {
        new Case("Avatar", () => new Avatar("EM"),
            () => new Avatar("EM", style: new BadgeTheme { AvatarSize = new SizeLadder { Medium = 47 } }),
            Photon.With(badge: new BadgeTheme { AvatarSize = new SizeLadder { Medium = 41 } }), "width:41px", "width:47px"),
        new Case("Badge", () => new Badge(5), () => new Badge(5, style: new BadgeTheme { CountHeight = 23 }),
            Photon.With(badge: new BadgeTheme { CountHeight = 19 }), "height:19px", "height:23px"),
        new Case("EmptyState", () => new EmptyState(new Icon(Icons.Search), "Nothing yet"),
            () => new EmptyState(new Icon(Icons.Search), "Nothing yet", style: new BadgeTheme { WellSize = 79 }),
            Photon.With(badge: new BadgeTheme { WellSize = 71 }), "width:71px", "width:79px"),
        new Case("Banner", () => new Banner(Variant.Info, "Saved"),
            () => new Banner(Variant.Info, "Saved", style: new NoticeTheme { BannerLineHeight = 29 }),
            Photon.With(notice: new NoticeTheme { BannerLineHeight = 23 }), "line-height:1.769231", "line-height:2.230769"),
        new Case("Toast", () => new Toast("Saved"), () => new Toast("Saved", style: new NoticeTheme { ToastDot = 13 }),
            Photon.With(notice: new NoticeTheme { ToastDot = 11 }), "width:11px", "width:13px"),
        new Case("CookieConsent", () => new CookieConsent(),
            () => new CookieConsent(style: new NoticeTheme { ConsentPadding = EdgeInsets.All(23) }),
            Photon.With(notice: new NoticeTheme { ConsentPadding = EdgeInsets.All(17) }), Padding(17), Padding(23)),
        new Case("Dialog", () => Dialog(null), () => Dialog(new ModalTheme { DialogMaxWidth = 333 }),
            Photon.With(modal: new ModalTheme { DialogMaxWidth = 301 }), "max-width:301px", "max-width:333px"),
        new Case("BottomSheet", () => new BottomSheet(Content()),
            () => new BottomSheet(Content(), style: new ModalTheme { HandleWidth = 43 }),
            Photon.With(modal: new ModalTheme { HandleWidth = 37 }), "width:37px", "width:43px"),
        new Case("Drawer", () => new Drawer(Block(), true),
            () => new Drawer(Block(), true, style: new ModalTheme { DrawerPadding = EdgeInsets.All(23) }),
            Photon.With(modal: new ModalTheme { DrawerPadding = EdgeInsets.All(17) }), Padding(17), Padding(23)),
        new Case("Popover", () => new Popover(Content(), Block(), true),
            () => new Popover(Content(), Block(), true, style: new MenuTheme { PopoverPadding = EdgeInsets.All(23) }),
            Photon.With(menu: new MenuTheme { PopoverPadding = EdgeInsets.All(17) }), Padding(17), Padding(23)),
        // The pill is in the page from the start: the browser shows it under the pointer with no script.
        new Case("Tooltip", () => new Tooltip(Content(), "Search"),
            () => new Tooltip(Content(), "Search", new MenuTheme { TooltipPadding = EdgeInsets.All(23) }),
            Photon.With(menu: new MenuTheme { TooltipPadding = EdgeInsets.All(17) }), Padding(17), Padding(23)),
        // A menu's panel exists once its trigger is pressed, which Opened does before reading.
        new Case("Menu", () => Opened(new Menu(Trigger(), Items)),
            () => Opened(new Menu(Trigger(), Items, style: new MenuTheme { MenuMinWidth = 233 })),
            Photon.With(menu: new MenuTheme { MenuMinWidth = 211 }), "min-width:211px", "min-width:233px"),
    };

    private static readonly MenuItem[] Items = [new MenuItem("Rename"), new MenuItem("Delete") { Destructive = true }];
    private static VisualNode Trigger() => new Text("Actions", TypeRole.Label);

    private static Dialog Dialog(ModalTheme? style) =>
        new("Delete the report?", "It goes for good.", [new DialogAction("Cancel", () => { }, Variant.Ghost)], style: style);

    /// <summary>The menu after a press of its trigger: the instance keeps its open state, and the next lowering
    /// draws its panel.</summary>
    private static Menu Opened(Menu menu)
    {
        var button = Walk(WebRealizer.Lower(menu, Photon).Render())
            .First(node => node.Tag == "button" && node.Events.ContainsKey("click"));
        ((Action)button.Events["click"])();
        return menu;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void AComponentsOwnStyle_ComesAheadOfTheThemesSlot(Case c)
    {
        var plain = Declarations(c.Plain(), Photon);
        plain.Should().NotContain(c.Slot, $"no {c.Component} writes {c.Slot} under Photon, so it is the style's");
        plain.Should().NotContain(c.Mine, $"no {c.Component} writes {c.Mine} under Photon, so it is the style's");
        Declarations(c.Plain(), c.Theme).Should().Contain(c.Slot,
            $"with no style of its own, the {c.Component} writes the slot's {c.Slot}");

        var own = Declarations(c.Own(), c.Theme);
        own.Should().Contain(c.Mine, $"the {c.Component}'s own {c.Mine} wins");
        own.Should().NotContain(c.Slot, $"the slot's {c.Slot} is laid under it");
    }

    /// <summary>What the instance's style leaves null is the slot's: an empty state that names only its well
    /// keeps the glyph size the theme's slot names (a step of the icon scale, the only sizes an icon takes), where
    /// the default is the large one.</summary>
    [Fact]
    public void AMemberTheOwnStyleLeavesNull_IsTheSlots()
    {
        var theme = Photon.With(badge: new BadgeTheme { WellIconSize = IconSize.Sm });
        VisualNode Empty() => new EmptyState(new Icon(Icons.Search), "Nothing yet", style: new BadgeTheme { WellSize = 79 });

        Declarations(Empty(), Photon).Should().NotContain("width:16px", "with no slot, the glyph is the default large one");
        var declarations = Declarations(Empty(), theme);
        declarations.Should().Contain("width:79px", "the empty state's own well");
        declarations.Should().Contain("width:16px", "the glyph size the slot names");
    }

    private sealed class FakeConsent : IConsent
    {
        public ConsentState State => ConsentState.Unknown;
        public void Grant() { }
        public void Deny() { }
    }

    /// <summary>The atomic stylesheet and every inline style, with the space after a colon dropped, so one
    /// spelling reads both. A consent still unanswered is in scope, so the cookie card draws.</summary>
    private static string Declarations(VisualNode node, IAppTheme theme)
    {
        var outer = CapabilityScope.Current;
        CapabilityScope.Current = type => type == typeof(IConsent) ? new FakeConsent() : null;
        try
        {
            var sink = new StyleSink();
            var root = WebRealizer.Lower(node, theme, TypeScale.None, sink, Density.Comfortable).Render();
            var inline = new List<string>();
            Collect(root, inline);
            return (sink.Css + ";" + string.Join(";", inline)).Replace(": ", ":", StringComparison.Ordinal);
        }
        finally
        {
            CapabilityScope.Current = outer;
        }
    }

    /// <summary>The slot records of the four families: badge, notice, modal and menu.</summary>
    private static readonly Type[] FamilySlots = [typeof(BadgeTheme), typeof(NoticeTheme), typeof(ModalTheme), typeof(MenuTheme)];

    /// <summary>Every component whose constructor takes one of the families' slot records as its style, read from the
    /// assembly, so a component that joins a family is held to the same factory.</summary>
    public static TheoryData<Type> Styled
    {
        get
        {
            var styled = new TheoryData<Type>();
            foreach (var type in typeof(Components.UI).Assembly.GetExportedTypes()
                         .Where(type => !type.IsAbstract && typeof(VisualNode).IsAssignableFrom(type)
                             && type.GetConstructors().Any(ctor => ctor.GetParameters()
                                 .Any(parameter => parameter.Name == "style" && FamilySlots.Contains(parameter.ParameterType))))
                         .OrderBy(type => type.Name, StringComparer.Ordinal))
                styled.Add(type);
            return styled;
        }
    }

    /// <summary>
    /// A screen is written with factories, never <c>new</c>, so a style that a constructor takes and no factory hands
    /// on is out of a developer's reach: <c>Popover</c> and <c>BottomSheet</c> had no factory until #1612's review
    /// found it. Every component of the family has a factory named like it, whose parameters start with its widest
    /// constructor's, and the style the factory is handed is the component's own.
    /// </summary>
    [Theory]
    [MemberData(nameof(Styled))]
    public void EveryComponent_HasAFactory_ThatHandsItsStyleOn(Type component)
    {
        var factory = typeof(Components.UI).GetMethods(BindingFlags.Public | BindingFlags.Static)
            .SingleOrDefault(method => method.Name == component.Name && method.ReturnType == component);
        factory.Should().NotBeNull($"a screen reaches {component.Name}'s style only through UI.{component.Name}");

        var widest = component.GetConstructors().OrderByDescending(ctor => ctor.GetParameters().Length).First()
            .GetParameters();
        var taken = factory!.GetParameters();
        taken.Take(widest.Length).Select(parameter => (parameter.Name, parameter.ParameterType))
            .Should().Equal(widest.Select(parameter => (parameter.Name, parameter.ParameterType)),
                "a factory mirrors its constructor, parameter for parameter");

        var style = taken.Single(parameter => parameter.Name == "style");
        var mine = Activator.CreateInstance(style.ParameterType)!;
        var built = factory.Invoke(null, taken.Select(parameter => parameter == style ? mine : ArgumentFor(parameter))
            .ToArray());
        component.GetProperty("Style")!.GetValue(built).Should()
            .BeSameAs(mine, $"UI.{component.Name} hands the style it takes to the component it builds");
    }

    /// <summary>A value for a factory's parameter: its default, or a plain one of its type.</summary>
    private static object? ArgumentFor(ParameterInfo parameter)
    {
        var type = parameter.ParameterType;
        if (parameter.HasDefaultValue)
            return type.IsEnum ? Enum.ToObject(type, parameter.DefaultValue!) : parameter.DefaultValue;
        if (type == typeof(string)) return "Saved";
        if (type == typeof(bool)) return true;
        if (type == typeof(VisualNode)) return Block();
        if (type == typeof(Icon)) return new Icon(Icons.Search);
        if (type == typeof(Variant)) return Variant.Info;
        if (type == typeof(DialogAction[])) return new[] { new DialogAction("OK") };
        if (type == typeof(IReadOnlyList<MenuItem>)) return new[] { new MenuItem("Rename") };
        throw new InvalidOperationException($"No plain value for {type.Name} ({parameter.Name}).");
    }

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }

    private static void Collect(HtmlNode node, List<string> styles)
    {
        if (node.Attributes.TryGetValue("style", out var style) && style is not null) styles.Add(style);
        foreach (var child in node.Children) Collect(child, styles);
    }
}
