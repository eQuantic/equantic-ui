namespace eQuantic.UI.Primitives;

/// <summary>
/// What a reader calls a <see cref="Scalable"/>'s two steps, on the platforms that name an action themselves: Android and
/// macOS list them on the element. iOS and Windows have a zoom of their own and say it in the person's language.
/// <c>UI.Scalable</c> gives the SDK's words in the reader's culture unless the app gives its own.
/// </summary>
/// <param name="ZoomIn">Makes the content larger: "Zoom in".</param>
/// <param name="ZoomOut">Makes it smaller: "Zoom out".</param>
[TwinIsTranspiled]
public sealed record ZoomActions(string ZoomIn, string ZoomOut);
