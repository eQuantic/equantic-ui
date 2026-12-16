namespace eQuantic.UI.Native.Hosting;

/// <summary>
/// The link Apple's Maps answers on a Mac and on an iPhone: <c>https://maps.apple.com</c>, which the
/// system hands to Maps rather than to the browser, and which the browser shows where Maps is
/// missing.
/// </summary>
public sealed class AppleMaps(SystemLinks system) : MapLauncher(system)
{
    /// <inheritdoc />
    protected override IEnumerable<Uri> Search(string query) => [new($"https://maps.apple.com/?q={Escaped(query)}")];

    /// <inheritdoc />
    protected override IEnumerable<Uri> Point(double latitude, double longitude, string? label)
    {
        var point = $"{Degrees(latitude)},{Degrees(longitude)}";
        // q names the pin, and without a label the point names itself.
        return [new($"https://maps.apple.com/?ll={point}&q={(label is null ? point : Escaped(label))}")];
    }
}
