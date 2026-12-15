using System.Globalization;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Hosting;

/// <summary>
/// The rule every shell's <see cref="IMaps"/> applies, written once: what is the caller's mistake,
/// and which of the shell's links reaches the system.
/// <para>
/// A shell says the one thing only it knows, the links its system's map answers, best first: its
/// map app's own, then a map's web page for a device without the app. The first one something
/// claims is handed over, asked in the system's query form, so a missing map app costs no dialog.
/// </para>
/// <para>
/// The links do not pass the app's <see cref="OpenUrlPolicy"/>. The policy judges the links an app
/// hands over, which can come from content. These are composed here from typed values, with a scheme
/// the shell chose, so the app declares nothing for them.
/// </para>
/// </summary>
public abstract class MapLauncher(SystemLinks system) : IMaps
{
    /// <summary>What <see cref="IsAvailable"/> asks about: any search's links have the same schemes.</summary>
    private const string Probe = "map";

    /// <inheritdoc />
    public bool IsAvailable => Search(Probe).Any(system.Claimed);

    /// <inheritdoc />
    public ValueTask<bool> SearchAsync(string query)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        return Open(Search(query.Trim()));
    }

    /// <inheritdoc />
    public ValueTask<bool> ShowAsync(double latitude, double longitude, string? label = null)
    {
        // Written as ranges that NaN fails, so a coordinate that is not a number is refused with them.
        if (latitude is not (>= -90 and <= 90))
            throw new ArgumentOutOfRangeException(nameof(latitude), latitude, "A latitude is from -90 to 90 degrees.");
        if (longitude is not (>= -180 and <= 180))
            throw new ArgumentOutOfRangeException(nameof(longitude), longitude, "A longitude is from -180 to 180 degrees.");
        return Open(Point(latitude, longitude, string.IsNullOrWhiteSpace(label) ? null : label.Trim()));
    }

    /// <summary>The links that search the shell's map for <paramref name="query"/>, best first. The
    /// query is trimmed and not blank.</summary>
    protected abstract IEnumerable<Uri> Search(string query);

    /// <summary>The links that show the shell's map on a point, best first. The coordinates are in
    /// range, and the label is trimmed, or null.</summary>
    protected abstract IEnumerable<Uri> Point(double latitude, double longitude, string? label);

    /// <summary>A text as one part of a link's query, escaped.</summary>
    protected static string Escaped(string text) => Uri.EscapeDataString(text);

    /// <summary>
    /// A coordinate as every map reads it: plain decimals with a point, whatever the person's culture
    /// writes, to a precision far below a millimetre. Not the round-trip format, which writes a point
    /// within metres of the equator or of Greenwich with an exponent (<c>5E-05</c>), and not a negative
    /// zero.
    /// </summary>
    protected static string Degrees(double value) =>
        (value == 0 ? 0 : value).ToString("0.###############", CultureInfo.InvariantCulture);

    private ValueTask<bool> Open(IEnumerable<Uri> links)
    {
        foreach (var link in links)
            if (system.Claimed(link)) return system.Hand(link);
        return new(false);
    }
}
