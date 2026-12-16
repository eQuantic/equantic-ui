namespace eQuantic.UI.Native.Hosting;

/// <summary>
/// The links Android's map answers: <c>geo:</c>, which every map app on the device claims (the
/// system asks the person which one when there are several), and the same place on Google Maps' web
/// page for a device with none.
/// </summary>
public sealed class AndroidMaps(SystemLinks system) : MapLauncher(system)
{
    /// <inheritdoc />
    protected override IEnumerable<Uri> Search(string query) =>
    [
        new($"geo:0,0?q={Escaped(query)}"),
        new($"https://www.google.com/maps/search/?api=1&query={Escaped(query)}"),
    ];

    /// <inheritdoc />
    protected override IEnumerable<Uri> Point(double latitude, double longitude, string? label)
    {
        var point = $"{Degrees(latitude)},{Degrees(longitude)}";
        // The label goes in parentheses after the point it names, as Android's geo links write it.
        return
        [
            new($"geo:{point}?q={point}" + (label is null ? "" : $"({Escaped(label)})")),
            new($"https://www.google.com/maps/search/?api=1&query={point}"),
        ];
    }
}
