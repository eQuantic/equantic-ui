# Design

## Each platform's word for the state

The issue asked to check each platform's property against its headers before choosing one.

| Platform | What it has | Read in |
|---|---|---|
| Web | `aria-invalid` | already written by the web realizer |
| macOS | `AXInvalid`, a string: `true`, `false`, `grammar`, `spelling` | `kAXInvalidAttribute` in HIServices' `AXWebConstants.h`, MacOSX27 SDK |
| Android | `AccessibilityNodeInfo.setContentInvalid` | the platform's API since 19 |
| iOS | nothing public | `UIAccessibility*.h` in the iPhoneOS 27.2 SDK has no invalid trait or property |
| Windows | UIA's `IsDataValidForForm` | no bridge yet (#310) |

## macOS: an attribute with no property

`NSAccessibilityElement`'s protocol has a property for every attribute the bridge sets so far, and none for `AXInvalid`. The element class therefore adds `accessibilityAttributeValue:` and `accessibilityAttributeNames`, answers `AXInvalid` from the node the element was last told, and calls the stock implementation (read once with `class_getInstanceMethod`, as the content view calls its superclass) for every other attribute. Chromium's elements serve their web attributes the same way. If AppKit ever stops answering those selectors, the class is built without the override and the state is simply absent, rather than the elements failing.

Whether VoiceOver speaks `AXInvalid` outside a web area was not measured: the state is on the element, where the Accessibility Inspector and every other client read it.

## iOS: the message, not the state

Three options were weighed:

- **WebKit's `accessibilityInvalidStatus`.** It is what VoiceOver asks a web element, and it is not in UIKit's headers: an app element that answers a private selector depends on an internal contract that can change in any release.
- **Words in the value or the hint.** This framework leaves the words of a state to the platform, so a reader hears "on" and "selected" in their own language. Shipping an "invalid" in every culture is the thing that rule refuses, and the vocabulary says the state is never worded into the name or the description.
- **The message.** A `TextInput` draws its error in a live region on every target, so VoiceOver announces "Enter a whole address" when it appears.

The third is what iOS gets. The bridge carries a fence that says so, beside the one for a check's third state.

## Android: the flag without the words

`setError` takes the error's text, which the node does not carry: descriptions are not in the semantics tree yet (`TextEntry.Description`'s own fence). The flag is set, and the words reach TalkBack through the live region, as on iOS.
