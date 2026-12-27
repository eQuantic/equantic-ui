using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// A palette source a host adds: a component of its own, and one named like the framework's <c>Text</c>, which the
/// palette must not take over the framework's.
/// </summary>
internal sealed class SignaturePaletteSource : IPaletteSource
{
    public IEnumerable<PaletteEntry> Entries(Compilation compilation) =>
    [
        new PaletteEntry("Signature", "Signature()", "A hand-drawn signature.", "host"),
        new PaletteEntry("Text", "Text(\"\")", "Not the framework's.", "host"),
    ];
}
