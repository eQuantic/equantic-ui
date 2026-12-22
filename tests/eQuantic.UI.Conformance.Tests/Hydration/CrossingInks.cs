using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A record of the app's own that its theme carries (#2464), with a member of each kind the browser has to revive
/// rather than read as JSON: a token with its More legs and one without, a long past 2^53, and a record of its own.
/// <see cref="CrossingInksPage"/> reads it on the server and in the browser.
/// </summary>
public sealed record CrossingInks
{
    public ColorToken Forest { get; init; } = new ColorToken(Color.FromRgb(0x1B, 0x5E, 0x4B), Color.FromRgb(0x9C, 0xCB, 0xAB))
        .WithMore(Color.FromRgb(0x0B, 0x3A, 0x2E), Color.FromRgb(0xC8, 0xF0, 0xD4));

    /// <summary>A token that states a pair at each level (#2480): it crosses with its More and its Medium pair, and the
    /// browser, which paints Standard or More, writes the classes the server wrote.</summary>
    public ColorToken Moss { get; init; } = new ColorToken(Color.FromRgb(0x2F, 0x5D, 0x2E), Color.FromRgb(0xA6, 0xD3, 0x9A))
        .WithMedium(Color.FromRgb(0x24, 0x4A, 0x23), Color.FromRgb(0xBF, 0xE3, 0xB4))
        .WithMore(Color.FromRgb(0x16, 0x30, 0x15), Color.FromRgb(0xDA, 0xF2, 0xD3));

    /// <summary>A token that steps up at More alone: its Medium pair is stated equal to Standard, and crosses, or the
    /// browser would read the middle level as More's.</summary>
    public ColorToken Dawn { get; init; } = new ColorToken(Color.FromRgb(0x8A, 0x4B, 0x1F), Color.FromRgb(0xE8, 0xB0, 0x82))
        .WithMedium(Color.FromRgb(0x8A, 0x4B, 0x1F), Color.FromRgb(0xE8, 0xB0, 0x82))
        .WithMore(Color.FromRgb(0x4C, 0x24, 0x06), Color.FromRgb(0xFB, 0xDD, 0xC4));

    /// <summary>A token that does not step up at More: it crosses with its two legs only, so the browser writes no contrast
    /// switch the server did not.</summary>
    public ColorToken Paper { get; init; } = new(Color.FromRgb(0xFF, 0xFB, 0xF5), Color.FromRgb(0x1C, 0x17, 0x15));

    public long Visits { get; init; } = 9007199254740993;

    public string Label { get; init; } = "ink";

    public CrossingShade Shade { get; init; } = new("leaf", 0.1f);

    /// <summary>Insets of steps and literals (#2468): a step crosses as its rung and how many times over, which the browser
    /// resolves where it draws, and a literal as the number it is.</summary>
    public EdgeInsets Room { get; init; } = new(new Space(SpaceStep.S4, 1), 8, 2.5f, 2 * new Space(SpaceStep.S2, 1));
}
