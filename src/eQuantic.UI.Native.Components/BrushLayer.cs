namespace eQuantic.UI.Native.Components;

/// <summary>What <see cref="BrushPainter"/> draws one brush with (#2528): the paint walk's state, and the areas of the
/// box the brush fills.</summary>
internal readonly record struct BrushLayer(EmitState State, PatternPlacement Placement);
