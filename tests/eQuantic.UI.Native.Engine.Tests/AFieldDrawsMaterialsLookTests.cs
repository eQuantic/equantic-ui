using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// MATERIAL'S TWO TEXT FIELDS, DRAWN (#815): under <see cref="MaterialTheme"/> a field is Material's filled field, and with
/// <see cref="MaterialFields.Outlined"/> as its style the outlined one, in each state: the container's fill, the indicator
/// or the outline (its colour and width) and the label (its colour, size and place), read from a Photon frame. The values
/// are <c>FilledTextFieldTokens.kt</c>'s and <c>OutlinedTextFieldTokens.kt</c>'s at 41.1.19, the places Compose's
/// <c>TextFieldImpl.kt</c>'s: the label rests in the middle of the 56dp container and is raised to 8 under its top, or onto
/// its top edge where it is cut out.
/// </summary>
public class AFieldDrawsMaterialsLookTests
{
    private static readonly IAppTheme M = MaterialTheme.Instance;

    private static MaterialColorRoles Roles => M.Value<MaterialColorRoles>();

    /// <summary>A state a field is drawn in.</summary>
    public enum Cell
    {
        Rest,
        Hovered,
        Focused,
        HoveredFocused,
        Populated,
        Error,
        ErrorHovered,
        ErrorFocused,
        Disabled,
    }

    private sealed record Look(ColorToken? Fill, ColorToken Line, float Width, ColorToken Label, bool Raised);

    private static Look Filled(Cell cell) => cell switch
    {
        Cell.Rest => new(Roles.SurfaceContainerHighest, Roles.OnSurfaceVariant, 1, Roles.OnSurfaceVariant, false),
        Cell.Hovered => new(Roles.SurfaceContainerHighest, Roles.OnSurface, 1, Roles.OnSurfaceVariant, false),
        Cell.Focused or Cell.HoveredFocused => new(Roles.SurfaceContainerHighest, Roles.Primary, 2, Roles.Primary, true),
        Cell.Populated => new(Roles.SurfaceContainerHighest, Roles.OnSurfaceVariant, 1, Roles.OnSurfaceVariant, true),
        Cell.Error => new(Roles.SurfaceContainerHighest, Roles.Error, 1, Roles.Error, false),
        Cell.ErrorHovered => new(Roles.SurfaceContainerHighest, Roles.OnErrorContainer, 1, Roles.OnErrorContainer, false),
        Cell.ErrorFocused => new(Roles.SurfaceContainerHighest, Roles.Error, 2, Roles.Error, true),
        _ => new(Roles.OnSurface.WithOpacity(0.04f), Roles.OnSurface.WithOpacity(0.38f), 1,
            Roles.OnSurface.WithOpacity(0.38f), false),
    };

    private static Look Outlined(Cell cell) => cell switch
    {
        Cell.Rest => new(null, Roles.Outline, 1, Roles.OnSurfaceVariant, false),
        Cell.Hovered => new(null, Roles.OnSurface, 1, Roles.OnSurface, false),
        Cell.Focused or Cell.HoveredFocused => new(null, Roles.Primary, 3, Roles.Primary, true),
        Cell.Populated => new(null, Roles.Outline, 1, Roles.OnSurfaceVariant, true),
        Cell.Error => new(null, Roles.Error, 1, Roles.Error, false),
        Cell.ErrorHovered => new(null, Roles.OnErrorContainer, 1, Roles.OnErrorContainer, false),
        Cell.ErrorFocused => new(null, Roles.Error, 3, Roles.Error, true),
        _ => new(null, Roles.OnSurface.WithOpacity(0.12f), 1, Roles.OnSurface.WithOpacity(0.38f), false),
    };

    private static Color Light(ColorToken token) => token.Resolve(ThemeMode.Light, ContrastLevel.Standard);

    internal static VisualNode Field(Cell cell, bool outlined)
    {
        var error = cell is Cell.Error or Cell.ErrorHovered or Cell.ErrorFocused;
        VisualNode field = new TextInput(cell == Cell.Populated ? "Ada" : "", _ => { }, title: "Name",
            error: error ? new Text("Required") : null, style: outlined ? MaterialFields.Outlined : null,
            disabled: cell == Cell.Disabled);
        return cell switch
        {
            Cell.Hovered or Cell.ErrorHovered => new Simulated(SimulatedState.Hovered, field),
            Cell.Focused or Cell.ErrorFocused => new Simulated(SimulatedState.Focused, field),
            Cell.HoveredFocused => new Simulated(SimulatedState.Hovered | SimulatedState.Focused, field),
            _ => field,
        };
    }

    public static TheoryData<bool, Cell> Cells()
    {
        var cells = new TheoryData<bool, Cell>();
        foreach (var outlined in new[] { false, true })
            foreach (var cell in Enum.GetValues<Cell>()) cells.Add(outlined, cell);
        return cells;
    }

    [Theory]
    [MemberData(nameof(Cells))]
    public void TheContainerTheLineAndTheLabel_AreTheTokens(bool outlined, Cell cell)
    {
        var expected = outlined ? Outlined(cell) : Filled(cell);
        var commands = MaterialFrame.Of(Field(cell, outlined));

        var lines = commands.Where(c => c.Kind == DrawCommandKind.Border && c.Paint.Color.A > 0).ToArray();
        lines.Should().ContainSingle("the field draws one line, the indicator or the outline");
        var line = lines[0];
        var border = line.Border!.Value;
        line.Paint.Color.Should().Be(Light(expected.Line));
        border.Widths.Should().Be(outlined
            ? EdgeInsets.All(expected.Width)
            : new EdgeInsets(0, 0, 0, expected.Width));

        var container = line.Transform.TransformBounds(line.Shape.Rect);
        container.Width.Should().BeApproximately(400, 0.5f);
        container.Height.Should().BeApproximately(56, 0.5f);

        var fills = commands.Where(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color.A > 0).ToArray();
        if (expected.Fill is { } fill)
        {
            var drawn = fills.Should().Contain(c => c.Paint.Color == Light(fill)).Subject;
            drawn.Transform.TransformBounds(drawn.Shape.Rect).Should().Be(container);
            drawn.Shape.Radii.Should().Be(new CornerRadii(4, 4, 0, 0), "the filled field rounds its top alone");
        }
        else
        {
            fills.Should().BeEmpty("the outlined field fills nothing");
            line.Shape.Radii.Should().Be(new CornerRadii(4));
        }

        // The label, by its colour, over the container and not the supporting line under it.
        var label = MaterialFrame.Words(commands, Light(expected.Label), within: container);
        var height = expected.Raised ? 16 : 24;
        var top = expected.Raised ? outlined ? -8 : 8 : 16;
        label.Height.Should().BeApproximately(height, 0.5f, "BodySmall raised and BodyLarge at rest");
        (label.Y - container.Y).Should().BeApproximately(top, 0.5f);
        (label.X - container.X).Should().BeApproximately(16, 0.5f);
    }

    [Theory]
    [InlineData(false, false, 24)]
    [InlineData(false, true, 24)]
    [InlineData(true, false, 16)]
    [InlineData(true, true, 16)]
    public void TheValue_IsOnSurfaceInBodyLarge(bool outlined, bool disabled, float top)
    {
        var field = new TextInput("Ada", _ => { }, title: "Name", style: outlined ? MaterialFields.Outlined : null,
            disabled: disabled);
        var commands = MaterialFrame.Of(field);
        var ink = disabled ? Roles.OnSurface.WithOpacity(0.38f) : Roles.OnSurface;
        var whole = new Rect(0, 0, 400, 56);

        // A disabled label wears the value's colour, and so does the empty line that holds a filled field's raised label's
        // place, so the value is read under where the raised label lies.
        var value = MaterialFrame.Words(commands, Light(ink), whole, below: outlined ? 0 : 20);

        value.Y.Should().BeApproximately(top, 0.5f);
        value.Height.Should().BeApproximately(24, 0.5f);
        value.X.Should().BeApproximately(16, 0.5f);
    }
}
