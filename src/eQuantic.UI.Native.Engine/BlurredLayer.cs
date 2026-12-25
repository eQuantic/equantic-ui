namespace eQuantic.UI.Native.Engine;

/// <summary>
/// What a renderer needs to draw a layer that is blurred (<see cref="DisplayListBuilder.PushLayer"/>, #2914): the layer's
/// commands in the space of a target of its own, how that target is blurred, and where it stands. The target holds what is
/// drawn and what its blur spreads into, of which only what reaches the surface: a box just past an edge of the surface
/// casts inside, and a surface's own size would have cut it off.
/// </summary>
/// <param name="Content">The layer's commands, moved so the target's corner is their origin.</param>
/// <param name="X">Where the target stands across, in pixels of the surface the layer is in.</param>
/// <param name="Y">Where it stands down.</param>
/// <param name="Width">The target's width, which every level of the kernel halves exactly.</param>
/// <param name="Height">The target's height.</param>
/// <param name="Kernel">The blur's walk.</param>
public sealed record BlurredLayer(DisplayList Content, int X, int Y, int Width, int Height, BlurKernel Kernel);
