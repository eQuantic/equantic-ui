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
    private static readonly Guid IUIAutomationTransformPattern2 = new("6d74d017-6ecb-4381-b38b-3c17a48ff1c2");
    private static readonly Guid IUIAutomationTextPattern = new("32eba289-3583-42c9-9c59-3b6d9a1e9b6a");

    private const uint CoinitMultithreaded = 0;
    private const int HeadingLevelProperty = 30173;

    /// <summary>The patterns the test asks each element for, by UI Automation's id.</summary>
    private static readonly (int Id, string Name)[] Patterns =
    [
        (10000, "Invoke"), (10002, "Value"), (10003, "RangeValue"), (10005, "ExpandCollapse"),
        (10010, "SelectionItem"), (10015, "Toggle"), (10014, "Text"), (10028, "Transform2"),
    ];

    private sealed record Element(string Name, int ControlType, string AutomationId, string[] Patterns);

    private sealed record Read(
        List<Element> Elements,
        int ToggleBefore,
        int ToggleAfter,
        string FieldValue,
        bool FieldIsReadOnly,
        int HeadingLevel,
        Answer UnderSave,
        bool FieldHasKeyboard);

    /// <summary>What answered at a point of the screen: whether it is the element asked about, and what it is, for the
    /// failure to say (#2628).</summary>
    private sealed record Answer(bool IsTheElement, string Found);

    [WindowsFact]
    public void AClient_ReadsTheWindowsElements_ActsOnThem_AndFindsWhereItPoints()
    {
        var read = WithWindow(new UiaSettingsPage(), ReadThroughUiAutomation);

        // What the same page tells every bridge, read from a host of its own: the client must meet exactly these.
        var host = new PhotonHost(new UiaSettingsPage(), PhotonTheme.Instance, TestSettings.Light, 420, 560);
        host.RenderFrame(new DisplayListBuilder());
        var expected = host.Semantics();

        read.Elements.Select(element => (element.Name, element.ControlType)).Should().Equal(
            expected.Select(node => (node.Label, (int)NativeRole.Of(node.Role).Uia)),
            "the client reads the semantics tree in reading order, each node in UI Automation's words");
        read.Elements.Select(element => element.AutomationId).Should().Equal(
            expected.Select(node => node.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        Element Named(string name) => read.Elements.Single(element => element.Name == name);
        Named("Settings").Patterns.Should().BeEmpty("a heading is read, not acted on");
        Named("Agree").Patterns.Should().Equal(["Toggle"], "a check is toggled and never invoked beside it");
        Named("Name").Patterns.Should().Equal(["Value", "Text"], "a field's text and its caret are read through Text (#2180)");
        Named("Volume").Patterns.Should().Equal(["RangeValue"]);
        Named("More").Patterns.Should().Equal(["ExpandCollapse"], "opening carries the press");
        Named("Save").Patterns.Should().Equal(["Invoke"]);
        Named("PIN").Patterns.Should().Equal(["Value", "Text"], "a password's field is a field like another");

        read.HeadingLevel.Should().Be(80051, "HeadingLevel1");
        read.ToggleBefore.Should().Be(0);
        read.ToggleAfter.Should().Be(1, "the toggle ran the checkbox, and the next frame reports it checked");
        read.FieldValue.Should().Be("Ada");
        read.FieldIsReadOnly.Should().BeFalse("a field is typed into");
        read.UnderSave.IsTheElement.Should().BeTrue(
            "the element under the button's centre is the button, and what answered there is {0}", read.UnderSave.Found);
        read.FieldHasKeyboard.Should().BeTrue("SetFocus lands in the field");
    }

    /// <summary>
    /// A point of the screen belongs to the window on top there (#2628). With another window over the button, UI
    /// Automation answers that window's element and the answer says whose it is; with the button's own window on top, it
    /// answers the button. The first half is what the test above met under the cover Windows puts over the screen while
    /// it changes the contrast theme.
    /// </summary>
    [WindowsFact]
    public void APointUnderAnotherWindow_SaysWhoseItIs_AndIsTheButtonsOnceItsOwnWindowIsOnTop()
    {
        var (covered, onTop) = WithWindow(new UiaSettingsPage(), AskUnderAndOnTop);

        covered.IsTheElement.Should().BeFalse("another window is over the button, and it is {0}", covered.Found);
        covered.Found.Should().Contain(CoverWindow.Title, "the answer names the window that covered the button");
        onTop.IsTheElement.Should().BeTrue("the button's own window is on top, and what answered is {0}", onTop.Found);
    }

    /// <summary>
    /// Opens <paramref name="page"/> in a real window, on a single-threaded apartment as an app's is, runs
    /// <paramref name="client"/> over the window's class on a multithreaded one, as an assistive app's calls arrive, and
    /// closes it.
    /// </summary>
    private static T WithWindow<T>(VisualNode page, Func<string, T> client)
    {
        var className = "EQPhoton.Uia." + Guid.NewGuid().ToString("N");
        Exception? windowFailure = null;
        var window = new Thread(() =>
        {
            try
            {
                new PhotonWindow(className, "Settings", 420, 560).Run(page, PhotonTheme.Instance, ThemeMode.Light);
            }
            catch (Exception error)
            {
                windowFailure = error;
            }
        });
        window.SetApartmentState(ApartmentState.STA);
        window.Start();

        T read = default!;
        Exception? clientFailure = null;
        var asking = new Thread(() =>
        {
            try
            {
                read = client(className);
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
        asking.SetApartmentState(ApartmentState.MTA);
        asking.Start();

        asking.Join(TimeSpan.FromMinutes(2)).Should().BeTrue("the client finishes");
        window.Join(TimeSpan.FromMinutes(1)).Should().BeTrue("the window closes when the client is done");
        // The window's first: a client that waited for a window that never opened fails for that window's reason.
        windowFailure.Should().BeNull();
        clientFailure.Should().BeNull();
        return read;
    }

    /// <summary>What a client read of the "Name" field through its text pattern (#2180).</summary>
    private sealed record TextRead(
        int Supported,
        string Document,
        int Visible,
        string Caret,
        int CaretAgainstTheEnd,
        int Moved,
        string Character,
        string Selected,
        string Found,
        bool FoundNoAttribute,
        ushort ReadOnlyType,
        short ReadOnly,
        ushort FontType,
        bool EnclosedByTheField,
        int Children,
        bool ChildRefused,
        bool SecondSelectionRefused,
        bool CloneIsTheSame,
        string StartMoved,
        string EndPlaced,
        string AtAPoint,
        bool NameIsPassword,
        bool PinIsPassword,
        string PinText);

    /// <summary>
    /// A field's text and its caret, read by a real UI Automation client through every entry point of the text pattern
    /// and of its ranges (#2180): the document, the caret's range at the end of the text once the keyboard landed, a
    /// character before it, the selection a range's Select made, a search, the attributes, and the refusals.
    /// </summary>
    [WindowsFact]
    public void AClient_ReadsAFieldsTextAndCaret_ThroughTheTextPattern()
    {
        var read = WithWindow(new UiaSettingsPage(), ReadTextThroughUiAutomation);

        read.Supported.Should().Be(1, "SupportedTextSelection_Single");
        read.Document.Should().Be("Ada");
        read.Visible.Should().Be(1, "the whole text is one visible range");
        read.Caret.Should().BeEmpty("the selection of a field the keyboard landed in is its caret, a range of nothing");
        read.CaretAgainstTheEnd.Should().Be(0, "the caret stands at the end of the text");
        read.Moved.Should().Be(-1);
        read.Character.Should().Be("a", "one character back from the end, grown to the character");
        read.Selected.Should().Be("a", "the range's Select moved the field's selection, and the next frame reports it");
        read.Found.Should().Be("da");
        read.FoundNoAttribute.Should().BeTrue();
        read.ReadOnlyType.Should().Be(11, "VT_BOOL");
        read.ReadOnly.Should().Be(0, "a field is typed into");
        read.FontType.Should().Be(13, "an attribute the node does not know is UI Automation's not-supported value");
        read.EnclosedByTheField.Should().BeTrue();
        read.Children.Should().Be(0);
        read.ChildRefused.Should().BeTrue("a field has no child to range over");
        read.SecondSelectionRefused.Should().BeTrue("a field holds one selection");
        read.CloneIsTheSame.Should().BeTrue();
        read.StartMoved.Should().Be("da", "the start moved one character on");
        read.EndPlaced.Should().Be("d", "the end placed at the selection's start");
        read.AtAPoint.Should().BeEmpty("a point is answered with a range of nothing");
        read.NameIsPassword.Should().BeFalse();
        read.PinIsPassword.Should().BeTrue("a password's field says so, as type=password does (#2256)");
        read.PinText.Should().Be("\u2022\u2022\u2022\u2022", "a reader is handed the dots, never the secret");
    }

    private static TextRead ReadTextThroughUiAutomation(string className)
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
            var (rootOf, walkerOf) = ((IntPtr)root, (IntPtr)walker);
            var ours = Until(() => Children(walkerOf, rootOf, held), elements => elements.Count(Ours) > 0,
                "the bridge's elements").Where(Ours).ToList();
            var field = ours.Single(element => Text(element, 23) == "Name");

            Check(((delegate* unmanaged<void*, int>)Com.Method((void*)field, 3))((void*)field), "SetFocus");
            Until(() => Integer(field, 26), has => has != 0, "the field to hold the keyboard");

            var pattern = PatternAs(field, 10014, IUIAutomationTextPattern);
            held.Add(pattern);
            var supported = Integer(pattern, 8);
            var document = Out(pattern, 7, "get_DocumentRange", held);
            var visible = Ranges(Out(pattern, 6, "GetVisibleRanges", held), held).Count;

            // The caret, once the frame after the landing drew.
            var caret = Until(() => Ranges(Out(pattern, 5, "GetSelection", held), held), ranges => ranges.Count == 1,
                "the field's caret")[0];
            var caretText = RangeText(caret);
            var against = 0;
            Check(((delegate* unmanaged<void*, int, void*, int, int*, int>)Com.Method((void*)caret, 5))(
                (void*)caret, 0, (void*)document, 1, &against), "CompareEndpoints");

            var moved = 0;
            Check(((delegate* unmanaged<void*, int, int, int*, int>)Com.Method((void*)caret, 13))(
                (void*)caret, 0, -1, &moved), "Move");
            Check(((delegate* unmanaged<void*, int, int>)Com.Method((void*)caret, 6))((void*)caret, 0),
                "ExpandToEnclosingUnit");
            var character = RangeText(caret);

            Check(((delegate* unmanaged<void*, int>)Com.Method((void*)caret, 16))((void*)caret), "Select");
            var selected = Until(() => RangeText(Ranges(Out(pattern, 5, "GetSelection", held), held)[0]),
                text => text == "a", "the selection to be reported");

            var foundText = RangeText(Sought(document, "da", held));

            var asked = default(UiaVariant);
            void* byAttribute = null;
            Check(((delegate* unmanaged<void*, int, UiaVariant, int, void**, int>)Com.Method((void*)document, 7))(
                (void*)document, 40015, asked, 0, &byAttribute), "FindAttribute");
            if (byAttribute is not null) held.Add((IntPtr)byAttribute);

            var readOnly = default(UiaVariant);
            Check(((delegate* unmanaged<void*, int, UiaVariant*, int>)Com.Method((void*)document, 9))(
                (void*)document, 40015, &readOnly), "GetAttributeValue(IsReadOnly)");
            var readOnlyValue = *(short*)((byte*)&readOnly + 8);
            var font = default(UiaVariant);
            Check(((delegate* unmanaged<void*, int, UiaVariant*, int>)Com.Method((void*)document, 9))(
                (void*)document, 40005, &font), "GetAttributeValue(FontName)");
            var fontType = font.Type;
            if (fontType == 13) Com.Release(*(void**)((byte*)&font + 8));

            var rectangles = IntPtr.Zero;
            Check(((delegate* unmanaged<void*, IntPtr*, int>)Com.Method((void*)document, 10))((void*)document, &rectangles),
                "GetBoundingRectangles");
            if (rectangles != IntPtr.Zero) SafeArrayDestroy(rectangles);

            var enclosing = Out(document, 11, "GetEnclosingElement", held);
            var same = 0;
            Check(((delegate* unmanaged<void*, void*, void*, int*, int>)Com.Method(automation, 3))(
                automation, (void*)enclosing, (void*)field, &same), "CompareElements");

            var children = Out(document, 20, "GetChildren", held);
            var childCount = Integer(children, 3);

            void* fromChild = null;
            var childHr = ((delegate* unmanaged<void*, void*, void**, int>)Com.Method((void*)pattern, 4))(
                (void*)pattern, (void*)field, &fromChild);
            if (fromChild is not null) held.Add((IntPtr)fromChild);
            var secondHr = ((delegate* unmanaged<void*, int>)Com.Method((void*)document, 17))((void*)document);
            Check(((delegate* unmanaged<void*, int, int>)Com.Method((void*)document, 19))((void*)document, 1),
                "ScrollIntoView");
            _ = ((delegate* unmanaged<void*, int>)Com.Method((void*)document, 18))((void*)document);

            var clone = Out(document, 3, "Clone", held);
            var cloneSame = 0;
            Check(((delegate* unmanaged<void*, void*, int*, int>)Com.Method((void*)clone, 4))(
                (void*)clone, (void*)document, &cloneSame), "Compare");
            var startMoved = 0;
            Check(((delegate* unmanaged<void*, int, int, int, int*, int>)Com.Method((void*)clone, 14))(
                (void*)clone, 0, 0, 1, &startMoved), "MoveEndpointByUnit");
            var afterStart = RangeText(clone);
            var selection = Ranges(Out(pattern, 5, "GetSelection", held), held)[0];
            Check(((delegate* unmanaged<void*, int, void*, int, int>)Com.Method((void*)clone, 15))(
                (void*)clone, 1, (void*)selection, 0), "MoveEndpointByRange");
            var afterEnd = RangeText(clone);

            var point = new POINT { X = 1, Y = 1 };
            void* atPoint = null;
            Check(((delegate* unmanaged<void*, POINT, void**, int>)Com.Method((void*)pattern, 3))(
                (void*)pattern, point, &atPoint), "RangeFromPoint");
            held.Add((IntPtr)atPoint);

            var pin = ours.Single(element => Text(element, 23) == "PIN");
            var pinPattern = PatternAs(pin, 10014, IUIAutomationTextPattern);
            held.Add(pinPattern);
            var pinText = RangeText(Out(pinPattern, 7, "get_DocumentRange", held));

            return new TextRead(supported, RangeText(document), visible, caretText, against, moved, character, selected,
                foundText, byAttribute is null, readOnly.Type, readOnlyValue, fontType, same != 0, childCount,
                childHr < 0, secondHr < 0, cloneSame != 0, afterStart, afterEnd, RangeText((IntPtr)atPoint),
                Integer(field, 35) != 0, Integer(pin, 35) != 0, pinText);
        }
        finally
        {
            foreach (var instance in held) Com.Release((void*)instance);
            Com.Release(walker);
            Com.Release(root);
            Com.Release(automation);
        }
    }

    /// <summary>What a client read of a map that two fingers scale, and what each of its calls did (#1663).</summary>
    private sealed record ZoomRead(bool CanZoom, bool CanMove, bool CanResize, bool CanRotate, double Level, double Least, double Most,
        string Smaller, string Larger, string LargerStill, bool LevelRefused, bool MoveRefused, bool ResizeRefused, bool TurnRefused);

    /// <summary>
    /// A client zooms what two fingers scale, a step at a time, through every entry point of the Transform2 pattern (#1663).
    /// The map says its zoom on a text beside it, which the client reads back.
    /// </summary>
    [WindowsFact]
    public void AClient_ZoomsWhatTwoFingersScale_ThroughTheTransformPattern()
    {
        var read = WithWindow(new ZoomPage(), ZoomThroughUiAutomation);

        (read.CanZoom, read.CanMove, read.CanResize, read.CanRotate).Should().Be((true, false, false, false));
        double[] levels = [read.Level, read.Least, read.Most];
        levels.Should().OnlyContain(level => double.IsNaN(level), "the app keeps the level");
        (read.Smaller, read.Larger, read.LargerStill).Should().Be(("80%", "100%", "125%"), "a step each, the small one and the large one alike");
        (read.LevelRefused, read.MoveRefused, read.ResizeRefused, read.TurnRefused).Should().Be((true, true, true, true));
    }

    /// <summary>A map of no picture, and its zoom in words.</summary>
    private sealed class ZoomPage : StatefulComponent
    {
        private float _zoom = 1;
        private float _from = 1;

        public override VisualNode Build(ComponentContext context) => new Column
        {
            new Scalable(new Box(new BoxStyle { Width = 200, Height = 100 }), now => SetState(() => _zoom = _from * now.Scale),
                onStart: _ => _from = _zoom, label: "Map"),
            new Text($"{MathF.Round(_zoom * 100)}%", TypeRole.BodyM),
        };
    }

    private static ZoomRead ZoomThroughUiAutomation(string className)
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
            var (rootOf, walkerOf) = ((IntPtr)root, (IntPtr)walker);
            var map = Until(() => Children(walkerOf, rootOf, held), elements => elements.Any(Ours),
                "the bridge's elements").Where(Ours).Single(element => Text(element, 23) == "Map");
            var pattern = PatternAs(map, 10028, IUIAutomationTransformPattern2);
            held.Add(pattern);

            double Number(int slot, string what)
            {
                double value = 0;
                Check(((delegate* unmanaged<void*, double*, int>)Com.Method((void*)pattern, slot))((void*)pattern, &value), what);
                return value;
            }

            // The zoom the page says after a step: the frame that draws it comes after the call.
            string Step(int unit, string expected)
            {
                Check(((delegate* unmanaged<void*, int, int>)Com.Method((void*)pattern, 13))((void*)pattern, unit), "ZoomByUnit");
                return Until(() => Children(walkerOf, rootOf, held).Where(Ours).Select(element => Text(element, 23))
                    .Single(name => name.EndsWith('%')), said => said == expected, $"the map to be at {expected}");
            }

            bool Refused(int slot) =>
                ((delegate* unmanaged<void*, double, int>)Com.Method((void*)pattern, slot))((void*)pattern, 2) < 0;
            bool RefusedPair(int slot) =>
                ((delegate* unmanaged<void*, double, double, int>)Com.Method((void*)pattern, slot))((void*)pattern, 2, 2) < 0;

            return new ZoomRead(Integer(pattern, 14) != 0, Integer(pattern, 6) != 0, Integer(pattern, 7) != 0,
                Integer(pattern, 8) != 0, Number(16, "CurrentZoomLevel"), Number(18, "CurrentZoomMinimum"),
                Number(20, "CurrentZoomMaximum"), Step(2, "80%"), Step(4, "100%"), Step(3, "125%"),
                Refused(12), RefusedPair(3), RefusedPair(4), Refused(5));
        }
        finally
        {
            foreach (var instance in held) Com.Release((void*)instance);
            Com.Release(walker);
            Com.Release(root);
            Com.Release(automation);
        }
    }

    /// <summary>What a client read of a code field of 40 lines while its caret moved down it (#2262).</summary>
    private sealed record CodeRead(string Early, string Late, string Caret, string Document, string Visible, string Value);

    /// <summary>
    /// The spans a client holds of a code field keep their text while the caret moves down it, one real key at a time
    /// (#2262): the document is the whole text, and no longer the lines around the caret, which are others after each move.
    /// </summary>
    [WindowsFact]
    public void AClient_HoldingSpansOfACodeField_KeepsTheirText_WhileTheCaretMovesDownIt()
    {
        var text = string.Join("\n", Enumerable.Range(1, 40).Select(line => $"line {line}"));
        var page = new Focus(new CodeSurface(new Text("lines", TypeRole.BodyM),
            new eQuantic.UI.Code.CodeEditorController(text, eQuantic.UI.Code.CodeLanguages.PlainText))
            { Label = "Code" }, autofocus: true);

        var read = WithWindow(page, ReadCodeThroughUiAutomation);

        read.Early.Should().Be("line 3");
        read.Late.Should().Be("line 30");
        read.Caret.Should().Be("line 26\n");
        read.Document.Should().Be(text);
        read.Value.Should().Be(text, "one element says one text");
        read.Visible.Should().StartWith("line 16\n").And.EndWith("\nline 36", "what shows is the lines around the caret");
    }

    private static CodeRead ReadCodeThroughUiAutomation(string className)
    {
        const int WM_KEYDOWN = 0x0100;
        const int VK_DOWN = 0x28;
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
            var (rootOf, walkerOf) = ((IntPtr)root, (IntPtr)walker);
            var field = Until(() => Children(walkerOf, rootOf, held), elements => elements.Any(Ours),
                "the bridge's elements").Where(Ours).Single(element => Text(element, 23) == "Code");
            Until(() => Integer(field, 26), has => has != 0, "the field to hold the keyboard");

            var pattern = PatternAs(field, 10014, IUIAutomationTextPattern);
            held.Add(pattern);
            var document = Out(pattern, 7, "get_DocumentRange", held);
            var early = Sought(document, "line 3", held);
            var late = Sought(document, "line 30", held);

            // The line the caret stands on, asked of the field each time: the keys below are the window's own messages.
            string CaretLine()
            {
                var caret = Ranges(Out(pattern, 5, "GetSelection", held), held).Single();
                Check(((delegate* unmanaged<void*, int, int>)Com.Method((void*)caret, 6))((void*)caret, 3),
                    "ExpandToEnclosingUnit(Line)");
                return RangeText(caret);
            }
            for (var line = 2; line <= 26; line++)
            {
                PostMessageW(hwnd, WM_KEYDOWN, VK_DOWN, 1);
                var expected = $"line {line}\n";
                Until(CaretLine, at => at == expected, $"the caret to reach {expected.TrimEnd()}");
            }

            var value = PatternAs(field, 10002, IUIAutomationValuePattern);
            held.Add(value);
            return new CodeRead(RangeText(early), RangeText(late), CaretLine(), RangeText(document),
                RangeText(Ranges(Out(pattern, 6, "GetVisibleRanges", held), held).Single()), Text(value, 4));
        }
        finally
        {
            foreach (var instance in held) Com.Release((void*)instance);
            Com.Release(walker);
            Com.Release(root);
            Com.Release(automation);
        }
    }

    /// <summary>The span of <paramref name="range"/> that holds <paramref name="text"/>, kept in <paramref name="held"/>.</summary>
    private static IntPtr Sought(IntPtr range, string text, List<IntPtr> held)
    {
        var sought = Marshal.StringToBSTR(text);
        void* found = null;
        try
        {
            Check(((delegate* unmanaged<void*, IntPtr, int, int, void**, int>)Com.Method((void*)range, 8))(
                (void*)range, sought, 0, 0, &found), "FindText");
        }
        finally
        {
            Marshal.FreeBSTR(sought);
        }
        if (found is null) throw new InvalidOperationException($"no span of the document holds \"{text}\"");
        held.Add((IntPtr)found);
        return (IntPtr)found;
    }

    /// <summary>An interface pointer a getter at <paramref name="slot"/> answers, kept in <paramref name="held"/>.</summary>
    private static IntPtr Out(IntPtr instance, int slot, string call, List<IntPtr> held)
    {
        void* result = null;
        Check(((delegate* unmanaged<void*, void**, int>)Com.Method((void*)instance, slot))((void*)instance, &result), call);
        if (result is not null) held.Add((IntPtr)result);
        return (IntPtr)result;
    }

    /// <summary>The ranges of an <c>IUIAutomationTextRangeArray</c>, each kept in <paramref name="held"/>.</summary>
    private static List<IntPtr> Ranges(IntPtr array, List<IntPtr> held)
    {
        var ranges = new List<IntPtr>();
        for (var i = 0; i < Integer(array, 3); i++)
        {
            void* range = null;
            Check(((delegate* unmanaged<void*, int, void**, int>)Com.Method((void*)array, 4))((void*)array, i, &range),
                "GetElement");
            held.Add((IntPtr)range);
            ranges.Add((IntPtr)range);
        }
        return ranges;
    }

    /// <summary>A range's whole text (<c>GetText(-1)</c>).</summary>
    private static string RangeText(IntPtr range)
    {
        IntPtr text = IntPtr.Zero;
        Check(((delegate* unmanaged<void*, int, IntPtr*, int>)Com.Method((void*)range, 12))((void*)range, -1, &text),
            "GetText");
        if (text == IntPtr.Zero) return "";
        var read = Marshal.PtrToStringBSTR(text);
        Marshal.FreeBSTR(text);
        return read;
    }

    [DllImport("oleaut32.dll")]
    private static extern int SafeArrayDestroy(IntPtr array);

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

            // On top first: at a point of the screen the window on top there answers.
            ScreenPoint.PutOnTop(hwnd);
            var underSave = AtTheCentreOf(automation, Find("Save"));

            // The keyboard into the field, which the next frame reports.
            var field = Find("Name");
            Check(((delegate* unmanaged<void*, int>)Com.Method((void*)field, 3))((void*)field), "SetFocus");
            var focused = Until(() => Integer(field, 26), has => has != 0, "the field to hold the keyboard") != 0;

            return new Read(elements, before, after, fieldValue, readOnly, heading, underSave, focused);
        }
        finally
        {
            foreach (var element in held) Com.Release((void*)element);
            Com.Release(walker);
            Com.Release(root);
            Com.Release(automation);
        }
    }

    /// <summary>
    /// The save button's centre asked twice: with another window over it, and with its own window put on top.
    /// </summary>
    private static (Answer Covered, Answer OnTop) AskUnderAndOnTop(string className)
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
            var (rootOf, walkerOf) = ((IntPtr)root, (IntPtr)walker);
            var save = Until(() => Children(walkerOf, rootOf, held), elements => elements.Count(Ours) > 0,
                "the bridge's elements").Where(Ours).Single(element => Text(element, 23) == "Save");

            using var cover = new CoverWindow(hwnd);
            var covered = AtTheCentreOf(automation, save);
            ScreenPoint.PutOnTop(hwnd);
            return (covered, AtTheCentreOf(automation, save));
        }
        finally
        {
            foreach (var element in held) Com.Release((void*)element);
            Com.Release(walker);
            Com.Release(root);
            Com.Release(automation);
        }
    }

    /// <summary>What answers at the centre of <paramref name="element"/>, in the screen's pixels as UI Automation gave
    /// them. The window on top there answers, so the caller puts its own on top first (<see cref="ScreenPoint"/>).</summary>
    private static Answer AtTheCentreOf(void* automation, IntPtr element)
    {
        var box = default(RECT);
        Check(((delegate* unmanaged<void*, RECT*, int>)Com.Method((void*)element, 43))((void*)element, &box),
            "get_CurrentBoundingRectangle");
        var centre = new POINT { X = (box.Left + box.Right) / 2, Y = (box.Top + box.Bottom) / 2 };
        void* found = null;
        Check(((delegate* unmanaged<void*, POINT, void**, int>)Com.Method(automation, 7))(automation, centre, &found),
            "ElementFromPoint");
        try
        {
            var same = 0;
            Check(((delegate* unmanaged<void*, void*, void*, int*, int>)Com.Method(automation, 3))(
                automation, found, (void*)element, &same), "CompareElements");
            return new Answer(same != 0,
                $"the element \"{Text((IntPtr)found, 23)}\" of class \"{Text((IntPtr)found, 30)}\" and control type "
                + $"{Integer((IntPtr)found, 21)}, of {ScreenPoint.ProcessName(Integer((IntPtr)found, 20))}, at "
                + $"({centre.X}, {centre.Y}), where {ScreenPoint.Describe(ScreenPoint.WindowAt(centre))} is on top");
        }
        finally
        {
            Com.Release(found);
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
