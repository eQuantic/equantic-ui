using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>A node's first Photon frame under <see cref="MaterialTheme"/>, and the text it draws in one colour.</summary>
internal static class MaterialFrame
{
    public static DrawCommand[] Of(VisualNode node, float width = 400, float height = 300)
    {
        var builder = new DisplayListBuilder();
        new PhotonHost(node, MaterialTheme.Instance, TestSettings.Light, width, height)
        {
            TextRasterizer = new FixedWidthRasterizer(),
        }.RenderFrame(builder);
        return Seen(builder.Build().Commands.ToArray());
    }

    /// <summary>What a frame shows: the commands of a layer drawn at no opacity are left out.</summary>
    private static DrawCommand[] Seen(DrawCommand[] commands)
    {
        var seen = new List<DrawCommand>(commands.Length);
        var layers = new System.Collections.Generic.Stack<bool>();
        var hidden = 0;
        foreach (var command in commands)
        {
            if (command.Kind == DrawCommandKind.BeginLayer)
            {
                var clear = command.StrokeWidth <= 0;
                layers.Push(clear);
                if (clear) hidden++;
            }
            if (hidden == 0) seen.Add(command);
            if (command.Kind == DrawCommandKind.EndLayer && layers.Pop()) hidden--;
        }
        return [.. seen];
    }

    /// <summary>Where the text of <paramref name="ink"/> lies: the union of its runs whose middle is inside
    /// <paramref name="within"/> (a raised label's line sits above the container's top, so its middle is on it) and under
    /// <paramref name="below"/>.</summary>
    public static Rect Words(DrawCommand[] commands, Color ink, Rect within, float below = float.MinValue)
    {
        var runs = commands.Where(c => c.Glyphs && c.Paint.Color == ink)
            .Select(c => c.Transform.TransformBounds(c.Shape.Rect))
            .Where(run => run.Y + run.Height / 2 >= within.Y - 0.5f && run.Y + run.Height / 2 <= within.Y + within.Height
                && run.Y >= below)
            .ToArray();
        runs.Should().NotBeEmpty($"text of {ink} is drawn in {within}");
        var left = runs.Min(r => r.X);
        var top = runs.Min(r => r.Y);
        return new Rect(left, top, runs.Max(r => r.X + r.Width) - left, runs.Max(r => r.Y + r.Height) - top);
    }
}
