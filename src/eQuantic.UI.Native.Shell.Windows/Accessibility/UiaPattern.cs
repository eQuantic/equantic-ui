namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// The UI Automation control patterns the bridge offers (#310), valued as the Windows SDK's
/// <c>UIA_*PatternId</c>, read from the Win32 metadata. A pattern is how UI Automation says a node's
/// STATE and what can be DONE to it: a check is Toggle, a pick is SelectionItem.
/// </summary>
internal enum UiaPattern
{
    Invoke = 10000,
    Value = 10002,
    RangeValue = 10003,
    ExpandCollapse = 10005,
    Grid = 10006,
    GridItem = 10007,
    SelectionItem = 10010,
    Text = 10014,
    Toggle = 10015,
    /// <summary>What zooms (#1663). <c>TransformPattern</c>, the one before it, moves, resizes and turns a node.</summary>
    Transform2 = 10028,
}
