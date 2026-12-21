using eQuantic.UI.Native.Framework;

namespace eQuantic.UI.Native.Engine.Tests.Coverage;

/// <summary>
/// An image service that answers every source with a picture of its own (#2527): 24 × 48 pixels, opaque, in four
/// colours a hash of the source picks, split a third of the way across and a third of the way down. So a member that
/// changes which picture is asked for (a source, a dark source) changes the pixels, and one that changes how a picture
/// is placed (a fit, a focal point, a zoom, a tile's anchor or offset) moves a split: the splits are off centre, and the
/// picture's aspect is far from any box's, so no placement draws what another does by symmetry.
/// </summary>
internal sealed class SourcePictures : IImageLoader
{
    public RgbaImage? Load(string source)
    {
        var hash = (uint)HashCode.Combine(source.GetHashCode(StringComparison.Ordinal), source.Length);
        const int width = 24, height = 48;
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var quadrant = (x < width / 3 ? 0 : 1) + (y < height / 3 ? 0 : 2);
                var tone = hash >> (quadrant * 6);
                var i = (y * width + x) * 4;
                pixels[i] = (byte)(tone * 37);
                pixels[i + 1] = (byte)((tone >> 2) * 59 + quadrant * 64);
                pixels[i + 2] = (byte)((tone >> 4) * 83 + quadrant * 32);
                pixels[i + 3] = 255;
            }
        return new RgbaImage(width, height, pixels);
    }
}
