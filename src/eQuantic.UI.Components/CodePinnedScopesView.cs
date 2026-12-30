using System;
using System.Collections.Generic;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// Draws the lines an editor pins over its code (#1126). They are inside the scroll view that moves the code, at the top of
/// what it holds and with no height of their own, so they take none of its room, stay at its top as it scrolls, and leave it
/// the wheel that turns over them.
/// </summary>
internal static class CodePinnedScopesView
{
    /// <summary>How far down the view <paramref name="lines"/> reach: the innermost is always the lowest.</summary>
    internal static float HeightOf(IReadOnlyList<CodePinnedLine> lines, float lineHeight) =>
        lines.Count == 0 ? 0 : lines[lines.Count - 1].Top + lineHeight;

    /// <summary>What is in sight of <paramref name="shown"/>, the stretch of the code a window shows, once what is pinned
    /// covers it down to <paramref name="clearTop"/>: a note leaves with the line it belongs to there too.</summary>
    internal static Rect ClearOf(Rect shown, float clearTop)
    {
        var top = MathF.Max(shown.Top, clearTop);
        return new Rect(shown.X, top, shown.Width, MathF.Max(0, shown.Bottom - top));
    }

    /// <summary>
    /// <paramref name="lines"/> as <paramref name="block"/> draws them, with the code <paramref name="scrolled"/> across, and a
    /// hairline under the last. A press on one is <paramref name="pressed"/>'s. They are out of what a screen reader reads:
    /// each is a line of the code, which it reads whole, and the keyboard goes to a name by the go-to field.
    /// </summary>
    internal static VisualNode Build(ComponentContext context, CodeBlock block, IReadOnlyList<CodePinnedLine> lines,
        float lineHeight, float scrolled, Action<int> pressed)
    {
        var layer = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fixed(0) };
        if (lines.Count > 0)
            layer.Add(new Positioned(new Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Height = 1,
                Background = block.OnSurface(context.Theme.BorderStrong),
            }), top: HeightOf(lines, lineHeight), start: 0, end: 0));
        // The innermost first, under the ones around it: its scope's end pushes it up behind them.
        for (var i = lines.Count - 1; i >= 0; i--)
        {
            var line = lines[i].Line;
            layer.Add(new Positioned(new Pressable(block.PinnedLine(context, line, scrolled), () => pressed(line), canRequestFocus: false),
                top: lines[i].Top, start: 0, end: 0));
        }
        return new Pinned(new ExcludeSemantics(layer));
    }
}
