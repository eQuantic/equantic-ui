# Proposal

Closes #3344, a sub-issue of #3142 (the bugs of the 1.0 sweep), and #881, a sub-issue of #196. On Android, an app's icon fills the shape the launcher cuts, and the clock and the icons of the system's bars can be read over an app in light mode.

## Why

Both are what a person sees before the app does anything, and both looked right on every other platform from the same code.

- **The icon.** Since Android 8, the oldest one a Photon app installs on, a launcher cuts an icon's shape itself, from an adaptive icon: two layers of 108dp, of which it shows the middle 72. The SDK wrote the five plain pictures of before. A launcher puts a plain picture, made smaller, in a circle of its own, so every app was a small square in a circle beside icons that filled theirs.
- **The bars.** The app is drawn under them, and Android does not look at it to draw what they hold: an app says it, and nothing here did. The clock, the battery and the notifications were white whatever the screen, so over a light one they were white on white. The navigation was dark whatever the screen.

## Prior art

- **Flutter** leaves the icon to the app, whose template has the plain pictures, and most apps take a package for the adaptive one. For the bars it has `SystemUiOverlayStyle`, which its `AppBar` sets from the brightness of its own background, and an app without one sets by hand.
- **.NET MAUI** makes an adaptive icon from `MauiIcon`, a background and a foreground, with the foreground scaled to stay in the safe zone. For the bars, an app sets the style in its Android theme, or takes the status bar behavior of the Community Toolkit.
- **Blazor** in a phone app is a MAUI one.

`IAppIcon` is one picture, a whole square that each platform masks, and it says nothing of which part is the mark. So this does not cut it in two: the artwork stands where the shape is cut, whole, as an iPhone masks it. For the bars, the host already knows the mode it draws in, so the shell says it and no app has to.

## What Changes

- The build writes an adaptive icon, `mipmap-anydpi-v26/ic_launcher.xml`, and the artwork it names in the five densities, in place of the five plain pictures. The artwork takes the middle 72 of its 108, and goes on around it in the colour its edge ends in, since a launcher may move the drawing under its shape.
- An app with an adaptive icon of its own in `Resources` keeps it.
- The Android shell tells the system to draw what the bars hold dark over an app in light mode, and light over one in dark mode, whenever the mode changes and only where the app is under the bar. It gives the window the app's ground too: from Android 15 the system lays that ground under the navigation's buttons, and draws them dark over a light one whatever the app says, and the theme's is light in both modes.

There is no cut of its own for the icons a wallpaper colours. That one is drawn from its transparency alone, and no artwork says what of it is the mark: `AppIconUse.Small` may be transparent around a full plate, whose silhouette is a blank square. From Android 16 QPR 2 the system makes one for an app that has none.

Below Android 15 the view stands between the bars, whose ground is the system's, and they stay as they were.

What a developer writes does not change.

## Capabilities

### Modified Capabilities

- `app-icon`: the icon on Android is an adaptive one.
- `phone-window`: what the bars hold is drawn for the mode of the app under them.

## Impact

- **Code:** `eQuantic.UI.Native.Build` (`AndroidIcons`), `eQuantic.UI.Sdk.Native` (`Sdk.props`), `eQuantic.UI.Native.Shell.Android` (`PhotonActivity`, `BarContents`).
- **Public surface:** unchanged.
- **Unchanged:** the icon of every other platform, and the bars of an iPhone.
