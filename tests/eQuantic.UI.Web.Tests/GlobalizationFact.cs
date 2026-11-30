namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A fact about what the HOST's .NET globalization answers, which differs between Windows and the Unix hosts: on
/// macOS and Linux .NET answers <c>DateTimeFormatInfo.ShortestDayNames</c> with CLDR's short width, on Windows with
/// its narrow one (#2019). A test names the visible answer of one family, and skips on the other with the reason.
/// </summary>
public sealed class GlobalizationFactAttribute : FactAttribute
{
    public GlobalizationFactAttribute(bool windows)
    {
        if (OperatingSystem.IsWindows() != windows)
            Skip = windows
                ? "Names what Windows' .NET answers; this host's .NET answers ShortestDayNames with CLDR's short width."
                : "Names what .NET answers on macOS and Linux; Windows' .NET answers ShortestDayNames with CLDR's narrow width.";
    }
}
