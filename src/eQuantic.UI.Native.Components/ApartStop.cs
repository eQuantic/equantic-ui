namespace eQuantic.UI.Native.Components;

/// <summary>
/// A field, a code surface or a sheet inside a composite (#1900). The composite is the one Tab stop for all it holds, so
/// this is no stop of the frame: a walk goes past it, and the keyboard goes to it by a press, by a request of its node or
/// as it appears.
/// </summary>
/// <param name="Stop">What the keyboard is held by there, as a stop says it.</param>
/// <param name="After">The id of the stop it follows, the composite's own or one before it, or zero before the first. An id
/// and not a place in the list: a table orders its cells' stops after they are painted, and a pinned header returns its
/// own to where it is written.</param>
internal readonly record struct ApartStop(FocusStop Stop, int After);
