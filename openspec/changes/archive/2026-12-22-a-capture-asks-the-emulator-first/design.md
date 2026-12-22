## Context

The demo mode belongs to Android's SystemUI, which reads the setting that allows it through an observer. Asked with
`dumpsys`, its `DemoModeController` says two things of itself: `isDemoModeAllowed` and `isInDemoMode`.

## Decisions

- **Ask `isDemoModeAllowed` before the first command.** Reading `isInDemoMode` after the last one is not enough, which
  was measured on an emulator: with the clock's command sent before the setting and another after it, the bar answered
  `isInDemoMode=true` and showed the real time.
- **No pause.** Six runs on an emulator with nothing else to do never lost a command, and two of three on a busy Mac
  did, so no number of seconds is the right one.
- **The splash screen is a window with a name**, `Splash Screen <package>`, so the question is whether that window is
  gone and the app's own is there. Its colours cannot answer: they are the app's icon's.
- **`cmd statusbar send-disable-flag notification-icons`** hides the icons. The demo mode's `notifications` command has
  no receiver on Android 16.

## Risks

- An emulator whose SystemUI has no `DemoModeController` fails the target, saying the demo mode was not allowed, where
  it used to take the picture unasked. That is the outcome wanted: nothing else says whether the clock is staged.
