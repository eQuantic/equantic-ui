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

    /// <summary>A token that does not step up at More: it crosses with its two legs only, so the browser writes no contrast
    /// switch the server did not.</summary>
    public ColorToken Paper { get; init; } = new(Color.FromRgb(0xFF, 0xFB, 0xF5), Color.FromRgb(0x1C, 0x17, 0x15));

    public long Visits { get; init; } = 9007199254740993;

    public string Label { get; init; } = "ink";

    public CrossingShade Shade { get; init; } = new("leaf", 0.1f);
}
