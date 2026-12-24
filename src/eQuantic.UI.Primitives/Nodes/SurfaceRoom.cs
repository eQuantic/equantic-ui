namespace eQuantic.UI.Primitives;

/// <summary>
/// The room a surface has for what it offers and explains (<see cref="CodeSurface.Options"/>,
/// <see cref="CodeSurface.Notes"/>), in the surface's own coordinates, the ones its model's rectangles are in. A
/// realizer tells it (<see cref="CodeSurface.OnRoomChanged"/>), since only layout knows where the surface landed.
/// </summary>
/// <param name="Window">The window around the surface, less the inset an anchored panel keeps from its edges
/// (<see cref="Anchored.ViewportInset"/>): a note stands whole inside it, over whatever the page has there.</param>
/// <param name="Shown">The part of the surface in sight, inside every scroller and every box that clips around it, and
/// empty when none is: a note is drawn only while its line is in it.</param>
[ZeroConstructs("value-types.ts: `constructor(window = new Rect(), shown = new Rect())`.")]
public readonly record struct SurfaceRoom(Rect Window, Rect Shown);
