namespace eQuantic.UI.Native.Components;

/// <summary>
/// How many regions of each kind a frame holds at a moment of its walk: where the next one of each stands. A layer drawn
/// from a mark on is what stands over the regions before it, as a hit region's index says the same of the hit regions
/// (<see cref="AnchoredPanelLayer"/>). Every kind a pointer is asked about has its count here, so a panel covers each one
/// by the same rule (#2321): the cursors, the fields, the links, the code surfaces and the sheets a press and the pointer
/// resolve, and the hover regions, the scrolls, the drag surfaces, the canvases, the tables, the context targets, the
/// drop regions, the listeners and detectors, and the sortable items a gesture or a hover is armed on.
/// </summary>
internal readonly record struct RegionMark(
    int Cursors,
    int Texts,
    int Links,
    int Codes,
    int Sheets,
    int Hovers,
    int Scrolls,
    int Drags,
    int Canvases,
    int Tables,
    int Contexts,
    int Drops,
    int Pointers,
    int Sorts);
