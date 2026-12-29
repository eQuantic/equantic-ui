using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every knob of a draggable, an adjustable, a stepper, a calendar and the pickers is a constructor parameter the
/// factory mirrors (#2144, #2149), the adjustable's and the pickers' factory tails included (#2349). The factory hands
/// them on by position, so a factory that passed two of the same type in each other's place would compile: each knob
/// here gets a value no other one has, and each is read back, with the defaults an initializer used to start from when
/// none is given. A picker is kept across its parent's rebuilds, so its knobs are read again after a second config.
/// </summary>
public class PickersSteppersAndGesturesTakeEveryKnobTests
{
    private static readonly VisualNode Child = new Text("x");

    [Fact]
    public void ADraggable_TakesItsSevenKnobs_EachFromItsOwnArgument()
    {
        Action<float> moved = _ => { };

        var drag = Components.UI.Draggable(Child, axis: DragAxis.Horizontal, min: -96, max: 48, restOffset: -12,
            onMoved: moved, normalized: true, follows: false);

        drag.Axis.Should().Be(DragAxis.Horizontal);
        (drag.Min, drag.Max, drag.RestOffset).Should().Be((-96f, 48f, -12f));
        drag.OnMoved.Should().BeSameAs(moved);
        (drag.Normalized, drag.Follows).Should().Be((true, false));

        var plain = Components.UI.Draggable(Child);
        plain.Axis.Should().Be(DragAxis.Vertical);
        (plain.Min, plain.Max, plain.RestOffset).Should().Be((0f, 0f, 0f));
        plain.OnMoved.Should().BeNull();
        (plain.Normalized, plain.Follows).Should().Be((false, true), "a draggable follows the finger unless told not to");
    }

    [Fact]
    public void AnAdjustable_TakesItsFiveKnobs_TheLabelAndItsFourTailKnobs()
    {
        var value = new RangeValue(3, 0, 10);

        var adjustable = Components.UI.Adjustable(Child, _ => { }, value, AdjustableRole.Separator, "three",
            DragAxis.Vertical, "Volume");

        adjustable.Value.Should().Be(value);
        adjustable.Role.Should().Be(AdjustableRole.Separator);
        adjustable.ValueText.Should().Be("three");
        adjustable.Axis.Should().Be(DragAxis.Vertical);
        adjustable.Label.Should().Be("Volume");

        var plain = Components.UI.Adjustable(Child, _ => { });
        plain.Value.Should().BeNull();
        plain.Role.Should().Be(AdjustableRole.Slider);
        plain.ValueText.Should().BeNull();
        plain.Axis.Should().Be(DragAxis.Horizontal);
        plain.Label.Should().BeEmpty();
    }

    [Fact]
    public void AStepper_TakesItsSevenKnobs_EachFromItsOwnArgument()
    {
        var stepper = Components.UI.Stepper(5, min: 2, max: 9, step: 3, size: SizeVariant.Small, disabled: true,
            suffix: "GB", label: "Disk");

        (stepper.Min, stepper.Max, stepper.Step).Should().Be((2, 9, 3));
        stepper.Size.Should().Be(SizeVariant.Small);
        stepper.Disabled.Should().BeTrue();
        (stepper.Suffix, stepper.Label).Should().Be(("GB", "Disk"));

        var plain = Components.UI.Stepper(5);
        (plain.Min, plain.Max, plain.Step).Should().Be((int.MinValue, int.MaxValue, 1));
        plain.Size.Should().BeNull("the theme says the default size (#2570)");
        plain.Disabled.Should().BeFalse();
        (plain.Suffix, plain.Label).Should().Be(("", ""));
    }

    [Fact]
    public void ThePickers_TakeTitleHiddenAndDisabled_EachFromItsOwnArgument()
    {
        // One true at a time, so the two booleans swapped are seen.
        Look(Components.UI.DatePicker(titleHidden: true)).Should().Be((true, false));
        Look(Components.UI.DatePicker(disabled: true)).Should().Be((false, true));
        Look(Components.UI.DatePicker()).Should().Be((false, false));

        Look(Components.UI.DateTimePicker(titleHidden: true)).Should().Be((true, false));
        Look(Components.UI.DateTimePicker(disabled: true)).Should().Be((false, true));

        Look(Components.UI.Select(["a"], semanticLabel: "Pick", titleHidden: true)).Should().Be((true, false));
        Look(Components.UI.Select(["a"], disabled: true)).Should().Be((false, true));

        Components.UI.TimePicker(disabled: true).Disabled.Should().BeTrue();
        Components.UI.TimePicker().Disabled.Should().BeFalse();

        Components.UI.Calendar(label: "Birthday").Label.Should().Be("Birthday");
        Components.UI.Calendar().Label.Should().BeNull("the grid then names itself by the month on screen");
    }

    [Fact]
    public void APicker_KeptAcrossItsParentsRebuilds_TakesTheKnobsOfItsNextConfig()
    {
        var date = new DatePicker();
        date.AdoptConfig(new DatePicker(titleHidden: true, disabled: true));
        Look(date).Should().Be((true, true));
        date.AdoptConfig(new DatePicker());
        Look(date).Should().Be((false, false), "a knob the next config leaves out goes back to its default");

        var moment = new DateTimePicker();
        moment.AdoptConfig(new DateTimePicker(titleHidden: true, disabled: true));
        Look(moment).Should().Be((true, true));

        var select = new Select(["a"]);
        select.AdoptConfig(new Select(["a"], semanticLabel: "Pick", titleHidden: true, disabled: true));
        Look(select).Should().Be((true, true));

        var time = new TimePicker();
        time.AdoptConfig(new TimePicker(disabled: true));
        time.Disabled.Should().BeTrue();

        var calendar = new Calendar();
        calendar.AdoptConfig(new Calendar(label: "Birthday"));
        calendar.Label.Should().Be("Birthday");
    }

    private static (bool TitleHidden, bool Disabled) Look(DatePicker picker) => (picker.TitleHidden, picker.Disabled);

    private static (bool TitleHidden, bool Disabled) Look(DateTimePicker picker) => (picker.TitleHidden, picker.Disabled);

    private static (bool TitleHidden, bool Disabled) Look(Select select) => (select.TitleHidden, select.Disabled);
}
