using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The line somebody types in is drawn whole and the field is a window onto it, so it is asked for with no width at all,
/// written as the contract writes it: <see cref="float.PositiveInfinity"/>. The widest float is a width, and a shell that
/// makes a whole number of it gets whatever the machine answers. On an x64 Android it answered less than one pixel, and
/// every field drew "…" in the place of what was typed.
/// </summary>
public class ALineBeingEditedHasNoWidthTests
{
    private const string Words = "Field guide";

    /// <summary>The width each text was asked for at, in order. It measures as it draws, 8dp a character.</summary>
    private sealed class Recorder : ITextRasterizer
    {
        public List<(string Text, float MaxWidth, float Scale)> Asked { get; } = [];

        private readonly FixedWidthRasterizer _glyphs = new();

        public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines,
            float scale, TextAlignment align)
        {
            Asked.Add((content, maxWidth, scale));
            return _glyphs.Rasterize(content, style, typeScale, maxWidth, maxLines, scale, align);
        }
    }

    private static (PhotonHost Host, Recorder Asked) Open(string words = Words, int lines = 1)
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        page.Add(new Box(new BoxStyle { Width = 140, Transform = Transform2D.Scale(1.5f) }, new TextEntry(words, _ => { }, lines: lines)));
        var asked = new Recorder();
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 200) { TextRasterizer = asked };
        host.RenderFrame(new DisplayListBuilder());
        return (host, asked);
    }

    /// <summary>At rest the field cuts its text at its own edge, so the width it asks for is a real one.</summary>
    [Fact]
    public void AtRest_AFieldAsksForItsOwnWidth()
    {
        var (_, asked) = Open();

        asked.Asked.Should().NotBeEmpty().And.OnlyContain(a => a.MaxWidth > 0 && a.MaxWidth <= 140);
    }

    /// <summary>A field of several lines breaks its text itself, so no line of it is broken again, nor cut.</summary>
    [Fact]
    public void InAFieldOfSeveralLines_EachIsAskedForWithNoWidth()
    {
        var (host, asked) = Open("One\ntwo", lines: 2);
        var field = host.LastFrame!.TextRegions.Single().Bounds;
        host.PressDown(field.Center.X, field.Center.Y);
        host.PressUp(field.Center.X, field.Center.Y);

        host.RenderFrame(new DisplayListBuilder());

        asked.Asked.Select(a => a.Text).Should().Contain(["One", "two"]);
        asked.Asked.Should().OnlyContain(a => float.IsPositiveInfinity(a.MaxWidth), "its lines are already broken");
    }

    /// <summary>The text at the scale it is measured at and at the one it is drawn at, the text before the caret, and the
    /// place the platform's candidate window opens at.</summary>
    [Fact]
    public void WhileItIsEdited_TheLineIsAskedForWithNoWidth()
    {
        var (host, asked) = Open();
        var field = host.LastFrame!.TextRegions.Single().Bounds;
        host.PressDown(field.Center.X, field.Center.Y);
        host.PressUp(field.Center.X, field.Center.Y);
        host.KeyDown("End");
        host.KeyDown("ArrowLeft");
        asked.Asked.Clear();

        host.RenderFrame(new DisplayListBuilder());
        host.CaretRect().Should().NotBeNull();

        asked.Asked.Select(a => (a.Text, a.Scale)).Should().Contain((Words, 1f)).And.Contain((Words, 1.5f))
            .And.Contain((Words[..^1], 1f), "the caret stands after all but the last letter");
        asked.Asked.Should().OnlyContain(a => float.IsPositiveInfinity(a.MaxWidth), "a line being edited has no width to wrap at");
    }
}
