# Proposal

Closes #3304 and #3311, sub-issues of #3142 (the bugs of the 1.0 sweep). On Android 14 and older, a Photon app hears a touch where the finger is, and a `SafeArea` leaves the status bar's height once. On every Android, a screen reader turned on again reads the screen as it is.

## Why

`PhotonActivity` put its view in the window and read two of the window's measures as the view's. Android 15 enforces edge to edge for an app built today, so there the view is the window and both readings were right. Below it, the system stands the view between the bars, a status bar below the window's corner.

- The ACTIVITY heard the touches, and Android measures an event from the corner of who hears it, which for an activity is the window's. Every touch reached the host a status bar lower than the finger: on a Pixel 6 with Android 14, 128 pixels. A tap on a field edited the one below it or none, and a tap on a button ran nothing.
- The bars were read from the window's insets and handed to the host whole, over a view that already stood clear of them. A `SafeArea` left the height of the status bar empty twice. The keyboard's inset, beside it, already counted where the view was.

A walk of #1762's sign-in on an Android 14 emulator found both. Android 15 hid them.

The walk that proves this one found a third, on every version (#3311). `PhotonAccessibility` answers a screen reader from a snapshot of the screen, which a frame renews only while a reader listens, and nothing dropped it when one stopped. A form read once and turned on its side was read again where it had stood upright.

## Prior art

- **Flutter** hears the touch in its view (`FlutterView.onTouchEvent`), so its coordinates are the view's. It reads the insets the system hands that view (`FlutterView.onApplyWindowInsets`), which its parents have already taken their part from.
- **.NET MAUI** hears a gesture on the control's own view. It measures how much of a view each bar covers from where the view is on the screen (`SafeAreaExtensions.ApplyAdjustedSafeAreaInsetsPx`).
- **Blazor** in a phone app is a web view, which hears its own touches.
- For the screen reader, **Flutter** drops its semantics tree when the platform says no reader is on, and builds it again when one is (`AccessibilityBridge` tells the framework, and `PipelineOwner` disposes its `SemanticsOwner`). **.NET MAUI** has a view for each control, and the platform reads the views.

This takes Flutter's answer for the touch and for the reader. For the insets it measures the cover from where the view is, as MAUI does and as this shell already did for the keyboard: below Android 11 the bars come from the stable insets, which the system does not take from what it hands a view.

## What Changes

- `PhotonSurfaceView` hears its touches and hands them to the activity, so every finger, a stylus and a mouse's click are measured from the corner the host draws from.
- `ViewInWindow` holds where the view is in its window, and says how much of the view a bar, a cutout or the keyboard covers from each side. The safe area and the keyboard's inset both ask it.
- `SemanticsSnapshot` holds what a screen reader is told. A frame nobody hears drops it, and the next question walks the screen again.
- `PhotonActivity.OnTouchEvent` goes. The SDK writes an app's activity, sealed, so no app overrides it.

What a developer writes does not change. What an app shows on Android 14 and older does: a screen under a `SafeArea` starts right below the status bar, where it started a status bar lower.

Going edge to edge on every version is out: it would hide both faults and change how every app looks there, and it is a decision of its own.

## Capabilities

### New Capabilities

- `phone-window`: what a phone's window tells the app of a touch and of what covers it. It starts with Android's touches and insets.

### Modified Capabilities

- `native-accessibility`: a screen reader on Android reads the screen of the last frame, whether or not one was listening.

## Impact

- **Code:** `eQuantic.UI.Native.Shell.Android` (`PhotonActivity`, `PhotonSurfaceView`, `ViewInWindow`, `PhotonAccessibility`, `SemanticsSnapshot`).
- **Public surface:** `PhotonActivity.OnTouchEvent` leaves, in the native track, which is experimental.
- **Unchanged:** a finger exploring the screen for a screen reader, which the view already heard, and Android 15, where the view is the window.
