namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// The UI Automation properties the bridge answers or raises a change of (#310), valued as the Windows
/// SDK's <c>UIA_*PropertyId</c>, read from the Win32 metadata. The last group are the PATTERNS'
/// properties: UI Automation reads them through each pattern's own getters, and the bridge names them
/// here to raise their changes.
/// </summary>
internal enum UiaProperty
{
    ControlType = 30003,
    Name = 30005,
    HasKeyboardFocus = 30008,
    IsKeyboardFocusable = 30009,
    IsEnabled = 30010,
    AutomationId = 30011,
    HelpText = 30013,
    IsPassword = 30019,
    AriaProperties = 30102,
    IsDataValidForForm = 30103,
    LiveSetting = 30135,
    PositionInSet = 30152,
    SizeOfSet = 30153,
    Level = 30154,
    HeadingLevel = 30173,
    IsDialog = 30174,

    ValueValue = 30045,
    RangeValueValue = 30047,
    ExpandCollapseState = 30070,
    SelectionItemIsSelected = 30079,
    ToggleState = 30086,
}
