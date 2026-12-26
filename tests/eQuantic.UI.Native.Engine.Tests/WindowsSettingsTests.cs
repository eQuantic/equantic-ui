using System.Security.Cryptography;
using System.Text;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Native.Shell.Windows.Win32;

// What the Windows shell makes of what Windows answers is pure C#, read on every OS; the answers themselves are the
// [WindowsFact]s below and SystemSettingsWindowTests'.
#pragma warning disable CA1416

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The four settings the person told Windows, as the shell reads them (#499): the Personalize value for the mode, the
/// high contrast feature's flag, client-area animations, and <c>UISettings.TextScaleFactor</c>, reached through its ABI.
/// </summary>
public class WindowsSettingsTests
{
    private static SystemSettings Read(object? light = null, uint contrast = 0, bool animations = true, double scale = 1) =>
        WindowsSettings.From(light, contrast, animations, scale);

    [Fact]
    public void TheModeIsDark_OnlyWhenThePersonalizeValueIsZero()
    {
        Read(light: 0).Mode.Should().Be(ThemeMode.Dark);
        Read(light: 1).Mode.Should().Be(ThemeMode.Light);
        Read(light: null).Mode.Should().Be(ThemeMode.Light, "a machine that never chose has the default, light");
        Read(light: "0").Mode.Should().Be(ThemeMode.Light, "the value is a DWORD; a string written there is not the choice");
    }

    [Fact]
    public void MoreContrast_IsTheOnFlag_AndNotItsNeighbours()
    {
        // HCF_AVAILABLE (2) and HCF_HOTKEYAVAILABLE (0x40) are set on a machine whose contrast theme is off: a read that
        // takes any flag for "on" draws every Windows machine at more contrast.
        Read(contrast: 0x2 | 0x40).Contrast.Should().Be(ContrastLevel.Standard);
        Read(contrast: HCF_HIGHCONTRASTON).Contrast.Should().Be(ContrastLevel.More);
        Read(contrast: HCF_HIGHCONTRASTON | 0x2 | 0x40).Contrast.Should().Be(ContrastLevel.More);
        Read(contrast: 0).Contrast.Should().Be(ContrastLevel.Standard);
    }

    [Fact]
    public void AnimationEffectsTurnedOff_IsLessMotion()
    {
        Read(animations: false).ReducedMotion.Should().BeTrue();
        Read(animations: true).ReducedMotion.Should().BeFalse();
    }

    [Theory]
    [InlineData(1.0, 1f)]
    [InlineData(1.5, 1.5f)]
    [InlineData(2.25, 2.25f)]
    [InlineData(0.0, 1f)]           // a read that failed
    [InlineData(double.NaN, 1f)]
    [InlineData(0.5, 1f)]           // below the documented range: no setting Windows offers
    public void TheTypeScaleIsTheTextScaleFactor_AndAFailedReadIsThePlatformsSize(double factor, float scale) =>
        Read(scale: factor).TypeScale.Factor.Should().Be(scale);

    /// <summary>
    /// The handler's interface id is written in the shell as a constant, since a parameterized interface has none in a
    /// header: it is derived from its signature, as the Windows Runtime derives every one (a version 5 UUID over the
    /// signature in UTF-8, in the namespace <c>11f47ad5-7b73-42c0-abae-878b1e16adee</c>). The derivation is checked
    /// against an id the SDK headers do print, <c>IVector&lt;String&gt;</c>'s, and then gives the constant: a typo in
    /// either the signature or the id fails here, where on Windows it would only be an event that never registers.
    /// </summary>
    [Fact]
    public void TheTextScaleHandlersId_IsTheOneItsSignatureDerives()
    {
        Derived("pinterface({913337e9-11a1-4345-a3a2-4e7f956e222d};string)")
            .Should().Be(new Guid("98b9acc1-4b56-532e-ac73-03d5291cca90"), "windows.foundation.collections.h prints IVector<HSTRING>'s");

        Derived(WindowsSettings.TextScaleFactorChangedHandlerSignature)
            .Should().Be(WindowsSettings.IID_TextScaleFactorChangedHandler);
    }

    private static Guid Derived(string signature)
    {
        var space = new Guid("11f47ad5-7b73-42c0-abae-878b1e16adee").ToByteArray(bigEndian: true);
        var hash = SHA1.HashData([.. space, .. Encoding.UTF8.GetBytes(signature)]);
        var bytes = hash[..16];
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x50);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes, bigEndian: true);
    }

    // ---- On Windows ---------------------------------------------------------------------------------

    /// <summary>
    /// The read against the real system: <c>UISettings</c> activates and answers <c>IUISettings2</c>, its text scale is
    /// in the range Microsoft documents, and the event takes the handler. A wrong interface id or slot is not an error
    /// the compiler sees: it reads as a scale of 1, or as an event that never registers.
    /// </summary>
    [WindowsFact]
    public void OnWindows_TheTextScaleIsRead_AndItsChangeIsRegisteredFor() => OnAWindowsThread(() =>
    {
        using var settings = new WindowsSettings(() => { });

        settings.ReadsTextScale.Should().BeTrue("UISettings activates and answers IUISettings2");
        settings.FollowsTextScale.Should().BeTrue("TextScaleFactorChanged takes the handler");
        settings.Read().TypeScale.Factor.Should().BeInRange(1f, 2.25f);
    });

    [WindowsFact]
    public void OnWindows_TheModeIsOneOfTheTwo() => OnAWindowsThread(() =>
    {
        using var settings = new WindowsSettings();
        settings.Read().Mode.Should().BeOneOf(ThemeMode.Light, ThemeMode.Dark);
    });

    /// <summary>Runs <paramref name="read"/> on a thread joined to COM as the window's is, a single-threaded apartment:
    /// a Windows Runtime class is activated only on a thread that joined.</summary>
    private static void OnAWindowsThread(Action read)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                Com.EnsureInitialized();
                read();
            }
            catch (Exception error)
            {
                failure = error;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null) throw new AggregateException(failure);
    }
}
