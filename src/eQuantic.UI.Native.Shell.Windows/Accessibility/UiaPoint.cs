using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>UI Automation's <c>UiaPoint</c>, a point on the screen in physical pixels, as
/// <c>ITextProvider::RangeFromPoint</c> is handed it (#2180).</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct UiaPoint(double X, double Y);
