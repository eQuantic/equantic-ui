- **2026-12-25 · An app's own capability answers in the browser**: a Bug under the epic of known defects
  ([#2967](https://github.com/eQuantic/equantic-ui/issues/2967)). `AddSingleton<IConsent, ShopConsent>()` replaced the SDK's
  answer on the server and on Photon, and the browser went on with its own, with nothing said. eqc reads the registration and
  writes the app's class into each place of the app's that asks. The library asks too, the cookie banner for the consent and the
  upload for the picker, in modules written once for every app, so a module of the app that imports one of those opens with the
  app's registration, and the browser's container keeps the first it is given. Which entries of the runtime's set reach which
  capability is read from the set's manifest. A class marked `[ServerOnly]` is the server's answer alone, and what the build
  cannot tell (two classes, a factory, a `TryAdd` whose turn beside `AddUI` it cannot read) fails with EQ2116
  (`openspec/specs/app-services`).
