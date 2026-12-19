using System.Runtime.Versioning;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the real-window run says covers its window when it goes silent (#2440). The window floats on layer 3, so a
/// window that covers it is on a layer above the normal one: another application's floating panel, a system alert. The
/// run read the normal layer alone, and a run covered again would have printed "above: none". The windows here are
/// built the way Core Graphics describes them, so the case runs without a screen to put a panel on.
/// </summary>
[SupportedOSPlatform("macos")]
public class MacLifecycleWindowCoverTests
{
    [MacFact]
    public void AWindowOnALayerAboveTheNormalOne_IsNamedWithItsLayer()
    {
        var named = Covering(("Cover", 3), ("Alert", 8), ("Dock", 20), ("Notes", 0));

        named.Should().Contain("Cover layer 3 { Height = 50; Width = 100; X = 10; Y = 20; }",
            "another application's floating panel is the window a floating window can be covered by");
        named.Should().Contain("Alert layer 8").And.Contain("Dock layer 20").And.Contain("Notes layer 0");
    }

    [MacFact]
    public void TheMenuBarAndItsItems_AreNotNamed_ForTheyAreAboveEveryWindow()
    {
        Covering(("Window Server", 24), ("Control Centre", 25)).Should().Be("none");
        Covering(("Window Server", 24), ("Cover", 3)).Should().NotContain("Window Server").And.Contain("Cover layer 3");
    }

    private static string Covering(params (string Owner, long Layer)[] windows)
    {
        var list = Send(objc_getClass("NSMutableArray"), Sel("new"));
        try
        {
            foreach (var (owner, layer) in windows)
            {
                var info = Send(objc_getClass("NSMutableDictionary"), Sel("new"));
                var bounds = Send(objc_getClass("NSMutableDictionary"), Sel("new"));
                foreach (var (key, value) in new[] { ("X", 10L), ("Y", 20L), ("Width", 100L), ("Height", 50L) })
                    SendVoid(bounds, Sel("setObject:forKey:"), Number(value), NSString(key));
                SendVoid(info, Sel("setObject:forKey:"), Number(layer), NSString("kCGWindowLayer"));
                SendVoid(info, Sel("setObject:forKey:"), NSString(owner), NSString("kCGWindowOwnerName"));
                SendVoid(info, Sel("setObject:forKey:"), bounds, NSString("kCGWindowBounds"));
                SendVoid(list, Sel("addObject:"), info);
                SendVoid(bounds, Sel("release"));
                SendVoid(info, Sel("release"));
            }
            return MacLifecycleWindowHost.Covering(list);
        }
        finally
        {
            SendVoid(list, Sel("release"));
        }
    }

    private static IntPtr Number(long value) => Send(objc_getClass("NSNumber"), Sel("numberWithLong:"), value);
}
