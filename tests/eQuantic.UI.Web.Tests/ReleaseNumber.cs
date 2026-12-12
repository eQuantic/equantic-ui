using System.Globalization;
using System.Text.RegularExpressions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A release's version, compared part by part as numbers: <c>0.2.0-preview.9</c> before
/// <c>0.2.0-preview.10</c>, which a lexical sort reverses, and <c>0.2.0-preview.80</c> before
/// <c>0.3.0-preview.1</c>, where a new minor starts its previews again. A preview comes before the
/// release it previews, so a stable version sorts as the last preview.
/// </summary>
internal readonly record struct ReleaseNumber(int Major, int Minor, int Patch, int Preview) : IComparable<ReleaseNumber>
{
    /// <summary>A release's version, written with or without a tag's leading <c>v</c>, or null when
    /// <paramref name="version"/> is not one.</summary>
    public static ReleaseNumber? Parse(string version) =>
        Regex.Match(version, @"^v?(\d+)\.(\d+)\.(\d+)(?:-preview\.(\d+))?$") is { Success: true } match
            ? new ReleaseNumber(Part(match, 1), Part(match, 2), Part(match, 3),
                match.Groups[4].Success ? Part(match, 4) : int.MaxValue)
            : null;

    public int CompareTo(ReleaseNumber other) =>
        (Major, Minor, Patch, Preview).CompareTo((other.Major, other.Minor, other.Patch, other.Preview));

    public static bool operator <(ReleaseNumber left, ReleaseNumber right) => left.CompareTo(right) < 0;

    public static bool operator >(ReleaseNumber left, ReleaseNumber right) => left.CompareTo(right) > 0;

    private static int Part(Match match, int group) =>
        int.Parse(match.Groups[group].Value, NumberStyles.None, CultureInfo.InvariantCulture);
}
