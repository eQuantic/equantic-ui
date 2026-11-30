using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>The data texture of 32-bit floats a mask's stops live in (#1938): four little-endian bytes a texel, never decoded.</summary>
public class R32FloatTextureTests
{
    [Fact]
    public void Floats_HoldEachValueAsFourLittleEndianBytes_AndReadBackExactly()
    {
        float[] values = [0f, 1f, -0.5f, 0.1f, 1e-30f, float.MaxValue];

        var texture = TextureData.Floats(3, 2, values);

        texture.Format.Should().Be(TextureFormat.R32Float);
        (texture.Width, texture.Height).Should().Be((3, 2));
        texture.Alpha.Should().HaveCount(24);
        texture.Alpha.AsSpan(4, 4).ToArray().Should().Equal(new byte[] { 0x00, 0x00, 0x80, 0x3F }, "1.0f, little-endian");
        for (var y = 0; y < 2; y++)
            for (var x = 0; x < 3; x++)
                texture.FloatAt(x, y).Should().Be(values[y * 3 + x], "the exact single, with no rounding on the way");
    }

    [Fact]
    public void TheFormat_IsAppended_AfterTheTwoThatWereThere()
    {
        ((byte)TextureFormat.A8).Should().Be(0);
        ((byte)TextureFormat.Rgba8).Should().Be(1);
        ((byte)TextureFormat.R32Float).Should().Be(2);
    }

    [Fact]
    public void ANumberOfValuesThatIsNotTheTexturesArea_IsRefused()
    {
        var act = () => TextureData.Floats(3, 2, [1f, 2f]);
        act.Should().Throw<ArgumentException>().WithMessage("*values*");
        ((Action)(() => TextureData.Floats(0, 1, []))).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void FloatAt_OnATextureOfAnotherFormat_IsRefused()
    {
        var act = () => TextureData.Rgba(1, 1, new byte[4]).FloatAt(0, 0);
        act.Should().Throw<InvalidOperationException>();
    }

    /// <summary>A column past the row read the next row's first value, and one before it the previous row's last: a
    /// texel outside the texture is refused.</summary>
    [Theory]
    [InlineData(3, 0)]
    [InlineData(-1, 1)]
    [InlineData(0, 2)]
    [InlineData(0, -1)]
    public void FloatAt_OutsideTheTexture_IsRefused(int x, int y)
    {
        var texture = TextureData.Floats(3, 2, [0f, 1f, 2f, 3f, 4f, 5f]);

        var act = () => texture.FloatAt(x, y);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
