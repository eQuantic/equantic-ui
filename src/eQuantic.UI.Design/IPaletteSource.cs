using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Design;

/// <summary>
/// Components a host adds to the palette, after the app's own and the framework's. Registered as
/// <c>services.AddSingleton&lt;IPaletteSource, MySource&gt;()</c>; the palette keeps the first entry of a name.
/// </summary>
public interface IPaletteSource
{
    /// <summary>The entries this source offers for the project being edited, whose compilation is given.</summary>
    IEnumerable<PaletteEntry> Entries(Compilation compilation);
}
