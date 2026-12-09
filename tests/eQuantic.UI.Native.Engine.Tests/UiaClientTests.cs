using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Native.Shell.Windows.Accessibility;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A real window read by a real UI Automation CLIENT (#310), the way Narrator, NVDA and Inspect read it:
/// <c>CUIAutomation</c> on a thread of its own asks the window for its elements through <c>WM_GETOBJECT</c>,
/// walks them, reads each one's name, control type and patterns, toggles a checkbox through the Toggle pattern
/// and waits for the frame that reports it, finds the element under a point, and puts the keyboard in a field.
/// <para>
/// Every entry point of the bridge's vtables is a hand-numbered slot that no compiler checks, and this is the
/// one place they are all called through the system that will call them. The window runs on a single-threaded
/// apartment, as an app's does, and the client on a multithreaded one, as an assistive app's calls arrive.
/// </para>
/// </summary>
[SupportedOSPlatform("windows")]
public unsafe class UiaClientTests
{
    private static readonly Guid CUIAutomation = new("ff48dba4-60ef-4201-aa87-54103eef594e");
    private static readonly Guid IUIAutomation = new("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee");
    private static readonly Guid IUIAutomationTogglePattern = new("94cf8058-9b8d-4ab9-8bfd-4cd0a33c8c70");
    private static readonly Guid IUIAutomationValuePattern = new("a94cd8b1-0844-4cd6-9d2d-640537ab39e9");

    private const uint CoinitMultithreaded = 0;
    private const int HeadingLevelProperty = 30173;

    /// <summary>The patterns the test asks each element for, by UI Automation's id.</summary>
    private static readonly (int Id, string Name)[] Patterns =
    [
        (10000, "Invoke"), (10002, "Value"), (10003, "RangeValue"), (10005, "ExpandCollapse"),
        (10010, "SelectionItem"), (10015, "Toggle"),
    ];

    private sealed record Element(string Name, int ControlType, string AutomationId, string[] Patterns);

    private sealed record Read(
        List<Element> Elements,
        int ToggleBefore,
        int ToggleAfter,
        string FieldValue,
        bool FieldIsReadOnly,
        int HeadingLevel,
        bool PointFindsSave,
        bool FieldHasKeyboard);

    [WindowsFact]
    public void AClient_ReadsTheWindowsElements_ActsOnThem_AndFindsWhereItPoints()
    {
        var className = "EQPhoton.Uia." + Guid.NewGuid().ToString("N");

        Exception? windowFailure = null;
        var window = new Thread(() =>
        {
            try
            {
                new PhotonWindow(className, "Settings", 420, 560)
                    .Run(new UiaSettingsPage(), PhotonTheme.Instance, ThemeMode.Light);
            }
            catch (Exception error)
            {
                windowFailure = error;
            }
        });
        window.SetApartmentState(ApartmentState.STA);
        window.Start();

        Read? read = null;
        Exception? clientFailure = null;
        var client = new Thread(() =>
        {
            try
            {
                read = ReadThroughUiAutomation(className);
            }
            catch (Exception error)
            {
                clientFailure = error;
            }
            finally
            {
                PostMessageW(FindWindowW(className, null), WM_CLOSE, 0, 0);
            }
        });
        client.SetApartmentState(ApartmentState.MTA);
        client.Start();

        client.Join(TimeSpan.FromMinutes(2)).Should().BeTrue("the client finishes");
        window.Join(TimeSpan.FromMinutes(1)).Should().BeTrue("the window closes when the client is done");
        clientFailure.Should().BeNull();
        windowFailure.Should().BeNull();

        // What the same page tells every bridge, read from a host of its own: the client must meet exactly these.
        var host = new PhotonHost(new UiaSettingsPage(), PhotonTheme.Instance, ThemeMode.Light, 420, 560);
        host.RenderFrame(new DisplayListBuilder());
        var expected = host.Semantics();

        read!.Elements.Select(element => (element.Name, element.ControlType)).Should().Equal(
            expected.Select(node => (node.Label, (int)NativeRole.Of(node.Role).Uia)),
            "the client reads the semantics tree in reading order, each node in UI Automation's words");
        read.Elements.Select(element => element.AutomationId).Should().Equal(
            expected.Select(node => node.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        Element Named(string name) => read.Elements.Single(element => element.Name == name);
        Named("Settings").Patterns.Should().BeEmpty("a heading is read, not acted on");
        Named("Agree").Patterns.Should().Equal(["Toggle"], "a check is toggled and never invoked beside it");
        Named("Name").Patterns.Should().Equal(["Value"]);
        Named("Volume").Patterns.Should().Equal(["RangeValue"]);
        Named("More").Patterns.Should().Equal(["ExpandCollapse"], "opening carries the press");
        Named("Save").Patterns.Should().Equal(["Invoke"]);

        read.HeadingLevel.Should().Be(80051, "HeadingLevel1");
        read.ToggleBefore.Should().Be(0);
        read.ToggleAfter.Should().Be(1, "the toggle ran the checkbox, and the next frame reports it checked");
        read.FieldValue.Should().Be("Ada");
        read.FieldIsReadOnly.Should().BeFalse("a field is typed into");
        read.PointFindsSave.Should().BeTrue("the element under the button's centre is the button");
        read.FieldHasKeyboard.Should().BeTrue("SetFocus lands in the field");
    }

    // ---- The client ------------------------------------------------------------------------------

    private static Read ReadThroughUiAutomation(string className)
    {
        Com.CoInitializeEx(IntPtr.Zero, CoinitMultithreaded);
        var hwnd = Until(() => FindWindowW(className, null), hwnd => hwnd != IntPtr.Zero, "the window to open");

        var automation = Com.Create(CUIAutomation, IUIAutomation);
        void* root = null;
        void* walker = null;
        var held = new List<IntPtr>();
        try
        {
            Check(((delegate* unmanaged<void*, IntPtr, void**, int>)Com.Method(automation, 6))(automation, hwnd, &root),
                "ElementFromHandle");
            Check(((delegate* unmanaged<void*, void**, int>)Com.Method(automation, 16))(automation, &walker),
                "get_RawViewWalker");

            // The window's own children are its frame's (the title bar) and the bridge's, named by the node's id:
            // read until the first frame has drawn and the bridge's are there.
            var (rootOf, walkerOf) = ((IntPtr)root, (IntPtr)walker);
            var children = Until(() => Children(walkerOf, rootOf, held), elements => elements.Count(Ours) > 0,
                "the bridge's elements");
            var ours = children.Where(Ours).ToList();
            var elements = ours.Select(element => new Element(
                Text(element, 23), Integer(element, 21), Text(element, 29), PatternsOf(element))).ToList();

            IntPtr Find(string name) => ours[elements.FindIndex(element => element.Name == name)];

            // The checkbox, through the Toggle pattern, and the frame that answers.
            var toggle = PatternAs(Find("Agree"), 10015, IUIAutomationTogglePattern);
            var before = Integer(toggle, 4);
            Check(((delegate* unmanaged<void*, int>)Com.Method((void*)toggle, 3))((void*)toggle), "Toggle");
            var after = Until(() => Integer(toggle, 4), state => state == 1, "the toggle to be reported");
            Com.Release((void*)toggle);

            var value = PatternAs(Find("Name"), 10002, IUIAutomationValuePattern);
            var fieldValue = Text(value, 4);
            var readOnly = Integer(value, 5) != 0;
            Com.Release((void*)value);

            var heading = HeadingLevelOf(Find("Settings"));

            // The element under the save button's centre, in the screen's pixels as UI Automation gave them.
            var save = Find("Save");
            var box = default(RECT);
            Check(((delegate* unmanaged<void*, RECT*, int>)Com.Method((void*)save, 43))((void*)save, &box),
                "get_CurrentBoundingRectangle");
            var centre = new POINT { X = (box.Left + box.Right) / 2, Y = (box.Top + box.Bottom) / 2 };
            void* found = null;
            Check(((delegate* unmanaged<void*, POINT, void**, int>)Com.Method(automation, 7))(automation, centre, &found),
                "ElementFromPoint");
            var same = 0;
            Check(((delegate* unmanaged<void*, void*, void*, int*, int>)Com.Method(automation, 3))(
                automation, found, (void*)save, &same), "CompareElements");
            Com.Release(found);

            // The keyboard into the field, which the next frame reports.
            var field = Find("Name");
            Check(((delegate* unmanaged<void*, int>)Com.Method((void*)field, 3))((void*)field), "SetFocus");
            var focused = Until(() => Integer(field, 26), has => has != 0, "the field to hold the keyboard") != 0;

            return new Read(elements, before, after, fieldValue, readOnly, heading, same != 0, focused);
        }
        finally
        {
            foreach (var element in held) Com.Release((void*)element);
            Com.Release(walker);
            Com.Release(root);
            Com.Release(automation);
        }
    }

    /// <summary>An element of the bridge's: its AutomationId is its node's id, a number.</summary>
    private static bool Ours(IntPtr element) => int.TryParse(Text(element, 29), out _);

    /// <summary>The window's children in the raw view, each kept in <paramref name="held"/> to be released.</summary>
    private static List<IntPtr> Children(IntPtr walkerOf, IntPtr parentOf, List<IntPtr> held)
    {
        var walker = (void*)walkerOf;
        var parent = (void*)parentOf;
        var children = new List<IntPtr>();
        void* child = null;
        Check(((delegate* unmanaged<void*, void*, void**, int>)Com.Method(walker, 4))(walker, parent, &child),
            "GetFirstChildElement");
        while (child is not null)
        {
            children.Add((IntPtr)child);
            held.Add((IntPtr)child);
            void* next = null;
            Check(((delegate* unmanaged<void*, void*, void**, int>)Com.Method(walker, 6))(walker, child, &next),
                "GetNextSiblingElement");
            child = next;
        }
        return children;
    }

    private static string[] PatternsOf(IntPtr element)
    {
        var offered = new List<string>();
        foreach (var (id, name) in Patterns)
        {
            void* pattern = null;
            Check(((delegate* unmanaged<void*, int, void**, int>)Com.Method((void*)element, 16))(
                (void*)element, id, &pattern), $"GetCurrentPattern({name})");
            if (pattern is null) continue;
            offered.Add(name);
            Com.Release(pattern);
        }
        return offered.ToArray();
    }

    private static IntPtr PatternAs(IntPtr element, int pattern, Guid iid)
    {
        void* provider = null;
        Check(((delegate* unmanaged<void*, int, Guid*, void**, int>)Com.Method((void*)element, 14))(
            (void*)element, pattern, &iid, &provider), "GetCurrentPatternAs");
        if (provider is null) throw new InvalidOperationException($"Pattern {pattern} is not offered.");
        return (IntPtr)provider;
    }

    private static int HeadingLevelOf(IntPtr element)
    {
        var value = default(UiaVariant);
        Check(((delegate* unmanaged<void*, int, UiaVariant*, int>)Com.Method((void*)element, 10))(
            (void*)element, HeadingLevelProperty, &value), "GetCurrentPropertyValue(HeadingLevel)");
        value.Type.Should().Be(3, "VT_I4");
        return *(int*)((byte*)&value + 8);
    }

    /// <summary>A <c>BSTR</c> getter at <paramref name="slot"/>.</summary>
    private static string Text(IntPtr instance, int slot)
    {
        IntPtr text = IntPtr.Zero;
        Check(((delegate* unmanaged<void*, IntPtr*, int>)Com.Method((void*)instance, slot))((void*)instance, &text),
            $"string at slot {slot}");
        if (text == IntPtr.Zero) return "";
        var read = Marshal.PtrToStringBSTR(text);
        Marshal.FreeBSTR(text);
        return read;
    }

    /// <summary>An <c>int</c> or <c>BOOL</c> getter at <paramref name="slot"/>.</summary>
    private static int Integer(IntPtr instance, int slot)
    {
        var value = 0;
        Check(((delegate* unmanaged<void*, int*, int>)Com.Method((void*)instance, slot))((void*)instance, &value),
            $"integer at slot {slot}");
        return value;
    }

    private static void Check(int hr, string call)
    {
        if (hr < 0) throw new InvalidOperationException($"{call} failed: HRESULT 0x{hr:X8}.");
    }

    /// <summary>Asks <paramref name="probe"/> until <paramref name="done"/> holds, for up to twenty seconds.</summary>
    private static T Until<T>(Func<T> probe, Func<T, bool> done, string what)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (true)
        {
            var value = probe();
            if (done(value)) return value;
            if (DateTime.UtcNow > deadline) throw new TimeoutException($"Waited twenty seconds for {what}.");
            Thread.Sleep(20);
        }
    }
}
