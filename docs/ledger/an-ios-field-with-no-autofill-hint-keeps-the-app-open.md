- **2026-11-30 · An iOS field with no autofill hint keeps the app open**: the phone's keyboard on iOS closed the app
  whenever it was configured for a field that asks no autofill (a plain, number or decimal field, an obscured one, a
  code surface): it handed the .NET binding of `textContentType` a null the binding refuses to pass on, so the Wallet's
  Detail screen, whose sheet puts the caret in its amount field, closed at launch. The session now says which autofill
  a field asks, and none goes to UIKit as nil, its own default, through the setter's message. `check-ios-launch.sh`
  launches the Detail screen too and fails when the app is gone before its frames
  ([#2047](https://github.com/eQuantic/equantic-ui/issues/2047), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
