namespace eQuantic.UI.Primitives;

/// <summary>
/// Opening a place in the person's map: a search for a text, such as a shop's address, or a point
/// with a label.
/// <para>
/// A contract of its own, and not a link the app composes for <see cref="IUrlLauncher"/>, because
/// the link differs per system. <c>https://maps.apple.com/?q=…</c> opens Maps on an iPhone and only
/// a web page on Android. <c>geo:0,0?q=…</c> opens the map app on Android and nothing on an iPhone.
/// Windows' Maps app answers <c>bingmaps:</c>. The shell knows which link its system's map answers,
/// and the app states only the place.
/// </para>
/// <para>
/// The shell composes the link from the place it is given, so the app's
/// <see cref="OpenUrlPolicy"/>, which judges the links an app hands over, has nothing to judge here,
/// and nothing is declared in <c>Program.cs</c> for it. Where the system's map app is missing, the
/// shell opens the same place on a map's web page, in the browser.
/// </para>
/// <para>
/// Every Photon shell realizes it. The server's render and the browser register one that is
/// unavailable, so a page that takes it constructs there and shows its own link to a map's web page.
/// </para>
/// <para>
/// As with <see cref="IUrlLauncher"/>, false is the system declining and an exception is the
/// caller's mistake: a blank search, or coordinates that are no point on Earth.
/// </para>
/// </summary>
public interface IMaps
{
    /// <summary>Whether this device has something that opens a place: its map app or, failing that,
    /// a browser for the map's web page. Asked without opening anything.</summary>
    bool IsAvailable { get; }

    /// <summary>Opens the person's map searching for <paramref name="query"/>: an address, a shop's
    /// name, a city.</summary>
    /// <returns>Whether the system took it.</returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is empty or white space.</exception>
    ValueTask<bool> SearchAsync(string query);

    /// <summary>Opens the person's map on a point, named by <paramref name="label"/> when one is
    /// given.</summary>
    /// <param name="latitude">Degrees north of the equator, from -90 to 90.</param>
    /// <param name="longitude">Degrees east of Greenwich, from -180 to 180.</param>
    /// <param name="label">What the map names the point, such as the shop's name.</param>
    /// <returns>Whether the system took it.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A coordinate out of its range, or not a
    /// number.</exception>
    ValueTask<bool> ShowAsync(double latitude, double longitude, string? label = null);
}
