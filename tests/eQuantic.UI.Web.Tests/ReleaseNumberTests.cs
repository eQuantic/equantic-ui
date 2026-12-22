using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

public class ReleaseNumberTests
{
    [Theory]
    [InlineData("0.2.0-preview.9", "0.2.0-preview.10")]
    [InlineData("0.2.0-preview.80", "0.3.0-preview.1")]
    [InlineData("v0.2.0-preview.80", "v0.3.0-preview.1")]
    [InlineData("0.3.0-preview.1", "0.3.0")]
    [InlineData("0.9.0", "1.0.0-preview.1")]
    public void AnEarlierRelease_SortsFirst(string earlier, string later)
    {
        var (first, second) = (ReleaseNumber.Parse(earlier)!.Value, ReleaseNumber.Parse(later)!.Value);

        (first < second).Should().BeTrue();
        (second > first).Should().BeTrue();
    }

    [Theory]
    [InlineData("0.2.0-preview.81.1")]
    [InlineData("0.3.0-rc.1")]
    [InlineData("vscode-v0.2.0")]
    [InlineData("")]
    public void WhatIsNotARelease_ParsesAsNone(string version) =>
        ReleaseNumber.Parse(version).Should().BeNull();
}
