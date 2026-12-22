namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>What <see cref="LookReader"/> reads of a node.</summary>
internal enum ReadScope
{
    /// <summary>What a node LOOKS like: the style members, and the distances and fixed sizes of a node that holds children.</summary>
    Looks,

    /// <summary>Everything a node says but its children: looks, anatomy, flags and words. What decides that a built tree
    /// is the same tree.</summary>
    Everything,
}
