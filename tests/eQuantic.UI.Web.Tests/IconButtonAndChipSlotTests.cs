using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The IconButton's and Chip's slots (#2997): a table of part looks per kind, held to its enum by reflection; a partial slot
/// over the SDK's recipes; a toggle's two looks; the ladder's selected rung; a disabled chip; and a midpoint colour on the
/// theme's wire.
/// </summary>
public class IconButtonAndChipSlotTests
{
    private static readonly IAppTheme Photon = PhotonTheme.Instance;

    [Fact]
    public void EachTableHasOneMemberPerKind_AndNoOtherButAll()
    {
        Members(typeof(IconButtonStyles)).Should().BeEquivalentTo(Enum.GetNames<IconButtonKind>().Append("All"));
        Members(typeof(ChipStyles)).Should().BeEquivalentTo(Enum.GetNames<ChipKind>().Append("All"));
    }

    [Fact]
    public void EveryKind_ReadsItsOwnMember_LaidOverAll()
    {
        var label = new PartStyle { Role = TypeRole.Label };
        foreach (var kind in Enum.GetValues<IconButtonKind>())
        {
            var table = new IconButtonStyles { All = label };
            typeof(IconButtonStyles).GetProperty(kind.ToString())!.SetValue(table, new PartStyle { Elevation = 2 });
            table.Of(kind).Should().Be(new PartStyle { Role = TypeRole.Label, Elevation = 2 }, $"{kind}");
            foreach (var other in Enum.GetValues<IconButtonKind>().Where(other => other != kind))
                table.Of(other).Should().Be(label, $"{kind}'s member is not {other}'s");
            IconButtonStyles.Every(label).Of(kind).Should().BeSameAs(label);
        }

        foreach (var kind in Enum.GetValues<ChipKind>())
        {
            var table = new ChipStyles { All = label };
            typeof(ChipStyles).GetProperty(kind.ToString())!.SetValue(table, new PartStyle { Elevation = 2 });
            table.Of(kind).Should().Be(new PartStyle { Role = TypeRole.Label, Elevation = 2 }, $"{kind}");
            foreach (var other in Enum.GetValues<ChipKind>().Where(other => other != kind))
                table.Of(other).Should().Be(label, $"{kind}'s member is not {other}'s");
            ChipStyles.Every(label).Of(kind).Should().BeSameAs(label);
        }

        FluentActions.Invoking(() => new IconButtonStyles().Of((IconButtonKind)99)).Should().Throw<ArgumentOutOfRangeException>();
        FluentActions.Invoking(() => new ChipStyles().Of((ChipKind)99)).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Merge_GivesTheNearestLayerTheWholeTable()
    {
        var under = new ChipStyles { All = new PartStyle { Elevation = 1 }, Filter = new PartStyle { Elevation = 2, Opacity = 0.5f } };
        var over = new ChipStyles { All = new PartStyle { Elevation = 3 } };

        var merged = ChipStyles.Merge(under, over)!;

        merged.Of(ChipKind.Filter).Should().Be(new PartStyle { Elevation = 3, Opacity = 0.5f },
            "what the layer over states for every kind beats what the layer beneath states for one");
        merged.Of(ChipKind.Tag).Elevation.Should().Be(3);
        ChipStyles.Merge(null, over).Should().BeSameAs(over);
        ChipStyles.Merge(under, null).Should().BeSameAs(under);
    }

    [Fact]
    public void APartialSlot_IsLaidOverTheSdksRecipes()
    {
        var theme = Photon.With(iconButton: new IconButtonTheme
        {
            Container = new IconButtonStyles { Filled = new PartStyle { Shape = ShapeScale.Small } },
        });

        var filled = Container(new IconButton(new Icon(Icons.Plus), "Add", IconButtonKind.Filled), theme);
        var plain = Container(new IconButton(new Icon(Icons.Plus), "Add", IconButtonKind.Filled), Photon);

        filled.CornerRadius.Should().NotBe(plain.CornerRadius, "the slot's shape is read");
        filled.Background.Should().Be(plain.Background, "and the SDK's fill stands where the slot states none");
        filled.Width.Should().Be(plain.Width);
    }

    [Fact]
    public void AToggle_LaysItsSizesSelectedLook_ThenItsKinds()
    {
        var theme = Photon.With(iconButton: new IconButtonTheme
        {
            Controls = new ControlsTheme
            {
                Selected = new SizeStyles { Medium = new PartStyle { Shape = ShapeScale.Small, Elevation = 2 } },
            },
            Unselected = new IconButtonStyles { Standard = new PartStyle { Elevation = 1 } },
            Selected = new IconButtonStyles { Standard = new PartStyle { Elevation = 3 } },
        });
        IconButton Built(bool selected, bool toggles = true) => new(new Icon(Icons.Heart), "Favourite",
            selectedIcon: toggles ? new Icon(Icons.Check) : null) { Selected = selected };

        var on = Container(Built(true), theme);
        var off = Container(Built(false), theme);
        var plain = Container(Built(false, toggles: false), theme);

        on.CornerRadius.Should().NotBe(plain.CornerRadius, "the size's selected shape");
        on.Elevation.Should().Be(3, "the kind's selected look is laid over the size's");
        off.Elevation.Should().Be(1, "a toggle that is off takes the unselected look");
        off.CornerRadius.Should().Be(plain.CornerRadius);
        plain.Elevation.Should().NotBe(1, "a button that only acts takes neither");
    }

    [Fact]
    public void ADisabledChip_IsNeitherPressedNorRemoved_AndDims()
    {
        var removed = false;
        var chip = new Chip("Tokyo", ChipKind.Input, onRemove: () => removed = true, disabled: true);
        var box = (Box)chip.BuildContainedAlone(new ComponentContext(Photon));
        var remove = (Pressable)((Row)box.Child!).Children[^1];

        remove.Disabled.Should().BeTrue();
        remove.OnPressed.Should().BeNull();
        removed.Should().BeFalse();
        box.Style.Foreground.Should().Be(Photon.TextPrimary.WithOpacity(Photon.DisabledOpacity), "a disabled chip's ink is dimmed");
        box.Style.Background.Should().Be(Brush.Solid(Photon.SurfaceSubtle.WithOpacity(Photon.DisabledOpacity)));

        var filter = (Pressable)new Chip("Income", onPressed: () => { }, disabled: true)
            .BuildContainedAlone(new ComponentContext(Photon));
        filter.Disabled.Should().BeTrue();
        filter.OnPressed.Should().BeNull();
    }

    [Fact]
    public void AChipsSideLooks_GiveThePaddingTheirSideAlone()
    {
        var theme = Photon.With(chip: new ChipTheme
        {
            WithLeading = ChipStyles.Every(new PartStyle { Padding = new EdgeInsets(3, 99, 99, 99), Elevation = 2 }),
            WithRemove = ChipStyles.Every(new PartStyle { Padding = new EdgeInsets(99, 99, 5, 99) }),
        });
        BoxStyle Drawn(Chip chip) => ((Box)chip.BuildContainedAlone(new ComponentContext(theme))).Style;
        var avatar = new Icon(Icons.Person);

        Drawn(new Chip("Tokyo", ChipKind.Tag)).Padding.Should().Be(EdgeInsets.Symmetric(Space.S3, 0));
        var led = Drawn(new Chip("Tokyo", ChipKind.Tag, avatar: avatar));
        led.Padding.Should().Be(new EdgeInsets(3, 0, Space.S3, 0));
        led.Elevation.Should().Be(2, "the rest of the look is laid over whole");
        Drawn(new Chip("Tokyo", ChipKind.Input, onRemove: () => { })).Padding
            .Should().Be(new EdgeInsets(Space.S3, 0, 5, 0));
        Drawn(new Chip("Tokyo", ChipKind.Input, onRemove: () => { }, avatar: avatar)).Padding
            .Should().Be(new EdgeInsets(3, 0, 5, 0));
    }

    [Fact]
    public void TheChipsFactory_PassesDisabled()
    {
        var chip = Components.UI.Chip("Income", onPressed: () => { }, disabled: true, key: "k");

        chip.Disabled.Should().BeTrue();
        chip.Key.Should().Be("k");
        Components.UI.Chip("Income").Disabled.Should().BeFalse();
    }

    [Fact]
    public void AMidpointColour_CrossesTheBridge()
    {
        var theme = Photon.With(chip: new ChipTheme
        {
            Container = ChipStyles.Every(new PartStyle { Background = ColorRole.Subtle.MidpointWith(ColorRole.Base) }),
        });

        ThemeBridge.SerializeJson(theme).Should().Contain("\"mid\":{");
    }

    private static IEnumerable<string> Members(Type table) =>
        table.GetProperties().Where(p => p.PropertyType == typeof(PartStyle)).Select(p => p.Name);

    private static BoxStyle Container(IconButton button, IAppTheme theme) =>
        ((Box)((Pressable)button.BuildContainedAlone(new ComponentContext(theme))).Child).Style;
}
