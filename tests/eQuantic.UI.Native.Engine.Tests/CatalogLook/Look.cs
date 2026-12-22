namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>One look a node carries: the member's path under the node (<c>Box.Hover.Background</c>) and its value as the
/// probe theme names it (<c>SurfaceSubtle</c>, <c>Caption</c>, <c>12</c>).</summary>
internal readonly record struct Look(string Path, string Value);
