using System.Runtime.InteropServices;
using eQuantic.UI.Native.Shell.Apple;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// The window's content view, defined at RUNTIME so it can override one method: the one AppKit
/// calls while it is resizing.
/// <para>
/// A live resize never returns to the app's own loop — AppKit runs its own inside <c>sendEvent:</c>
/// until the button comes up — and it hands out no time there either: a run-loop observer and a
/// common-modes timer were both tried in the real window and neither fired once. What AppKit DOES
/// do is send <c>setFrameSize:</c> to the content view on every step of the drag. Overriding it is
/// the only place the frame can be re-measured while the edge is still moving.
/// </para>
/// <para>
/// One class, one method, one callback into managed code. The callback is a static field rather
/// than an instance variable because there is exactly one window per process on this head, and a
/// GCHandle for a singleton is bookkeeping that buys nothing.
/// </para>
/// </summary>
internal static class PhotonContentView
{
    private delegate void SetFrameSize(IntPtr self, IntPtr selector, CGSize size);
    private delegate bool ReturnsBool(IntPtr self, IntPtr selector);
    private delegate IntPtr ReturnsPtr(IntPtr self, IntPtr selector);
    private delegate void InsertTextDelegate(IntPtr self, IntPtr selector, IntPtr text, NSRange replacement);
    private delegate void SetMarkedTextDelegate(IntPtr self, IntPtr selector, IntPtr text, NSRange selected, NSRange replacement);
    private delegate void VoidDelegate(IntPtr self, IntPtr selector);
    private delegate NSRange RangeDelegate(IntPtr self, IntPtr selector);
    private delegate IntPtr SubstringDelegate(IntPtr self, IntPtr selector, NSRange range, IntPtr actual);
    private delegate CGRect FirstRectDelegate(IntPtr self, IntPtr selector, NSRange range, IntPtr actual);
    private delegate nuint CharIndexDelegate(IntPtr self, IntPtr selector, CGPoint point);
    private delegate void CommandDelegate(IntPtr self, IntPtr selector, IntPtr command);
    private delegate void KeyDown(IntPtr self, IntPtr selector, IntPtr @event);
    private delegate bool PerformKeyEquivalent(IntPtr self, IntPtr selector, IntPtr @event);

    private static SetFrameSize? _override;      // kept alive for the runtime's sake
    private static ReturnsBool? _acceptsFirstResponder;
    private static ReturnsPtr? _axChildren;
    private static ReturnsPtr? _axRole;
    private static ReturnsBool? _axIsElement;
    private static ReturnsPtr? _axFocused;
    private static InsertTextDelegate? _insertText;
    private static SetMarkedTextDelegate? _setMarkedText;
    private static VoidDelegate? _unmarkText;
    private static ReturnsBool? _hasMarkedText;
    private static RangeDelegate? _markedRange;
    private static RangeDelegate? _selectedRange;
    private static SubstringDelegate? _attributedSubstring;
    private static ReturnsPtr? _validAttributes;
    private static FirstRectDelegate? _firstRect;
    private static CharIndexDelegate? _characterIndex;
    private static CommandDelegate? _doCommand;
    private static IntPtr _emptyAttributes;
    private static KeyDown? _keyDown;
    private static PerformKeyEquivalent? _performKeyEquivalent;
    private static IntPtr _superSetFrameSize;
    private static IntPtr _superKeyDown;
    private static VoidDelegate? _appearanceChanged;
    private static IntPtr _superAppearanceChanged;
    private static Action<float, float>? _onResized;

    /// <summary>What runs for a key press: the key's name in DOM spelling, its modifiers, the
    /// text the platform composed (empty for a key that produces none), and the key ⌥ changed the
    /// character of (<see cref="MacKeys.UnmodifiedOf"/>). Answering false lets the
    /// event go back to AppKit, which is what makes ⌘Q still quit.</summary>
    internal static Func<string, Primitives.KeyModifiers, string, string?, bool>? OnKey { get; set; }

    /// <summary>A key offered to the app BEFORE the input context while a text target holds the caret and
    /// nothing is being composed, as a browser's <c>keydown</c> precedes its text and as the Windows, iOS and
    /// Android shells already offer it: the key's name and modifiers, never its text, and the key it stands on
    /// where ⌥ makes it type another character. Answering true keeps it from the input context, which is how a
    /// sheet's Shift+Space selects a row rather than typing a space (#984) and a code editor's ⇧⌥F formats rather
    /// than typing "Ï" (#1122); answering false hands it on, and a dead key or an input method composes as before.</summary>
    internal static Func<string, Primitives.KeyModifiers, string?, bool>? OnKeyBeforeText { get; set; }

    // ---- NSTextInputClient doors ---------------------------------------------------------------
    // While what is typed is text, key events go to the PLATFORM'S input context and come back
    // through these: composed text, the composition in flight, and editing keys as selectors.

    /// <summary>Whether what is typed now is text (<c>PhotonHost.TakesText</c>): decides who interprets a key.</summary>
    internal static Func<bool>? TakesText { get; set; }

    /// <summary>The platform finished composing: committed text enters the field.</summary>
    internal static Action<string>? OnInsertText { get; set; }

    /// <summary>The composition in flight changed ("" = cancelled).</summary>
    internal static Action<string>? OnMarkedText { get; set; }

    /// <summary>Whether a composition is in flight (the input context asks constantly).</summary>
    internal static Func<bool>? HasMarked { get; set; }

    /// <summary>The focused field's selection and composition ranges, as (start, length);
    /// marked answers (-1, 0) when nothing is composed.</summary>
    internal static Func<(int Start, int Length)>? SelectedRangeSource { get; set; }
    internal static Func<(int Start, int Length)>? MarkedRangeSource { get; set; }

    /// <summary>The caret's rect in VIEW coordinates (y-down) — anchor for the candidate window.</summary>
    internal static Func<(float X, float Y, float Width, float Height)?>? CaretRectSource { get; set; }

    /// <summary>What runs after AppKit has applied a new size — the frame drawn from there is
    /// measured against it. Set once the host exists; the view is created before it does.</summary>
    internal static Action<float, float>? OnResized
    {
        get => _onResized;
        set => _onResized = value;
    }

    /// <summary>What runs when AppKit tells the view its effective appearance changed (#1382): the system's light or
    /// dark, or the app's own appearance assigned. AppKit tells it once more when the window attaches the view, before
    /// anything is set here. Set by <see cref="MacSettingsObserver"/> for as long as a window follows the system.</summary>
    internal static Action? OnAppearanceChanged { get; set; }

    /// <summary>The class, created once, by whichever thread asks first, and handed out only when it is registered.</summary>
    internal static IntPtr Register() => Defined.Value;

    private static readonly Lazy<IntPtr> Defined = new(Define);

    private static IntPtr Define()
    {
        var view = AppKit.Subclass("NSView", "EQPhotonContentView");
        var selector = sel_registerName("setFrameSize:");
        var super = AppKit.Class("NSView");
        _superSetFrameSize = method_getImplementation(class_getInstanceMethod(super, selector));

        _override = OnSetFrameSize;
        // v@:{CGSize=dd} — returns void, takes self, the selector, and a struct of two doubles.
        class_addMethod(view, selector, Marshal.GetFunctionPointerForDelegate(_override), "v@:{CGSize=dd}");

        // The appearance (#1382): Apple's documented hook for a view, called on a real change of the effective
        // appearance and once at the window's attach. Key-value observing NSApp.effectiveAppearance was measured to
        // fire on every assignment, the same value included, and once with no change at all (the change's design, D1).
        var appearanceSelector = sel_registerName("viewDidChangeEffectiveAppearance");
        _superAppearanceChanged = method_getImplementation(class_getInstanceMethod(super, appearanceSelector));
        _appearanceChanged = OnViewDidChangeEffectiveAppearance;
        class_addMethod(view, appearanceSelector, Marshal.GetFunctionPointerForDelegate(_appearanceChanged), "v@:");

        // A view that does not say YES here is never asked for a key press at all — this one line is
        // the difference between a window with a keyboard and a window without one.
        _acceptsFirstResponder = (_, _) => true;
        class_addMethod(view, sel_registerName("acceptsFirstResponder"),
            Marshal.GetFunctionPointerForDelegate(_acceptsFirstResponder), "B@:");

        _superKeyDown = method_getImplementation(
            class_getInstanceMethod(super, sel_registerName("keyDown:")));
        _keyDown = OnKeyDown;
        class_addMethod(view, sel_registerName("keyDown:"),
            Marshal.GetFunctionPointerForDelegate(_keyDown), "v@:@");

        // Escape's SECOND route. AppKit can deliver it either as an ordinary key press or, when
        // something in the window claims cancel, through the key-equivalent pass that runs first.
        // `keyDown:` above covers the former; this covers the latter, so a dialog closes whichever
        // way the frameworks route it that day.
        _performKeyEquivalent = OnPerformKeyEquivalent;
        class_addMethod(view, sel_registerName("performKeyEquivalent:"),
            Marshal.GetFunctionPointerForDelegate(_performKeyEquivalent), "B@:@");

        // NSTextInputClient: the view CONFORMS (that is what makes AppKit create an input
        // context for it), and each protocol method routes to the host through the doors above.
        // Encodings spell the structs out — a wrong one here is a silent no-op, not an error.
        class_addProtocol(view, objc_getProtocol("NSTextInputClient"));

        _insertText = OnInsertTextMethod;
        class_addMethod(view, sel_registerName("insertText:replacementRange:"),
            Marshal.GetFunctionPointerForDelegate(_insertText), "v@:@{_NSRange=QQ}");
        _setMarkedText = OnSetMarkedTextMethod;
        class_addMethod(view, sel_registerName("setMarkedText:selectedRange:replacementRange:"),
            Marshal.GetFunctionPointerForDelegate(_setMarkedText), "v@:@{_NSRange=QQ}{_NSRange=QQ}");
        _unmarkText = (_, _) => OnMarkedText?.Invoke("");
        class_addMethod(view, sel_registerName("unmarkText"),
            Marshal.GetFunctionPointerForDelegate(_unmarkText), "v@:");
        _hasMarkedText = (_, _) => HasMarked?.Invoke() == true;
        class_addMethod(view, sel_registerName("hasMarkedText"),
            Marshal.GetFunctionPointerForDelegate(_hasMarkedText), "B@:");
        _markedRange = (_, _) => RangeOf(MarkedRangeSource?.Invoke());
        class_addMethod(view, sel_registerName("markedRange"),
            Marshal.GetFunctionPointerForDelegate(_markedRange), "{_NSRange=QQ}@:");
        _selectedRange = (_, _) => RangeOf(SelectedRangeSource?.Invoke());
        class_addMethod(view, sel_registerName("selectedRange"),
            Marshal.GetFunctionPointerForDelegate(_selectedRange), "{_NSRange=QQ}@:");
        _attributedSubstring = (_, _, _, _) => IntPtr.Zero;
        class_addMethod(view, sel_registerName("attributedSubstringForProposedRange:actualRange:"),
            Marshal.GetFunctionPointerForDelegate(_attributedSubstring), "@@:{_NSRange=QQ}^{_NSRange=QQ}");
        _validAttributes = (_, _) =>
        {
            if (_emptyAttributes == IntPtr.Zero)
                _emptyAttributes = Send(Send(objc_getClass("NSArray"), Sel("alloc")), Sel("init"));
            return _emptyAttributes;
        };
        class_addMethod(view, sel_registerName("validAttributesForMarkedText"),
            Marshal.GetFunctionPointerForDelegate(_validAttributes), "@@:");
        _firstRect = OnFirstRect;
        class_addMethod(view, sel_registerName("firstRectForCharacterRange:actualRange:"),
            Marshal.GetFunctionPointerForDelegate(_firstRect), "{CGRect={CGPoint=dd}{CGSize=dd}}@:{_NSRange=QQ}^{_NSRange=QQ}");
        _characterIndex = (_, _, _) => NSRange.NotFound.Location;
        class_addMethod(view, sel_registerName("characterIndexForPoint:"),
            Marshal.GetFunctionPointerForDelegate(_characterIndex), "Q@:{CGPoint=dd}");
        // Editing keys come BACK from the input context as selectors — Backspace, the arrows,
        // Enter — and re-enter the app through the same OnKey door a direct key press uses.
        _doCommand = OnDoCommand;
        class_addMethod(view, sel_registerName("doCommandBySelector:"),
            Marshal.GetFunctionPointerForDelegate(_doCommand), "v@::");

        // The accessibility face: AppKit sees one view drawing everything, so the view answers
        // for its contents — children built from the frame's semantics tree, and a group role so
        // VoiceOver descends instead of stopping at an opaque canvas.
        _axChildren = (self, _) => PhotonAccessibility.BuildChildren(self);
        class_addMethod(view, sel_registerName("accessibilityChildren"),
            Marshal.GetFunctionPointerForDelegate(_axChildren), "@@:");
        _axRole = (_, _) => NSString("AXGroup");
        class_addMethod(view, sel_registerName("accessibilityRole"),
            Marshal.GetFunctionPointerForDelegate(_axRole), "@@:");
        // An ELEMENT, the group the window lists (#1111): each element names this view its parent, and a
        // view that is not an element is skipped, so the window listed the elements while each named a
        // parent nothing listed, and VoiceOver's walk had no way down from the window.
        _axIsElement = (_, _) => true;
        class_addMethod(view, sel_registerName("isAccessibilityElement"),
            Marshal.GetFunctionPointerForDelegate(_axIsElement), "B@:");
        // Where the keyboard is: AppKit asks the first responder, which is this view, and the element of the
        // node holding the keyboard answers, or the view when none does.
        _axFocused = (self, _) => PhotonAccessibility.FocusedElement(self);
        class_addMethod(view, sel_registerName("accessibilityFocusedUIElement"),
            Marshal.GetFunctionPointerForDelegate(_axFocused), "@@:");

        objc_registerClassPair(view);
        return view;
    }

    /// <summary>
    /// The key-equivalent pass, which runs BEFORE any key press is delivered. ONLY Escape is
    /// claimed here. Everything else is left alone, because this pass is also how ⌘Q, ⌘W and the
    /// whole menu bar work: claiming a key here takes it away from them.
    /// <para>
    /// A real keyboard closes a dialog with Escape — confirmed in the window. WHICH of the two
    /// routes carried it is not known and does not matter: a synthesised Escape never reaches this
    /// process at all (raw event instrumentation showed a letter arriving and Escape never), so the
    /// two are indistinguishable from the outside, and both are cheap.
    /// </para>
    /// </summary>
    private static bool OnPerformKeyEquivalent(IntPtr self, IntPtr selector, IntPtr @event)
    {
        if (SendUShort(@event, Sel("keyCode")) != EscapeKeyCode) return false;
        return OnKey?.Invoke("Escape", Primitives.KeyModifiers.None, "", null) == true;
    }

    private const ushort EscapeKeyCode = 53;

    /// <summary>AppKit's <c>NSEventModifierFlagCommand</c>.</summary>
    private const IntPtr CommandFlag = 1 << 20;

    private static void OnKeyDown(IntPtr self, IntPtr selector, IntPtr @event)
    {
        var modifiers = MacKeys.ModifiersOf(SendULong(@event, Sel("modifierFlags")));

        var text = FromNSString(Send(@event, Sel("characters"))) ?? "";
        var keyCode = SendUShort(@event, Sel("keyCode"));
        var name = MacKeys.NameOf(keyCode, MacKeys.CharacterOf(text,
            FromNSString(Send(@event, Sel("charactersIgnoringModifiers"))) ?? ""));
        var unmodified = MacKeys.UnmodifiedOf(keyCode, modifiers, name,
            FromNSString(Send(@event, Sel("charactersByApplyingModifiers:"), IntPtr.Zero)) ?? "",
            FromNSString(Send(@event, Sel("charactersByApplyingModifiers:"), CommandFlag)) ?? "");

        // While what is typed is text, the PLATFORM interprets the key: a dead key marks, "´"
        // then "a" arrives as one committed "á", and a CJK method composes over many keystrokes.
        // Command/Control chords keep the direct route — ⌘A/⌘C/⌘Z belong to the app, and handing
        // them to the input context would type them.
        // A function key composes nothing either: F7 is a command, and the input context would take
        // it and answer for it, so the app's own chord never heard it.
        var composing = TakesText?.Invoke() == true
            && (modifiers & (Primitives.KeyModifiers.Command | Primitives.KeyModifiers.Control)) == 0
            && !MacKeys.IsFunctionKey(keyCode);
        if (composing)
        {
            // The app hears the key first while nothing is marked; a composition in flight keeps the input
            // context first, so its candidate window answers its own arrows, Space and Return.
            if (HasMarked?.Invoke() != true && OnKeyBeforeText?.Invoke(name, modifiers, unmodified) == true) return;
            var context = Send(self, Sel("inputContext"));
            if (context != IntPtr.Zero && SendBool(context, Sel("handleEvent:"), @event)) return;
        }

        // A key the app claims stops here. Anything else goes back to AppKit — the menu bar's
        // shortcuts, ⌘Q, the window chrome — because swallowing every key would break the app's
        // own frame around it.
        if (OnKey?.Invoke(name, modifiers, TypedText(text, modifiers), unmodified) == true) return;
        Marshal.GetDelegateForFunctionPointer<KeyDown>(_superKeyDown)(self, selector, @event);
    }

    // ---- NSTextInputClient method bodies --------------------------------------------------------

    /// <summary>The text argument is an NSString OR an NSAttributedString — ask, then unwrap.</summary>
    private static string PlainString(IntPtr text)
    {
        if (text == IntPtr.Zero) return "";
        var attributed = objc_getClass("NSAttributedString");
        var isAttributed = SendBool(text, Sel("isKindOfClass:"), attributed);
        return FromNSString(isAttributed ? Send(text, Sel("string")) : text) ?? "";
    }

    private static void OnInsertTextMethod(IntPtr self, IntPtr selector, IntPtr text, NSRange replacement)
        => OnInsertText?.Invoke(PlainString(text));

    private static void OnSetMarkedTextMethod(IntPtr self, IntPtr selector, IntPtr text, NSRange selected, NSRange replacement)
        => OnMarkedText?.Invoke(PlainString(text));

    private static NSRange RangeOf((int Start, int Length)? range) =>
        range is { Start: >= 0 } r ? new NSRange((nuint)r.Start, (nuint)r.Length) : NSRange.NotFound;

    /// <summary>Where the candidate window anchors, in SCREEN coordinates: the caret's rect in
    /// view space (y-down), flipped to AppKit's y-up, then view → window → screen.</summary>
    private static CGRect OnFirstRect(IntPtr self, IntPtr selector, NSRange range, IntPtr actual)
    {
        if (CaretRectSource?.Invoke() is not { } caret) return default;
        var viewHeight = SendRect(self, Sel("bounds")).Height;
        var inView = new CGRect(caret.X, viewHeight - caret.Y - caret.Height, caret.Width, caret.Height);
        var inWindow = SendRect(self, Sel("convertRect:toView:"), inView, IntPtr.Zero);
        var window = Send(self, Sel("window"));
        return window == IntPtr.Zero ? inWindow : SendRect(window, Sel("convertRectToScreen:"), inWindow);
    }

    /// <summary>
    /// The editing keys, back from the input context as SELECTORS, re-spelled into the DOM names
    /// the host already understands. Unknown selectors are dropped on purpose: "noop:" arrives for
    /// every chord the context declined, and beeping at those helps nobody.
    /// </summary>
    private static void OnDoCommand(IntPtr self, IntPtr selector, IntPtr command)
    {
        var name = Marshal.PtrToStringUTF8(sel_getName(command)) ?? "";
        var (key, modifiers) = name switch
        {
            "insertNewline:" => ("Enter", Primitives.KeyModifiers.None),
            "insertTab:" => ("Tab", Primitives.KeyModifiers.None),
            "insertBacktab:" => ("Tab", Primitives.KeyModifiers.Shift),
            "deleteBackward:" => ("Backspace", Primitives.KeyModifiers.None),
            "deleteForward:" => ("Delete", Primitives.KeyModifiers.None),
            "deleteWordBackward:" => ("Backspace", Primitives.KeyModifiers.Alt),
            "cancelOperation:" => ("Escape", Primitives.KeyModifiers.None),
            "moveLeft:" => ("ArrowLeft", Primitives.KeyModifiers.None),
            "moveRight:" => ("ArrowRight", Primitives.KeyModifiers.None),
            "moveUp:" => ("ArrowUp", Primitives.KeyModifiers.None),
            "moveDown:" => ("ArrowDown", Primitives.KeyModifiers.None),
            "moveLeftAndModifySelection:" => ("ArrowLeft", Primitives.KeyModifiers.Shift),
            "moveRightAndModifySelection:" => ("ArrowRight", Primitives.KeyModifiers.Shift),
            "moveUpAndModifySelection:" => ("ArrowUp", Primitives.KeyModifiers.Shift),
            "moveDownAndModifySelection:" => ("ArrowDown", Primitives.KeyModifiers.Shift),
            "moveWordLeft:" => ("ArrowLeft", Primitives.KeyModifiers.Alt),
            "moveWordRight:" => ("ArrowRight", Primitives.KeyModifiers.Alt),
            "moveWordLeftAndModifySelection:" => ("ArrowLeft", Primitives.KeyModifiers.Alt | Primitives.KeyModifiers.Shift),
            "moveWordRightAndModifySelection:" => ("ArrowRight", Primitives.KeyModifiers.Alt | Primitives.KeyModifiers.Shift),
            "moveToBeginningOfLine:" => ("Home", Primitives.KeyModifiers.None),
            "moveToEndOfLine:" => ("End", Primitives.KeyModifiers.None),
            "moveToBeginningOfLineAndModifySelection:" => ("Home", Primitives.KeyModifiers.Shift),
            "moveToEndOfLineAndModifySelection:" => ("End", Primitives.KeyModifiers.Shift),
            "moveToBeginningOfDocument:" => ("Home", Primitives.KeyModifiers.Command),
            "moveToEndOfDocument:" => ("End", Primitives.KeyModifiers.Command),
            _ => ("", Primitives.KeyModifiers.None),
        };
        if (key.Length > 0) OnKey?.Invoke(key, modifiers, "", null);
    }

    /// <summary>
    /// The text a key press should INSERT, which is not the same as the text it carries. A command
    /// chord carries a character too (⌘A is "a"), and inserting it would type into the field every
    /// time someone selected all. Control characters are the keys <see cref="MacKeys"/> names.
    /// </summary>
    private static string TypedText(string characters, Primitives.KeyModifiers modifiers)
    {
        if (characters.Length == 0) return "";
        if ((modifiers & (Primitives.KeyModifiers.Command | Primitives.KeyModifiers.Control)) != 0) return "";
        foreach (var character in characters)
            if (char.IsControl(character) || character >= 0xF700) return "";  // arrows and F-keys live up there
        return characters;
    }

    private static void OnViewDidChangeEffectiveAppearance(IntPtr self, IntPtr selector)
    {
        if (_superAppearanceChanged != IntPtr.Zero)
            Marshal.GetDelegateForFunctionPointer<VoidDelegate>(_superAppearanceChanged)(self, selector);
        // AppKit calls this: an exception that left it would end the process with a native stack that names nothing.
        // The workspace's door to the same reaction says it the same way (MacNotificationObservers).
        try { OnAppearanceChanged?.Invoke(); }
        catch (Exception exception) { Console.Error.WriteLine($"[photon] a listener of the person's settings threw: {exception}"); }
    }

    private static void OnSetFrameSize(IntPtr self, IntPtr selector, CGSize size)
    {
        // Let AppKit do its part first: the view has to BE the new size before anything measures
        // against it.
        var super = Marshal.GetDelegateForFunctionPointer<SetFrameSize>(_superSetFrameSize);
        super(self, selector, size);
        _onResized?.Invoke((float)size.Width, (float)size.Height);
    }
}
