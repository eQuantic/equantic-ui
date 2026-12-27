namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>One look of one position of a built tree, compared with the same position of another: the component whose
/// build made the node, the node's position, the look, and whether the other tree moved it.</summary>
internal readonly record struct LookOccurrence(string Component, string Position, Look Look, bool Moved)
{
    /// <summary>The line a baseline holds: <c>DataTable  Text.Role  Caption</c>.</summary>
    public string Entry => $"{Component}  {Look.Path}  {Look.Value}";

    /// <summary>The look at its position, which tells two nodes of one component that say the same apart.</summary>
    public string Key => $"{Position}|{Look.Path}";
}
