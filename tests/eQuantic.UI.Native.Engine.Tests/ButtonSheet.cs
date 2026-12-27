using System.Text;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Testing;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>The states a button's look is drawn in, each through <see cref="Simulated"/> or the component's own flag.</summary>
public enum ButtonLook
{
    Rest,
    Hovered,
    Focused,
    Pressed,
    Disabled,
}

/// <summary>
/// A column of controls, one per kind (buttons, and #2997's icon buttons and chips), drawn in one state on both targets: what the web lowers (the markup and the rules,
/// as text) and what Photon's reference backend paints (a PNG), the two goldens of #2568's proof, and the reads the
/// assertions beside them are made from: a button's fill as the web writes it and as Photon composites it.
/// </summary>
/// <remarks>The first <c>anchored</c> controls are found by name, all of them where it is not stated.
/// A sheet of buttons of one height reads it from <c>Row</c>; a sheet of buttons of several sizes states its
/// canvas, <paramref name="width"/> by <paramref name="height"/>, and each row hugs its button.</remarks>
internal sealed class ButtonSheet(IAppTheme theme, IReadOnlyList<(string Name, Func<bool, VisualNode> Make)> kinds, ButtonLook look,
    float width = 220, float? height = null, float gap = 8, ThemeMode mode = ThemeMode.Light, int? anchored = null)
{
    private const float Row = 44;

    private float Height => height ?? 2 * gap + kinds.Count * Row;

    /// <summary>One control of the sheet: the component in the state the sheet is drawn in. A state is simulated around a
    /// component, so the control sees it as a real pointer, focus or press would show it; disabled is the component's.</summary>
    public VisualNode Cell(int index) => look switch
    {
        ButtonLook.Hovered => new Simulated(SimulatedState.Hovered, kinds[index].Make(false)),
        ButtonLook.Focused => new Simulated(SimulatedState.Focused, kinds[index].Make(false)),
        ButtonLook.Pressed => new Simulated(SimulatedState.Pressed | SimulatedState.Hovered, kinds[index].Make(false)),
        ButtonLook.Disabled => kinds[index].Make(true),
        _ => kinds[index].Make(false),
    };

    private VisualNode Page()
    {
        var column = new Column(gap: gap) { Padding = EdgeInsets.All(gap), Width = SizeValue.Fill };
        for (var i = 0; i < kinds.Count; i++)
        {
            var row = new Row { Height = height is null ? Row - gap : SizeValue.Hug, Cross = CrossAlign.Center };
            row.Add(Cell(i));
            column.Add(row);
        }
        return column;
    }

    /// <summary>The sheet as the web lowers it: the markup and the rules a line each, so a pin is read as a diff.</summary>
    public string Web()
    {
        using var tester = new ComponentTester(theme, width: width);
        tester.Pump(Page());
        var text = new StringBuilder("### web\n");
        text.Append(tester.Html.Replace("><", ">\n<", StringComparison.Ordinal)).Append('\n');
        text.Append("### css\n");
        var css = tester.Css.Replace("}", "}\n", StringComparison.Ordinal);
        text.Append(css.EndsWith('\n') ? css : css + "\n");
        return text.ToString();
    }

    /// <summary>The rules the web writes for one button of the sheet, alone.</summary>
    public string WebCss(int index)
    {
        using var tester = new ComponentTester(theme, width: width);
        tester.Pump(Cell(index));
        return tester.Css;
    }

    /// <summary>What Photon's reference backend paints for the sheet, in its mode: its width, its height and its
    /// pixels.</summary>
    public SheetPixels Photon()
    {
        var tester = new PhotonTester(theme, width: width, height: Height, mode: mode);
        tester.Pump(Page());
        var pixels = tester.ReadPixelsSrgb();
        var anchors = kinds.Take(anchored ?? kinds.Count).Select(kind => tester.Find(kind.Name).Bounds).ToList();
        tester.Dispose();
        return new SheetPixels((int)MathF.Ceiling(width), (int)MathF.Ceiling(Height), pixels, anchors);
    }
}

/// <summary>The pixels of a sheet and where each button lies on it.</summary>
internal sealed record SheetPixels(int Width, int Height, byte[] Pixels, IReadOnlyList<Rect> Buttons)
{
    /// <summary>The colour at a point, in sRGB, opaque.</summary>
    public Color At(int x, int y)
    {
        var i = (y * Width + x) * 4;
        return Color.FromRgba(Pixels[i], Pixels[i + 1], Pixels[i + 2], Pixels[i + 3]);
    }

    /// <summary>The page, beside the buttons: what a translucent fill is composited over.</summary>
    public Color Page => At(2, 2);

    /// <summary>The colour just inside button <paramref name="index"/>, on its left edge, level with its middle: a point
    /// that is the container's and neither the label's nor a corner's.</summary>
    public Color Inside(int index)
    {
        var bounds = Buttons[index];
        return At((int)(bounds.X + 5), (int)(bounds.Y + bounds.Height / 2));
    }
}
