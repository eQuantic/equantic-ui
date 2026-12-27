// Opens a page in the system's WebKit, the engine Safari runs, until a file appears. The view sits in a window placed
// outside every screen and never made key, since WebKit rests a page that is in no window.
//     swiftc -O webkit.swift -o <out> && <out> <url> <file> <seconds>
import WebKit

let arguments = CommandLine.arguments
let application = NSApplication.shared
application.setActivationPolicy(.accessory)
let configuration = WKWebViewConfiguration()
// Nothing kept from an earlier run: a module's address is immutable, so a kept one is the module as it was then.
configuration.websiteDataStore = .nonPersistent()
let view = WKWebView(frame: NSRect(x: 0, y: 0, width: 800, height: 600), configuration: configuration)
let window = NSWindow(contentRect: NSRect(x: -20000, y: -20000, width: 800, height: 600), styleMask: .borderless,
                      backing: .buffered, defer: false)
window.contentView = view
// A covered page is hidden to WebKit, which then runs it at a background pace: 17 ms became 141.
view.setValue(false, forKey: "windowOcclusionDetectionEnabled")
window.orderBack(nil)
view.load(URLRequest(url: URL(string: arguments[1])!))
let end = Date().addingTimeInterval(Double(arguments[3])!)
while Date() < end && !FileManager.default.fileExists(atPath: arguments[2]) {
    guard let event = application.nextEvent(matching: .any, until: Date().addingTimeInterval(0.2), inMode: .default, dequeue: true) else { continue }
    application.sendEvent(event)
}
exit(FileManager.default.fileExists(atPath: arguments[2]) ? 0 : 1)
