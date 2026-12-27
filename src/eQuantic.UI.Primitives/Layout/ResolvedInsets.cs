namespace eQuantic.UI.Primitives;

/// <summary>
/// What a padding or an inset is once the theme has said what its steps mean: four numbers of dp, with the sums a
/// measure reads. Flutter splits it the same way, an unresolved <c>EdgeInsetsGeometry</c> a widget holds and the
/// <c>EdgeInsets</c> the render object resolves it to at layout.
/// </summary>
[ZeroConstructs("value-types.ts: `constructor(start = 0, top = 0, end = 0, bottom = 0)`.")]
public readonly record struct ResolvedInsets(float Start, float Top, float End, float Bottom)
{
    public float Horizontal => Start + End;
    public float Vertical => Top + Bottom;
}
