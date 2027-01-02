using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Email.Tests;

/// <summary>The plain text says each thing once, and nothing that is there for the eye alone (#3442).</summary>
public class PlainTextReadsOnceTests
{
    private static string Text(VisualNode node) => EmailRenderer.Render(node, PhotonTheme.Instance).PlainText;

    private static string Run(string label, string destination) =>
        Text(new Text("", spans: [new TextRun("Write to "), new TextRun(label) { Destination = destination }, new TextRun(".")]));

    [Theory]
    [InlineData("ana@example.com", "mailto:ana@example.com")]
    [InlineData("Ana@example.com", "mailto:ana@example.com")]
    [InlineData("ana@example.com", "mailto:ana%40example.com?subject=Re%3A%20Hello")]
    [InlineData("https://example.com/a", "https://example.com/a")]
    public void AnAddressThatIsItsOwnLabelIsSaidOnce(string label, string destination)
    {
        Run(label, destination).Should().Be($"Write to {label}.");
        Text(new Link(destination, new Text(label))).Should().Be(label);
    }

    [Theory]
    [InlineData("Ana", "mailto:ana@example.com")]
    [InlineData("example.com", "https://example.com/a")]
    [InlineData("https://example.com/invite/abc", "https://example.com/invite/aBC")]
    public void AnyOtherLabelKeepsItsAddress(string label, string destination)
    {
        Run(label, destination).Should().Be($"Write to {label} ({destination}).");
        Text(new Link(destination, new Text(label))).Should().Be($"{label}: {destination}");
    }

    /// <summary>The initials in place of a picture: no line of theirs, and no empty one where they were.</summary>
    [Fact]
    public void WhatIsDrawnForTheEyeAloneIsNotSaid()
    {
        var column = new Column(gap: 12);
        column.Add(new Text("Welcome"));
        column.Add(new Box(new BoxStyle { Width = 60, Height = 60 }, new Text("AR", excludeFromSemantics: true)));
        column.Add(new Image("https://example.com/line.png", 60, 2));
        column.Add(new Text("Ana Ramos wrote to you"));

        Text(column).Should().Be("Welcome\n\nAna Ramos wrote to you");
    }
}
