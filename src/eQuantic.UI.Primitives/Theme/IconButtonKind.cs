namespace eQuantic.UI.Primitives;

/// <summary>IconButton kinds (spec A13).</summary>
public enum IconButtonKind : byte
{
    /// <summary>No fill: toolbars and AppBars.</summary>
    Standard = 0,
    /// <summary>Subtle tinted container: emphasized secondary actions.</summary>
    Tonal = 1,
    /// <summary>Primary fill: a compact FAB stand-in only.</summary>
    Filled = 2,
    /// <summary>1dp BorderStrong outline.</summary>
    Outline = 3,
}
