using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The lean a platform says along each axis, as the one angle and the direction an app reads (#1669). The web runs the
/// same rule, transpiled, over the same cases (<c>dom/stylus.spec.ts</c>).
/// </summary>
public class StylusReadingTests
{
    private const float Degree = MathF.PI / 180;

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(30, 0, 30, 0)]
    [InlineData(0, 45, 45, 90)]
    [InlineData(-20, 0, 20, 180)]
    [InlineData(0, -60, 60, 270)]
    [InlineData(30, 30, 39.2315, 45)]
    [InlineData(30, -30, 39.2315, 315)]
    [InlineData(90, 0, 90, 0)]
    [InlineData(-90, 0, 90, 180)]
    [InlineData(0, 90, 90, 90)]
    public void ALeanAlongTwoAxes_IsOneAngleAndItsDirection(float across, float down, float tilt, float azimuth)
    {
        var reading = StylusReading.FromAxes(0.5f, across, down, 270);

        reading.Pressure.Should().Be(0.5f);
        reading.Tilt!.Value.Should().BeApproximately(tilt * Degree, 1e-4f);
        reading.Azimuth!.Value.Should().BeApproximately(azimuth * Degree, 1e-4f);
        reading.Twist!.Value.Should().BeApproximately(270 * Degree, 1e-4f);
    }

    [Fact]
    public void WhatTheDeviceDoesNotSay_IsNull()
    {
        StylusReading.FromAxes(null, null, null, null).Should().Be(default(StylusReading));
        StylusReading.FromAxes(0.5f, null, null, null).Should().Be(new StylusReading(0.5f));
        StylusReading.FromAxes(null, null, 45, null).Azimuth!.Value.Should().BeApproximately(90 * Degree, 1e-4f, "one axis alone is a lean along it");
    }
}
