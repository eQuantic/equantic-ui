namespace eQuantic.UI.Native.Components;

/// <summary>
/// What an open list's layer keeps for the host: the row it last brought into view (<see cref="PanelRow"/>), so the row
/// the keyboard moved to is shown once, and a person who scrolls the list away from it is left where they went. -1 before
/// any was.
/// </summary>
internal sealed class PanelRowState
{
    public int Index = -1;
}
