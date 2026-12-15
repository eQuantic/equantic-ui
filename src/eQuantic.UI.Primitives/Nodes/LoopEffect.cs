namespace eQuantic.UI.Primitives;

/// <summary>
/// What a <see cref="LoopMotion"/> does to its child (spec §06: animate transform and opacity only). A loop's
/// <c>from</c> and <c>to</c> are in the effect's own unit, and two effects at once are two loops, one inside the other.
/// <para>
/// A vocabulary enum: C# bakes its values into the consuming assembly, so a member is appended and never renumbered
/// (<c>EnumValueAbiTests</c>).
/// </para>
/// </summary>
public enum LoopEffect : byte
{
    /// <summary>Horizontal translate loop; offsets are FRACTIONS OF THE NODE'S OWN WIDTH, so both
    /// realizers resolve them without knowing the parent (CSS translateX(%) has the same base).</summary>
    SlideX = 0,

    /// <summary>A scale about the node's own centre; the values are factors, 1 being the child as it is.</summary>
    Scale = 1,

    /// <summary>The opacity of the whole subtree, composited as one group; the values run from 0 to 1.</summary>
    Fade = 2,
}
