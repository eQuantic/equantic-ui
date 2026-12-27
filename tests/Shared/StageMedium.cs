namespace eQuantic.UI.Tests;

/// <summary>What a realizer draws on, which decides what the <see cref="StyleStage"/> may hold.</summary>
internal enum StageMedium
{
    /// <summary>A screen: the box at rest over a backdrop, in each state it can be told it is in, and scrolled under a
    /// pinned header, holding a text and an icon.</summary>
    Screen,

    /// <summary>A message, drawn once: the box at rest holding a text. A message has no pointer, no focus, no scroll,
    /// no layer behind it and no icon (<c>EmailRefusalParityTests</c>).</summary>
    Message,
}
