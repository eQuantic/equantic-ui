- **2026-12-29 · On Android 14 and older, a Photon app hears a touch where the finger is.** The activity heard the
  touches, which Android measures from the window's corner, while the app was drawn in a view that starts below the
  status bar. Every touch landed that much lower than the finger, 128 pixels on a Pixel 6: a tap on a field edited
  another one or none, and a tap on a button ran nothing. A `SafeArea` left the status bar's height empty twice, since
  the bars were read from the window too. The view hears its own touches now, as Flutter's does, and `ViewInWindow` says
  how much of the view a bar, a cutout or the keyboard covers from each side. Android 15 draws an app edge to edge, where
  the view is the window, so nothing there showed it. The walk of a sign-in on an Android 14 emulator for #1762 did
  ([#3304](https://github.com/eQuantic/equantic-ui/issues/3304)).
