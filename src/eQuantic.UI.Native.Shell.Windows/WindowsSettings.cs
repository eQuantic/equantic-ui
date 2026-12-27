using System.Runtime.InteropServices;
using eQuantic.UI.Primitives;
using Microsoft.Win32;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// What the person told Windows, read as the four <see cref="SystemSettings"/> a frame draws at (#499):
/// <list type="bullet">
/// <item>the mode, from the Personalize registry value Settings, Personalization, Colors, "Choose your mode" writes,
/// which no API answers and every framework on Windows reads;</item>
/// <item>the contrast, from the high contrast feature (<c>SPI_GETHIGHCONTRAST</c>), which a contrast theme turns on;</item>
/// <item>less motion, from client-area animations being off (<c>SPI_GETCLIENTAREAANIMATION</c>), the switch
/// Accessibility, Visual effects, "Animation effects" moves, and the one Chromium answers
/// <c>prefers-reduced-motion</c> from on Windows;</item>
/// <item>the type scale, from <c>UISettings.TextScaleFactor</c>, the slider under Accessibility, Text size. Microsoft
/// tells a framework that draws its own text with DirectWrite to read it and scale itself, which is what this shell
/// draws with.</item>
/// </list>
/// <para>
/// The first three arrive with <c>WM_SETTINGCHANGE</c> or <c>WM_THEMECHANGED</c>, whose page says to reload every
/// setting the application uses, so the window reads all four again on each. The text scale's own announcement is
/// <c>UISettings.TextScaleFactorChanged</c>, raised on a thread of the system's: handed a callback, this registers for
/// it and calls it there, and the window posts it to its own thread. Whether Windows also broadcasts
/// <c>WM_SETTINGCHANGE</c> for the text size is not measured (the change's design, open question 3).
/// </para>
/// <para>
/// <c>UISettings</c> is a Windows Runtime class, activated through its ABI as the shell's other COM is called
/// (<see cref="Com.Activate"/>): no projection, nothing the trimmer has to keep.
/// </para>
/// </summary>
internal sealed unsafe class WindowsSettings : IDisposable
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    /// <summary>The Windows Runtime class the text scale is read from.</summary>
    internal const string UISettingsClass = "Windows.UI.ViewManagement.UISettings";

    /// <summary>
    /// The signature of <c>TypedEventHandler&lt;UISettings, Object&gt;</c>, the delegate
    /// <c>TextScaleFactorChanged</c> takes: the generic delegate's interface id, the runtime class with its default
    /// interface (<c>IUISettings</c>), and <c>IInspectable</c> for <c>Object</c>. A parameterized interface has no id
    /// of its own in a header: its id is derived from this text (<see cref="IID_TextScaleFactorChangedHandler"/>).
    /// </summary>
    internal const string TextScaleFactorChangedHandlerSignature =
        "pinterface({9de1c534-6ae1-11e0-84e1-18a905bcc53f};"
        + "rc(Windows.UI.ViewManagement.UISettings;{85361600-1c63-4627-bcb1-3a89e0bc9c55});cinterface(IInspectable))";

    /// <summary>The interface id the event asks its handler for, derived from
    /// <see cref="TextScaleFactorChangedHandlerSignature"/> as the Windows Runtime derives every parameterized one.</summary>
    internal static readonly Guid IID_TextScaleFactorChangedHandler = new("2DBDBA9D-20DA-519D-9078-09F835BC5BC7");

    private readonly Action? _textScaleChanged;
    private void* _uiSettings;
    private IntPtr _handler;
    private long _token;

    /// <param name="textScaleChanged">Called when the person changes their text size, on a thread of the system's;
    /// null registers for nothing, for a read made once.</param>
    public WindowsSettings(Action? textScaleChanged = null)
    {
        _textScaleChanged = textScaleChanged;
        var hr = Com.Activate(UISettingsClass, Com.IID_IUISettings2, out _uiSettings);
        if (hr < 0)
        {
            // A Windows without the class (a Server Core, a build before Windows 10) has no text size setting: its
            // text is drawn at the platform's own size, which is a scale of 1.
            Console.WriteLine($"[photon] the system's text size cannot be read (activating {UISettingsClass}: HRESULT 0x{hr:X8}); text is drawn at a type scale of 1");
            return;
        }
        if (textScaleChanged is null) return;

        var unknown = WindowsSettingsComWrappers.Instance.GetOrCreateComInterfaceForObject(this, CreateComInterfaceFlags.None);
        try
        {
            hr = Marshal.QueryInterface(unknown, in IID_TextScaleFactorChangedHandler, out var handler);
            if (hr >= 0) hr = Com.AddTextScaleFactorChanged(_uiSettings, handler, out _token);
            if (hr >= 0) _handler = handler;
            else if (handler != IntPtr.Zero) Marshal.Release(handler);
        }
        finally
        {
            Marshal.Release(unknown);
        }
        if (hr < 0)
            Console.WriteLine($"[photon] a change of the system's text size will not be followed (TextScaleFactorChanged: HRESULT 0x{hr:X8})");
    }

    /// <summary>Whether <c>UISettings</c> was activated and answered <c>IUISettings2</c>: what the text scale is read
    /// from. A test on Windows asks it, since a wrong interface id reads as a scale of 1 and nothing else.</summary>
    internal bool ReadsTextScale => _uiSettings is not null;

    /// <summary>Whether the event took the handler: its interface id and the slot that registers it both answered.</summary>
    internal bool FollowsTextScale => _handler != IntPtr.Zero;

    /// <summary>The four settings as Windows holds them now. The mode is the system's, whatever the app fixed.</summary>
    public SystemSettings Read() =>
        From(AppsUseLightTheme(), HighContrastFlags(), ClientAreaAnimation(), TextScaleFactor());

    /// <summary>
    /// The four settings from what Windows answered: the Personalize value (0 is dark, anything else or nothing is
    /// light), <c>HIGHCONTRASTW.dwFlags</c> (only <see cref="HCF_HIGHCONTRASTON"/> says the feature is on), whether
    /// client-area animations are on, and the text scale factor, which a read that failed answers below 1 and is then
    /// the platform's own size.
    /// </summary>
    internal static SystemSettings From(object? appsUseLightTheme, uint highContrastFlags, bool clientAreaAnimation,
        double textScaleFactor) => new()
    {
        Mode = appsUseLightTheme is int light && light == 0 ? ThemeMode.Dark : ThemeMode.Light,
        Contrast = (highContrastFlags & HCF_HIGHCONTRASTON) != 0 ? ContrastLevel.More : ContrastLevel.Standard,
        ReducedMotion = !clientAreaAnimation,
        TypeScale = TypeScale.Proportional(double.IsFinite(textScaleFactor) && textScaleFactor >= 1 ? (float)textScaleFactor : 1),
    };

    /// <summary>The event's call, on the thread the system raised it on: handed on as it came.</summary>
    internal void TextScaleFactorChanged() => _textScaleChanged?.Invoke();

    private static object? AppsUseLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return key?.GetValue("AppsUseLightTheme");
        }
        catch (Exception error) when (error is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }

    private static uint HighContrastFlags()
    {
        var contrast = new HIGHCONTRASTW { Size = (uint)sizeof(HIGHCONTRASTW) };
        return SystemParametersInfoW(SPI_GETHIGHCONTRAST, contrast.Size, &contrast, 0) ? contrast.Flags : 0;
    }

    private static bool ClientAreaAnimation()
    {
        // A BOOL, four bytes. A read that fails says nothing was asked for: animations stay on.
        int on = 1;
        return !SystemParametersInfoW(SPI_GETCLIENTAREAANIMATION, 0, &on, 0) || on != 0;
    }

    private double TextScaleFactor() =>
        _uiSettings is not null && Com.TextScaleFactor(_uiSettings, out var factor) >= 0 ? factor : 1;

    /// <summary>Takes the registration back, and lets the class go. Called on the thread that made it.</summary>
    public void Dispose()
    {
        if (_handler != IntPtr.Zero)
        {
            Com.RemoveTextScaleFactorChanged(_uiSettings, _token);
            Marshal.Release(_handler);
            _handler = IntPtr.Zero;
        }
        Com.Release(ref _uiSettings);
    }
}
