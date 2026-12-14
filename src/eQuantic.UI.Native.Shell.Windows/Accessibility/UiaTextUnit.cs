namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>UI Automation's <c>TextUnit</c>, the steps a reader moves a text range by (#2180), valued as the Windows
/// SDK's.</summary>
internal enum UiaTextUnit
{
    Character = 0,
    Format = 1,
    Word = 2,
    Line = 3,
    Paragraph = 4,
    Page = 5,
    Document = 6,
}
