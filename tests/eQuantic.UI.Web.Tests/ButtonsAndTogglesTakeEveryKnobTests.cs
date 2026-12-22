using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every knob of a pressable, a link, a button, an icon button, a checkbox, a chip and a segmented control is a
/// constructor parameter the factory mirrors (#2143), the factory tails of the pressable, the link, the checkbox and
/// the segmented control included (#2349). The factory hands them on by position, and most of them are booleans, so a
/// factory that passed two in each other's place would compile: each boolean here is given alone and every one of the
/// type is read back, with the defaults an initializer used to start from when none is given.
/// </summary>
public class ButtonsAndTogglesTakeEveryKnobTests
{
    private static readonly VisualNode Child = new Text("x");

    [Fact]
    public void APressable_TakesItsNineKnobs_EachFromItsOwnArgument()
    {
        var place = new TreePlace(2, 3, 5);

        var pressable = Components.UI.Pressable(Child, () => { }, label: "Open", selected: true, expanded: false,
            role: PressableRole.TreeItem, treePlace: place);

        pressable.Label.Should().Be("Open");
        (pressable.Selected, pressable.Expanded).Should().Be((true, false));
        pressable.Role.Should().Be(PressableRole.TreeItem);
        pressable.TreePlace.Should().Be(place);

        Flags(Components.UI.Pressable(Child)).Should().Be((false, true, false, false),
            "a pressable takes the focus unless told not to");
        Flags(Components.UI.Pressable(Child, disabled: true)).Should().Be((true, true, false, false));
        Flags(Components.UI.Pressable(Child, canRequestFocus: false)).Should().Be((false, false, false, false));
        Flags(Components.UI.Pressable(Child, initialFocus: true)).Should().Be((false, true, true, false));
        Flags(Components.UI.Pressable(Child, mixed: true)).Should().Be((false, true, false, true));

        var plain = Components.UI.Pressable(Child);
        plain.OnPressed.Should().BeNull();
        plain.Label.Should().BeNull();
        (plain.Selected, plain.Expanded).Should().Be(((bool?)null, (bool?)null), "it neither toggles nor opens anything");
        plain.Role.Should().Be(PressableRole.Button);
        plain.TreePlace.Should().BeNull();
    }

    [Fact]
    public void ALink_TakesItsFourKnobs_EachFromItsOwnArgument()
    {
        Components.UI.Link("/docs", Child, label: "Docs").Label.Should().Be("Docs");
        Components.UI.Link("/docs", Child).Label.Should().BeNull();

        Flags(Components.UI.Link("/docs", Child)).Should().Be((false, false, false));
        Flags(Components.UI.Link("/docs", Child, current: true)).Should().Be((true, false, false));
        Flags(Components.UI.Link("/docs", Child, opensBeside: true)).Should().Be((false, true, false));
        Flags(Components.UI.Link("/docs", Child, keepsPosition: true)).Should().Be((false, false, true));
    }

    [Fact]
    public void AButton_TakesItsFourKnobs_EachFromItsOwnArgument()
    {
        Flags(Components.UI.Button("Save")).Should().Be((false, false, false, false));
        Flags(Components.UI.Button("Save", disabled: true)).Should().Be((true, false, false, false));
        Flags(Components.UI.Button("Save", expand: true)).Should().Be((false, true, false, false));
        Flags(Components.UI.Button("Save", initialFocus: true)).Should().Be((false, false, true, false));
        Flags(Components.UI.Button("Save", loading: true)).Should().Be((false, false, false, true));
    }

    [Fact]
    public void AnIconButton_TakesDisabledAndSelected_EachFromItsOwnArgument()
    {
        Flags(Components.UI.IconButton(Child, "Like")).Should().Be((false, false));
        Flags(Components.UI.IconButton(Child, "Like", disabled: true)).Should().Be((true, false));
        Flags(Components.UI.IconButton(Child, "Like", selected: true)).Should().Be((false, true));
    }

    [Fact]
    public void ACheckbox_TakesItsFourKnobs_EachFromItsOwnArgument()
    {
        Components.UI.Checkbox(true, label: "I accept").Label.Should().Be("I accept");
        Components.UI.Checkbox(true).Label.Should().BeNull();

        Flags(Components.UI.Checkbox(true)).Should().Be((false, false, false));
        Flags(Components.UI.Checkbox(true, disabled: true)).Should().Be((true, false, false));
        Flags(Components.UI.Checkbox(true, error: true)).Should().Be((false, true, false));
        Flags(Components.UI.Checkbox(true, indeterminate: true)).Should().Be((false, false, true));
    }

    [Fact]
    public void AChip_TakesItsVariant()
    {
        Components.UI.Chip("Paid", ChipKind.Tag, variant: Variant.Success).Variant.Should().Be(Variant.Success);
        Components.UI.Chip("Paid").Variant.Should().Be(Variant.Secondary);
    }

    [Fact]
    public void ASegmentedControl_TakesItsThreeKnobs_EachFromItsOwnArgument()
    {
        Look(Components.UI.SegmentedControl(["a", "b"], 0)).Should().Be((true, SizeVariant.Medium, false),
            "its segments share the width unless told not to");
        Look(Components.UI.SegmentedControl(["a", "b"], 0, stretch: false)).Should().Be((false, SizeVariant.Medium, false));
        Look(Components.UI.SegmentedControl(["a", "b"], 0, size: SizeVariant.Small)).Should().Be((true, SizeVariant.Small, false));
        Look(Components.UI.SegmentedControl(["a", "b"], 0, disabled: true)).Should().Be((true, SizeVariant.Medium, true));
    }

    private static (bool Disabled, bool CanRequestFocus, bool InitialFocus, bool Mixed) Flags(Pressable pressable) =>
        (pressable.Disabled, pressable.CanRequestFocus, pressable.InitialFocus, pressable.Mixed);

    private static (bool Current, bool OpensBeside, bool KeepsPosition) Flags(Link link) =>
        (link.Current, link.OpensBeside, link.KeepsPosition);

    private static (bool Disabled, bool Expand, bool InitialFocus, bool Loading) Flags(Button button) =>
        (button.Disabled, button.Expand, button.InitialFocus, button.Loading);

    private static (bool Disabled, bool Selected) Flags(IconButton button) => (button.Disabled, button.Selected);

    private static (bool Disabled, bool Error, bool Indeterminate) Flags(Checkbox checkbox) =>
        (checkbox.Disabled, checkbox.Error, checkbox.Indeterminate);

    private static (bool Stretch, SizeVariant Size, bool Disabled) Look(SegmentedControl control) =>
        (control.Stretch, control.Size, control.Disabled);
}
