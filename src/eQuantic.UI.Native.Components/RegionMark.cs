namespace eQuantic.UI.Native.Components;

/// <summary>
/// How many cursor, text, link, code and sheet regions a frame holds at a moment of its walk: where the next one of each
/// stands. A layer drawn from a mark on is what stands over the regions before it, as a hit region's index says the same of
/// the hit regions (<see cref="AnchoredPanelLayer"/>).
/// </summary>
internal readonly record struct RegionMark(int Cursors, int Texts, int Links, int Codes, int Sheets);
