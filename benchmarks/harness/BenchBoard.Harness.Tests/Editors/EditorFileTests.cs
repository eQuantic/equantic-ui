using BenchBoard.Data;
using BenchBoard.Harness.Editors;

namespace BenchBoard.Harness.Tests.Editors;

/// <summary>What each gesture has to leave, worked out from the file: the check before a run is only as good as this.</summary>
public sealed class EditorFileTests
{
    [Fact]
    public void AStateIsReadAsThePagesWriteIt()
    {
        // FNV-1a of 'a', a line break and 'b', as page.js works it out.
        var state = EditorState.Of(["a", "b"], 1, 1);

        Assert.Equal("lines=2 length=3 hash=28e4c710 caret=1:1 carets=1", state.ToString());
        Assert.Equal(state, EditorState.Parse($" {state}\n"));
        Assert.Throws<FormatException>(() => EditorState.Parse("lines=2"));
    }

    [Fact]
    public void EveryDocumentHasWhatTheGesturesAreSeenBy()
    {
        foreach (var name in EditorDocuments.Names)
        {
            var file = new EditorFile(name);
            var text = new EditorDocuments().Of(name);

            // Nothing typed is in the file already, or a key would be seen before it was pressed.
            Assert.DoesNotContain("z", text);
            Assert.Contains("value", text);
            Assert.DoesNotMatch(@"\bamount\b", text);
            foreach (var landmark in new[] { file.First, file.Last, file.MiddleLandmark, file.CaretsLandmark })
                Assert.Single(text.Split('\n'), line => line == landmark);
        }
    }

    [Fact]
    public void WhatAGestureLeavesIsWorkedOutFromTheText()
    {
        var file = new EditorFile("1000");
        var lines = new EditorDocuments().Of("1000").Split('\n');

        Assert.Equal("", lines[500]);
        Assert.Equal((500, EditorFile.Typed.Length), (file.WithTheText.Line, file.WithTheText.Column));
        Assert.Equal(file.Opened.Length + EditorFile.Typed.Length, file.WithTheText.Length);
        Assert.Equal(file.Opened.Length + 100 * EditorFile.TypedAtEveryCaret.Length, file.WithCaretsTyped.Length);
        Assert.Equal((599, 3, 100), (file.WithCaretsTyped.Line, file.WithCaretsTyped.Column, file.WithCaretsTyped.Carets));
        Assert.False(file.Replaced.HasTheTextOf(file.Opened));
        Assert.True(file.WithCarets.HasTheTextOf(file.Opened));
    }

    [Fact]
    public void AViewIsFoundByTheLinesItShows()
    {
        var file = new EditorFile("1000");
        var lines = new EditorDocuments().Of("1000").Split('\n');

        // A blank line is drawn as a space by one editor and as nothing by another.
        Assert.Equal(480, file.LineOf(lines.Skip(480).Take(28).Select(line => line.Length == 0 ? " " : line).ToArray()));
        Assert.Null(file.LineOf(["no such line"]));
    }
}
