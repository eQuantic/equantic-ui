// A driver for a real window: finds a dead key on the current layout, a process's window, and posts
// mouse and keyboard events through the system's own event tap, so the text arrives through the app's
// input client exactly as a keyboard's does.
import Cocoa
import Carbon

let args = CommandLine.arguments
func post(_ e: CGEvent?) { e?.post(tap: .cghidEventTap); usleep(40_000) }

switch args[1] {
case "trusted":
    print(AXIsProcessTrusted())
case "deadkeys":
    let source = TISCopyCurrentKeyboardLayoutInputSource().takeRetainedValue()
    let data = unsafeBitCast(TISGetInputSourceProperty(source, kTISPropertyUnicodeKeyLayoutData), to: CFData.self)
    let layout = unsafeBitCast(CFDataGetBytePtr(data), to: UnsafePointer<UCKeyboardLayout>.self)
    func translate(_ code: UInt16, _ mods: UInt32, _ state: inout UInt32) -> String {
        var chars = [UniChar](repeating: 0, count: 4); var length = 0
        UCKeyTranslate(layout, code, UInt16(kUCKeyActionDown), (mods >> 8) & 0xFF, UInt32(LMGetKbdType()),
                       0, &state, 4, &length, &chars)
        return String(utf16CodeUnits: chars, count: length)
    }
    for (name, mods) in [("none", UInt32(0)), ("shift", UInt32(shiftKey)), ("option", UInt32(optionKey))] {
        for code in UInt16(0)..<UInt16(51) {
            var state: UInt32 = 0
            let first = translate(code, mods, &state)
            if state != 0 && first.isEmpty {
                var s2 = state
                let then = translate(0, 0, &s2) // kVK_ANSI_A
                print("dead key code=\(code) mods=\(name) then a -> \(then)")
            }
        }
    }
case "window":
    let pid = Int32(args[2])!
    let list = CGWindowListCopyWindowInfo([.optionOnScreenOnly], kCGNullWindowID) as! [[String: Any]]
    for w in list where (w[kCGWindowOwnerPID as String] as? Int32) == pid {
        let b = w[kCGWindowBounds as String] as! [String: CGFloat]
        print("id=\(w[kCGWindowNumber as String]!) x=\(b["X"]!) y=\(b["Y"]!) w=\(b["Width"]!) h=\(b["Height"]!) layer=\(w[kCGWindowLayer as String]!)")
    }
case "activate":
    NSRunningApplication(processIdentifier: Int32(args[2])!)?.activate(options: [.activateAllWindows])
    usleep(300_000)
case "click":
    let p = CGPoint(x: Double(args[2])!, y: Double(args[3])!)
    let count = args.count > 4 ? Int64(args[4])! : 1
    for i in 1...count {
        let down = CGEvent(mouseEventSource: nil, mouseType: .leftMouseDown, mouseCursorPosition: p, mouseButton: .left)
        down?.setIntegerValueField(.mouseEventClickState, value: i)
        post(down)
        let up = CGEvent(mouseEventSource: nil, mouseType: .leftMouseUp, mouseCursorPosition: p, mouseButton: .left)
        up?.setIntegerValueField(.mouseEventClickState, value: i)
        post(up)
    }
case "key":
    let code = CGKeyCode(args[2])!
    var flags: CGEventFlags = []
    if args.count > 3 {
        for m in args[3].split(separator: "+") {
            switch m { case "shift": flags.insert(.maskShift); case "option": flags.insert(.maskAlternate)
            case "cmd": flags.insert(.maskCommand); case "ctrl": flags.insert(.maskControl); default: break }
        }
    }
    let down = CGEvent(keyboardEventSource: nil, virtualKey: code, keyDown: true); down?.flags = flags; post(down)
    let up = CGEvent(keyboardEventSource: nil, virtualKey: code, keyDown: false); up?.flags = flags; post(up)
case "text":
    // A string no key types, as the character viewer hands it: one key event carrying the text.
    let units = Array(args[2].utf16)
    let down = CGEvent(keyboardEventSource: nil, virtualKey: 0, keyDown: true)
    down?.keyboardSetUnicodeString(stringLength: units.count, unicodeString: units); post(down)
    let up = CGEvent(keyboardEventSource: nil, virtualKey: 0, keyDown: false)
    up?.keyboardSetUnicodeString(stringLength: units.count, unicodeString: units); post(up)
case "move":
    post(CGEvent(mouseEventSource: nil, mouseType: .mouseMoved, mouseCursorPosition: CGPoint(x: Double(args[2])!, y: Double(args[3])!), mouseButton: .left))
case "scroll":
    // Points down the page, a wheel tick of ten at a time, where the pointer is.
    let total = Int32(args[2])!; let step: Int32 = total < 0 ? 10 : -10
    for _ in 0..<(abs(total) / 10) { post(CGEvent(scrollWheelEvent2Source: nil, units: .pixel, wheelCount: 1, wheel1: step, wheel2: 0, wheel3: 0)) }
default:
    print("unknown")
}
