using System.Runtime.Versioning;
using Microsoft.Win32;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// What type a file is, by its extension, as Windows answers it: the <c>Content Type</c> the extension's class
/// declares under <c>HKEY_CLASSES_ROOT</c>, which is where a browser on Windows reads a dropped file's type too
/// (#1216). An extension the system does not type is answered with nothing, which <c>PickedFile</c> reads as
/// <c>application/octet-stream</c>, a browser's answer for it.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class WindowsMimeTypes
{
    /// <summary>The type of an extension given with its dot (".pdf"), or an empty string.</summary>
    public static string Of(string extension)
    {
        if (string.IsNullOrEmpty(extension) || extension[0] != '.') return "";
        try
        {
            using var key = Registry.ClassesRoot.OpenSubKey(extension);
            return key?.GetValue("Content Type") as string ?? "";
        }
        catch (Exception exception) when (exception is System.Security.SecurityException or UnauthorizedAccessException
            or IOException)
        {
            return "";
        }
    }
}
