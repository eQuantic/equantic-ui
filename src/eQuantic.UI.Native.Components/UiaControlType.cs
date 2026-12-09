namespace eQuantic.UI.Native.Components;

/// <summary>
/// The UI Automation control types the Windows bridge speaks (#310), VALUED here: each is the
/// <c>UIA_*ControlTypeId</c> the Windows SDK's <c>UIAutomationClient.h</c> defines, read from the Win32
/// metadata rather than remembered.
/// <para>
/// Valued, where <see cref="UIKitTrait"/> is only named, because there is no binding to read these
/// from: UIKit's traits come from the iOS binding, which holds their bits, and UI Automation's ids are
/// plain integers that nothing in .NET carries. A row of <see cref="NativeRole"/> names one, and the
/// shell hands the number to UI Automation as it is.
/// </para>
/// <para>
/// The names are UI Automation's on purpose: this type IS the transcription of a target's vocabulary,
/// the one case the neutral-vocabulary rule makes an exception for. Only the types a row uses are
/// here; a row that needs another adds it.
/// </para>
/// </summary>
public enum UiaControlType
{
    Button = 50000,
    CheckBox = 50002,
    ComboBox = 50003,
    Edit = 50004,
    Hyperlink = 50005,
    Image = 50006,
    ListItem = 50007,
    MenuItem = 50011,
    ProgressBar = 50012,
    RadioButton = 50013,
    Slider = 50015,
    Tab = 50018,
    TabItem = 50019,

    /// <summary>Text that is read rather than acted on, a heading included: UI Automation has no heading
    /// type, and says a heading's level through a property. The ONE role allowed to claim it is static
    /// text, which is the whole point of <see cref="NativeRole"/>.</summary>
    Text = 50020,

    Tree = 50023,
    TreeItem = 50024,
    Group = 50026,
    Thumb = 50027,
    DataGrid = 50028,
    DataItem = 50029,

    /// <summary>A dialog: the bridge sets its <c>IsDialog</c> property beside it.</summary>
    Window = 50032,

    HeaderItem = 50035,
    Table = 50036,
}
