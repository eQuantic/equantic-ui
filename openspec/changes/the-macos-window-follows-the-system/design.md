# Design

Slice 3 of feature #2450. #499 gave every shell one record, `SystemSettings`, and a `SystemSettingsFollower` that lays a fresh read of the system over the host's settings, keeping what the app chose. iOS, Android and Windows hand it each change their platform announces. The macOS window reads the four once, when it opens (`MacSystemSettings.Read`). This change makes it follow them while it runs, and settles what macOS offers for the person's text size.

Every claim about AppKit names its page in "Sources", read on 2026-12-20. Apple's pages were read as the JSON their site is built from (`https://developer.apple.com/tutorials/data/documentation/<path>.json`), since the HTML answers a fetch with no content. What this session measured on this Mac (macOS 27.2.1, build 26B131) is marked **measured**; what needs a person at System Settings is marked **not driven**.

## Prior art

**Flutter.** The question is about the engine's embedder, below all three of Flutter's trees: what the platform hands `MediaQueryData` (`docs/FLUTTER-PARITY.md`, the `MediaQueryData` row #499 added). Flutter's macOS embedder (`FlutterEngine.mm`, read on master on 2026-12-20) [F1]:

- reads the mode from the user default `AppleInterfaceStyle` and follows it through the distributed notification `AppleInterfaceThemeChangedNotification`, a name no Apple page documents. A TODO beside it points at flutter/flutter#32015, "switch macOS dark mode KVO to effectiveAppearance/NSAppearance", open since 2019 [F2];
- sends `textScaleFactor: 1.0`, a constant, beside a TODO pointing at #32006, which closed without changing it [F3];
- sends no high contrast and no reduced motion on macOS at all: the file has no read of `accessibilityDisplayShouldIncreaseContrast` or `…ReduceMotion`, and no observer of the workspace's accessibility notification.

So a Flutter app on a Mac follows dark mode through an undocumented notification and an undocumented default (which reads nothing in light mode, and ignores an app's own appearance), and never learns the person asked for more contrast or less motion. What it costs its developers: a desktop app that wants either writes a platform channel in Swift.

**.NET MAUI** reaches the Mac through Mac Catalyst, so its pages follow UIKit's traits, as our iOS shell does. Its Essentials still carries an AppKit branch for `AppInfo.RequestedTheme`, which asks `NSAppearance.CurrentAppearance` each time it is read and follows nothing [M1]. MAUI has no record of the person's settings (#499's design, prior art).

**Blazor** runs in a browser, which follows the mode and the contrast itself through CSS. It has nothing to say about a native window.

**What this design does better or differently:**

1. **The documented mechanisms, each where Apple puts it.** The appearance through `NSView.viewDidChangeEffectiveAppearance`, on the view that already exists. The contrast and less motion through the workspace's `accessibilityDisplayOptionsDidChangeNotification`, on the workspace's own notification center, which is where Apple says it arrives and the default centre does not (measured, below). No undocumented name and no user default.
2. **All four reach a component on macOS**, where Flutter hands two constants. Less motion builds again the components that read `context.ReducedMotion`, as on the other three shells.
3. **The text size is stated with its evidence**, not as a constant beside a TODO. macOS has the setting, and Apple gives an app no way to read it or be told of it (D4). The shell states 1, and the reason in the code and the spec is that one, not "macOS has no setting".

## The start, measured (2026-12-20, at `cc8d74b9e`)

- `PhotonWindow.Run` builds its host from `MacSystemSettings.Read() with { Mode = mode }` and keeps no follower (`src/eQuantic.UI.Native.Shell.MacOS/PhotonWindow.cs`, line 197). Its `mode` parameter is a `ThemeMode` defaulting to `Light`, so the window cannot tell a mode the app fixed from the system's: the runner resolves `options.Mode ?? MacSystemSettings.Read().Mode` before calling it (`MacOSPhotonRunner.cs`, line 74).
- The Windows window, after #499, takes `ThemeMode? mode`, where null follows the system, and builds `new SystemSettingsFollower(_host, system, followsMode: mode is null)`. That is the sibling to imitate.
- The macOS shell already observes notifications with blocks on a centre and AppKit's exported names (`MacLifecycleObserver`, #1566), and its content view is a class registered at run time that overrides AppKit methods (`PhotonContentView.Register`).
- A real-window test runs the window in a child process, because AppKit takes a window on a process's main thread (`MacRealWindowLifecycleTests`, `MacLifecycleWindowHost`).

## Decisions

### D1. The appearance: `viewDidChangeEffectiveAppearance` on the content view

Apple's article on dark mode: "When the user changes the system appearance, the system automatically asks each window and view to redraw itself", calling `updateLayer()`, `draw(_:)`, `layout()` and `updateConstraints()` on an `NSView`; and "If your app has code that's not part of an NSView and can't use the preferred methods listed above, it can observe the app's `effectiveAppearance` property" [A1]. `NSView.viewDidChangeEffectiveAppearance()` "Informs the view that its effective appearance changed", from macOS 10.14 [A2]. `NSApplication.effectiveAppearance` is "The appearance that AppKit uses to draw the app's interface… If you don't explicitly assign a value to the `appearance` property, the app inherits the system's effective appearance" [A3].

Two ways were weighed:

| | `viewDidChangeEffectiveAppearance` on `EQPhotonContentView` | key-value observing `NSApp.effectiveAppearance` |
|---|---|---|
| what it adds | one method on the class the shell already registers, beside `setFrameSize:` | a new Objective-C class with `observeValueForKeyPath:ofObject:change:context:`, an `addObserver:forKeyPath:` and its matching remove |
| when it fires (**measured**, below) | once per real change, and once when the window attaches the view | on every assignment of the app's appearance, the same value included, and once with no change at all |
| what the read sees inside it (**measured**) | `NSApp.effectiveAppearance` already holds the new value | the new value |
| where it lives | where the window lives: no window, no observer | anywhere |

**Chosen: the view's method.** It is the narrowest documented hook, the one Apple describes for a view, it costs no class, and it fires only on a change. The screenshot path builds no window and draws one frame, so it follows nothing, as today. The callback reads the four again through `MacSystemSettings.Read` (which asks `NSApp.effectiveAppearance`, unchanged) and hands them to the follower.

**Measured** (2026-12-20, a Swift probe compiled with `swiftc` on this Mac, a window whose content view overrides the method, the system in dark mode): at the window's attach the view was told once (`view=DarkAqua app=DarkAqua`). Assigning `NSApp.appearance = darkAqua` while already dark called the KVO observer and not the view; assigning `aqua` called both, and inside the view's method `NSApp.effectiveAppearance` was already `NSAppearanceNameAqua`; assigning `nil` called both, back to `DarkAqua`. The KVO observer was also called once with no assignment at all. The system's own switch (System Settings > Appearance) was moved by hand on 2026-12-21, in the person's check below.

**The person's check** (task 4.2, 2026-12-21, macOS 27.3, build 26C62): `samples/PhotonDesktop` ran on the Studio's Custom layout screen while the owner moved System Settings, one switch at a time. Times are UTC, and each line is the window's own log:

| The switch | What reached the host | Through |
|---|---|---|
| Appearance, Light then Dark | `Mode = Light` at 21:42:09, `Mode = Dark` at 21:42:23 | the view's method |
| Increase contrast, on then off | `Contrast = More` at 21:42:36, `Contrast = Standard` at 21:42:40 | the view's method |
| Reduce motion, on then off, three times | `ReducedMotion = True` and `False` in turn, six lines from 21:43:23 to 21:43:47 | the workspace's notification |
| Text size, to its largest and back | no line, `TypeScale` still 1 | nothing, as D4 says |

A photograph of the window before the first switch (21:41) and one after the text size was back (21:45:33) show the same screen in the same mode, so the sample ran through all four. Whether a scrolled position is kept was not read in this check.

### D2. The contrast and less motion: the workspace's notification, on the workspace's centre

`NSWorkspace.accessibilityDisplayOptionsDidChangeNotification` is "A notification that the workspace posts when any of the accessibility display options change… The notification object is the shared `NSWorkspace` instance… To receive this notification, use `notificationCenter` to register for it. If you use a different notification center to register, you won't receive the notification" [A4]. Both `accessibilityDisplayShouldIncreaseContrast` [A5] and `accessibilityDisplayShouldReduceMotion` [A6] say "To receive updates when this setting changes, register for the `accessibilityDisplayOptionsDidChangeNotification` notification using `notificationCenter`". Of the workspace's `notificationCenter`: "You can access this object safely from any thread in your app in macOS 10.6 and later" [A7].

- One observer, on `NSWorkspace.sharedWorkspace.notificationCenter`, with the name AppKit exports (`NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification`, read through `AppKitNotifications.Symbol`, which throws when AppKit exports no such name, as `MacLifecycleObserver` does).
- Delivered on the main queue (`NSOperationQueue.mainQueue`), so the follower assigns the host's settings on the thread that draws, whichever thread the system posts from. The system posts it on the main thread, read by an observer with no queue at every real switch of the person's check (2026-12-21, eight posts). No test can post it from another thread on the workspace's centre: AppKit observes it there too and lays the menu bar out again on the posting thread, which ends the process ("modification of a menu's items on a non-main thread", measured on 2026-12-21, macOS 27.3). So the observer can be built over a centre apart, where a test posts from another thread and reads the reaction on the main one.
- The reaction is the same as the appearance's: read the four, hand them to the follower. The notification carries no `userInfo` [A4], so there is nothing to read from it.

**Measured** (the same probe): the notification posted on the workspace's centre reached an observer registered there, on the main thread, with the shared `NSWorkspace` as its object; an observer of the same name on the default centre heard nothing. `MacLifecycleObserver` registers on the default centre, so the observer here cannot simply be another name in its list.

### D3. One observer of the person's settings, and the window's mode

- **`MacSettingsObserver`** (internal, `eQuantic.UI.Native.Shell.MacOS`), the sibling of `MacLifecycleObserver`: built with the action to run, it registers the workspace observer (D2) and sets the content view's appearance callback (D1), and its `Dispose` removes both. It holds no state: what changed is the follower's question.
- **The block observation is shared, not copied.** `MacLifecycleObserver.Observe` (a block, AppKit's exported name, the token kept, removed on dispose) moves into one internal type that takes its centre, and both observers hold one: the lifecycle on the default centre, the settings on the workspace's. Principle 11: the shared behaviour is an object, not a second copy of the method.
- **`PhotonWindow.Run` takes `ThemeMode? mode`, with no default**, null following the system, as the Windows window does since #499; the old `ThemeMode mode = ThemeMode.Light` goes (principle 13). The window reads the system once, lays the app's mode over it when there is one, builds the host, then `new SystemSettingsFollower(host, system, followsMode: mode is null)`, and the observer's action is `follower.Follow(MacSystemSettings.Read())`. The runner passes `options.Mode` as it is.
- **The log line.** When a read changed the host's settings, the window writes `[photon] the system's settings reached the host (<appearance | display options>): <settings>`, as the Windows window and the Android activity do. It is what the person's check reads, and it exists only when a change reached the host.
- Both hooks fire for one change of Increase Contrast: in the person's check (2026-12-21) the window's line named the appearance, so the view's method came first, and the workspace's notification was posted in the same second. The follower drops a read in which nothing changed (`SystemSettingsFollowerTests`), so the second asks for nothing.

### D4. The text size: macOS has the setting, and gives an app no way to read it

What was read on 2026-12-20, with item 9's largest size measured on 2026-12-21:

1. **AppKit's whole index** (`https://developer.apple.com/tutorials/data/index/appkit`, 30,986 entries) has no content size category, no text size, no reading size and no notification of one. Its text style API, `NSFont.preferredFont(forTextStyle:options:)` (macOS 11) [A8], says nothing of a person's size, and its options [A9] carry none.
2. **The Accessibility framework's index** (`…/index/accessibility`): `AccessibilitySettings` lists its members (assistive access, animated images, horizontal text, non-blinking insertion point, …), and none is a text size.
3. **SwiftUI's `EnvironmentValues.dynamicTypeSize`** (macOS 12): "On macOS, this value cannot be changed by users and does not affect the text size" [A10].
4. **The HIG's Typography page** (its alert dated 2025-12-16): "Dynamic Type is a system-level feature in iOS, iPadOS, tvOS, visionOS, and watchOS", and "macOS doesn't support Dynamic Type" [H1].
5. **Apple's Mac User Guide** says what the setting does: "Text size: Set your preferred reading size for compatible apps and system features" [S1], and "Drag the slider to the right to increase the text size on the desktop, in app sidebars, and in the apps listed (if they are set to Use Preferred Reading Size). To set a different text size for any of the apps listed, click the pop-up menu next to the app, then choose a size" [S2].
6. **On this Mac (measured)**: the setting is stored in the preferences domain `com.apple.universalaccess`, key `FontSizeCategory`, a dictionary with `global = DEFAULT`, `version = "3.0"`, and one entry per listed app, each `UseGlobal`: Messages, Notes, Accessibility Reader, Finder, Find My, Books, Calendar, Journal, Mail, Reminders, Stocks and Weather, all Apple's. `NSFont.preferredFont(forTextStyle: .body)` answers 13 points at that `DEFAULT` (Large Title 26, Caption 2 10), the HIG's macOS sizes.

7. **The SDK's headers (measured)**: no header of the macOS 27.3 SDK (Xcode's `MacOSX27.3.sdk`) declares a content size category, a reading size or a text size read; the only `SizeCategory` in its frameworks is SwiftUI's `ContentSizeCategory`, which [A10] says the person cannot change on macOS.
8. **What AppKit keeps to itself (measured)**: AppKit's link list (`AppKit.tbd` in that SDK) exports `NSApplicationPreferredContentSizeCategoryDidChangeNotification`, `NSApplicationPreferredContentSizeCategoryKey` and thirteen `NSContentSizeCategory…` strings, none declared in a header. At run time `NSApplication` answers `preferredContentSizeCategory` (`UICTContentSizeCategoryL` on this Mac at `DEFAULT`) and carries `_registerForContentSizeCategoryChanges` and `_handleContentSizeCategoryChangeNotification:`, and `NSFont` carries `fontForTextStyle:contentSizeCategory:addingSymbolicTraits:`. So the platform has the mechanism, an iOS-shaped category and a notification of its change, and Apple ships it to its own apps only: no header, no page.

9. **Task 1.1, what a process outside the list reads (measured, 2026-12-20, macOS 27.2.1, build 26B131)**, with a Swift probe compiled with `swiftc`, run as a plain process with no bundle (so in no list), logging Body, Large Title and Caption 2 from the public `NSFont.preferredFont(forTextStyle:)`, `FontSizeCategory.global`, the undeclared `NSApp.preferredContentSizeCategory`, and every post of the undeclared `NSApplicationPreferredContentSizeCategoryDidChangeNotification` on the default centre, of the distributed `ApplePreferredContentSizeCategoryChangedNotification` and of the workspace's display options, re-read every half second:
   - **At `DEFAULT`**: Body 13, Large Title 26, Caption 2 10, `FontSizeCategory.global = DEFAULT`, `preferredContentSizeCategory = UICTContentSizeCategoryL`.
   - **No process can move the slider**: `defaults write com.apple.universalaccess FontSizeCategory -dict-add global UICTContentSizeCategoryAccessibilityXXXL` answers "Could not write domain com.apple.universalaccess" (rewriting the value it already holds succeeds, and changes nothing), and System Events, asked to script System Settings, sees no window of it (this session's process is not trusted for accessibility).
   - **The distributed `ApplePreferredContentSizeCategoryChangedNotification`**, the name System Settings' Accessibility extension carries, reaches an observer of the distributed centre when a process posts it; at `DEFAULT` it changed nothing the probe reads, and AppKit's own `NSApplicationPreferredContentSizeCategoryDidChangeNotification` was not posted after it.
   - **AppKit keeps the adjustment behind a default of its own.** The Accessibility extension (`AccessibilitySettingsExtension.appex`) carries the sentence "AppKit has some basic support for text size adjustment based on ContentSizeCategory which is guarded behind a default with this name that can be set in the global domain or in the domain of individual apps", beside `NSFontAdjustsForContentSizeCategory`, and "If this toggle is on, the global slider will influence any app that uses UIPreferredContentSizeCategory which includes any SwiftUI app that uses text style based fonts"; `NSFontAdjustsForContentSizeCategory` is in the dyld shared cache, and is set in neither the global domain nor any this session read. So, by the platform's own words, the slider does not reach an app's text styles unless an undocumented default turns that on: the same answer as D4's, from the other side.
   - **At the largest size (measured with the owner at the slider, 2026-12-21, macOS 27.3, build 26C62)**: `FontSizeCategory.global` read `AX5`, then `AX2`, `M` and `DEFAULT` on the way back. Body stayed 13, Large Title 26 and Caption 2 10 at every one of them, and `preferredContentSizeCategory` stayed `UICTContentSizeCategoryL`. The distributed `ApplePreferredContentSizeCategoryChangedNotification` was posted 144 times while the slider moved, and AppKit's own `NSApplicationPreferredContentSizeCategoryDidChangeNotification` was never posted.
   - **So D4 stands**: neither the public text styles nor the undeclared category move in an app outside the list.

So the setting exists, applies to the apps Apple lists in System Settings and to the system's own surfaces (the desktop, the sidebars AppKit draws), and Apple documents no read and no announcement for any other app. What it has is private: App Review's guideline 2.5.1 says "Apps may only use public APIs", and 2.5.2 that they "may not read or write data outside the designated container area" [R1]. The list is the platform's, and it names no third-party app: an app outside it is, in Apple's words, not one of the "compatible apps".

**Chosen: the macOS shell states a type scale of 1, for that reason.** The comment in `MacSystemSettings.Read` and the `system-settings` spec stop saying "macOS has no text size setting" and say what is true: the setting exists for the apps Apple lists, and no public API hands it to an app. A Photon app on a Mac draws its text at the size the person sees in every third-party AppKit app's content.

**Rejected: AppKit's private `preferredContentSizeCategory` and its notification.** They are the read and the announcement this shell would want, shaped as iOS's are. They are not declared in the SDK, so an app calling them, through `objc_msgSend` and `dlsym` as this shell calls everything, uses a private API, which App Review refuses (2.5.1) and which Apple may change in any release without a word. A Photon app is a candidate for the Mac App Store; the SDK does not put that at risk for every app that never asked. The day Apple declares them, the shell reads `NSApp.preferredContentSizeCategory`, asks `NSFont` for Body at that category and at the default one, as the iOS shell asks `UIFont`, and follows the notification: a read and an observer, and nothing else in the SDK moves.

**Rejected: reading `FontSizeCategory` from `com.apple.universalaccess`.** It is readable from an unsandboxed process (measured), and:

- it is private and undocumented, and its own `version = "3.0"` says its format has changed twice already;
- the domain is protected: this session could not write it ("Could not write domain", measured for #499), and whether a sandboxed app, which is every App Store app, can read it was not measured;
- its values are category names with no documented sizes on macOS, so a factor would come from a table this SDK invents (the iOS shell asks the platform for both of Body's sizes; macOS has no such question);
- no announcement of its change is documented, so following it would mean polling or an undocumented notification;
- Apple applies it per listed app, and an app outside the list has no row in System Settings, so the person could not set a size for it alone, as they can for Mail.

That is a home-grown read of another product's internals where the platform's answer is "not offered" (principle 9), and a fallback written for a limit of the platform it would not survive. If Apple publishes a read, macOS reads it as iOS reads the content size, and nothing else in the SDK changes: the record already carries the factor.

**What would contradict this**, and is the first check of the work (task 1.1): with the slider moved to its largest, the PUBLIC `NSFont.preferredFont(forTextStyle: .body)` answering more than 13 in an app outside the list. Then AppKit would be applying the setting to every app's text styles through a public call despite the documentation, and the read would be Body's preferred size over the HIG's 13. The work stops there and this decision is revisited with the owner; it does not ship a guess. The same check records what the private `preferredContentSizeCategory` answers in an app outside the list and whether its notification is posted, so the day it is declared the work is known.

## Where this departs from the issue and the plan

1. **The issue says the window reads the person's text size and follows it.** Apple offers no read and no announcement (D4). The shell states 1, with the evidence in the code, the spec and the ledger entry, and the issue's done-when for the text size is answered by that evidence.
2. **The issue names KVO of `effectiveAppearance`.** The view's own method is chosen (D1), with the measurement that decided it.
3. **The plan's section 5 line** ("The person's text size on macOS: Apple's guidelines say 'macOS doesn't support Dynamic Type'") and open question 5 are updated to D4's finding.

## Risks

- **A mode the app fixed and the title bar.** With `PhotonOptions.Mode` fixed, the frame draws that mode and the follower never replaces it; the window's own title bar still follows the system, since the shell sets no `NSWindow.appearance`. That predates this change and is not widened by it. If a later change sets the window's appearance to the fixed mode, the view's method fires for that assignment too, and the follower, which does not follow the mode then, ignores it.
- **The main queue and the window's pump.** The workspace observer delivers on the main queue. The window pumps events with `nextEventMatchingMask:untilDate:inMode:` in the default mode, which services the main queue; the real-window test (task 3) proves a delivery reaches the host while the window runs.
- **What the notification also announces.** The notification is posted when "any of the accessibility display options change" [A4], and the workspace reports three more beside these two (`…ShouldReduceTransparency`, `…ShouldDifferentiateWithoutColor`, `…ShouldInvertColors`, in AppKit's index). This change reads none of them; a read that changed none of the four asks for nothing. Less transparency is #2451's.

## Open

1. **The thread a real change is posted on**: the main one (D2, the person's check).
2. **Whether a sandboxed app can read `com.apple.universalaccess`.** Only matters if D4 is revisited.
3. **Asking Apple.** The mechanism exists in AppKit and is kept private. The owner decided on 2026-12-20 not to file a request through Feedback Assistant for now; the SDK's side is ready (D4).
4. **A person at System Settings** settled the legs no process can drive on 2026-12-21: D1's table and D4's item 9.

## Sources

Read on 2026-12-20.

- [F1] Flutter's macOS embedder, `FlutterEngine.mm` (`onSettingsChanged:`, `sendInitialSettings`, `setUpNotificationCenterListeners`): <https://github.com/flutter/flutter/blob/master/engine/src/flutter/shell/platform/darwin/macos/framework/Source/FlutterEngine.mm>
- [F2] flutter/flutter#32015, "switch macOS dark mode KVO to effectiveAppearance/NSAppearance", open: <https://github.com/flutter/flutter/issues/32015>
- [F3] flutter/flutter#32006, "Share the alwaysUse24Hour and textScaleFactor heuristics between iOS and macOS", closed: <https://github.com/flutter/flutter/issues/32006>
- [M1] .NET MAUI, `AppInfo.ios.tvos.watchos.macos.cs` (`RequestedTheme`, the `__MACOS__` branch): <https://github.com/dotnet/maui/blob/main/src/Essentials/src/AppInfo/AppInfo.ios.tvos.watchos.macos.cs>
- [A1] Apple, Supporting Dark Mode in your interface: <https://developer.apple.com/documentation/uikit/supporting-dark-mode-in-your-interface>
- [A2] Apple, `NSView.viewDidChangeEffectiveAppearance()`: <https://developer.apple.com/documentation/appkit/nsview/viewdidchangeeffectiveappearance()>
- [A3] Apple, `NSApplication.effectiveAppearance` and `NSApplication.appearance`: <https://developer.apple.com/documentation/appkit/nsapplication/effectiveappearance>, <https://developer.apple.com/documentation/appkit/nsapplication/appearance>
- [A4] Apple, `NSWorkspace.accessibilityDisplayOptionsDidChangeNotification`: <https://developer.apple.com/documentation/appkit/nsworkspace/accessibilitydisplayoptionsdidchangenotification>
- [A5] Apple, `NSWorkspace.accessibilityDisplayShouldIncreaseContrast`: <https://developer.apple.com/documentation/appkit/nsworkspace/accessibilitydisplayshouldincreasecontrast>
- [A6] Apple, `NSWorkspace.accessibilityDisplayShouldReduceMotion`: <https://developer.apple.com/documentation/appkit/nsworkspace/accessibilitydisplayshouldreducemotion>
- [A7] Apple, `NSWorkspace.notificationCenter`: <https://developer.apple.com/documentation/appkit/nsworkspace/notificationcenter>
- [A8] Apple, `NSFont.preferredFont(forTextStyle:options:)` and `NSFont.TextStyle`: <https://developer.apple.com/documentation/appkit/nsfont/preferredfont(fortextstyle:options:)>, <https://developer.apple.com/documentation/appkit/nsfont/textstyle>
- [A9] Apple, `NSFont.TextStyleOptionKey`: <https://developer.apple.com/documentation/appkit/nsfont/textstyleoptionkey>
- [A10] Apple, SwiftUI `EnvironmentValues.dynamicTypeSize` and `DynamicTypeSize`: <https://developer.apple.com/documentation/swiftui/environmentvalues/dynamictypesize>, <https://developer.apple.com/documentation/swiftui/dynamictypesize>
- [H1] Apple, Human Interface Guidelines, Typography: <https://developer.apple.com/design/human-interface-guidelines/typography>
- [S1] Apple, Mac User Guide, Change Display settings for accessibility on Mac: <https://support.apple.com/guide/mac-help/change-display-settings-for-accessibility-unac089/mac>
- [S2] Apple, Mac User Guide, Increase font size and icons on Mac: <https://support.apple.com/guide/mac-help/increase-font-size-and-icons-mchld786f2cd/mac>
- [R1] Apple, App Store Review Guidelines, 2.5.1 and 2.5.2: <https://developer.apple.com/app-store/review/guidelines/>
