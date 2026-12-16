namespace eQuantic.UI.Native.Hosting;

/// <summary>
/// The links Windows' map answers: <c>bingmaps:</c>, which the Maps app claims, and the same place on
/// Bing Maps' web page for a Windows without the app.
/// </summary>
public sealed class WindowsMaps(SystemLinks system) : MapLauncher(system)
{
    /// <inheritdoc />
    protected override IEnumerable<Uri> Search(string query) =>
    [
        new($"bingmaps:?q={Escaped(query)}"),
        new($"https://www.bing.com/maps?q={Escaped(query)}"),
    ];

    /// <inheritdoc />
    protected override IEnumerable<Uri> Point(double latitude, double longitude, string? label)
    {
        var centre = $"cp={Degrees(latitude)}~{Degrees(longitude)}&lvl=16";
        // A pin is "point.<latitude>_<longitude>_<title>", and an underscore of the title's own would end
        // it early. It cannot be escaped either: a URL reads %5F back as the underscore it stands for.
        var pin = $"point.{Degrees(latitude)}_{Degrees(longitude)}"
            + (label is null ? "" : "_" + Escaped(label.Replace('_', ' ')));
        return
        [
            new($"bingmaps:?{centre}&collection={pin}"),
            new($"https://www.bing.com/maps?{centre}&sp={pin}"),
        ];
    }
}
