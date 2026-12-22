namespace eQuantic.UI.Primitives;

/// <summary>
/// What a target knows where it resolves a distance (<see cref="SpaceScale.Resolve"/>). Every member is init-only and
/// outside any constructor, so a member added later changes no signature: the resolvers take it as an optional last
/// parameter, and a call that passes none answers as it always did. Shaped for the distance that follows the window
/// (#1039), which Utopia's fluid spacing calls a clamp between two widths.
/// </summary>
[ZeroConstructs("value-types.ts: `constructor(config?)` reads every member as unknown, so a bare `new LayoutMetrics()` is a target that knows no window.")]
public readonly record struct LayoutMetrics
{
    /// <summary>The window's width in dp, or null where the target knows none (an email, a component's build on the
    /// server): a distance that follows the window then answers its value at the widest window, as
    /// <see cref="TypeStyle.Size"/> holds a fluid size's ceiling.</summary>
    public float? WindowWidth { get; init; }
}
