using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>A handle a finger moves an end of the selection by, or the caret, where the frame drew it (#3432).</summary>
/// <param name="Part">What it moves.</param>
/// <param name="Line">The place in the text it is at: a bar as tall as its line, on screen.</param>
/// <param name="Drawn">The box of what is drawn there, on screen.</param>
internal readonly record struct TextHandle(TextPart Part, Rect Line, Rect Drawn);
