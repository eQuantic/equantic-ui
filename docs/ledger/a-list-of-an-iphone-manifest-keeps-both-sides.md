- **2026-12-22 · A list of an iPhone's manifest keeps both sides**: an app with a scheme in its own `Info.plist` lost the
  one it declared with `builder.Bundle.UrlScheme`, and `acme://` opened nothing. Apple's packaging takes a list whole
  from the last manifest that holds it, so no order kept both, and #879's put the declared one first to keep the app's.
  The URL types, the schemes an app asks about and what the device must have are now joined from the manifest Apple
  compiled, each entry once, and merged after it. The measurement found the opposite loss beside it: `PhotonApp.plist`
  said the app's own keys win over it, and a partial manifest wins over the app's, so an app that listed the landscape
  orientations was built upright only. Those lists are in `PhotonDefaults.plist` now, which overwrites nothing.
  `scripts/check-ios-launch.sh` builds the Wallet with an `Info.plist` of its own and opens a link on the declared scheme.
  An edit of the app's own file needed a clean build, since Apple's step watches its path and not the file: it is an input now.
  Android's merger joins entry by entry and the Mac's bundle is written whole from C#, so neither had the loss.
  In the same change, `builder.Capabilities.UseNetworkStatus()` is a permission on Android at last: the generator knew a
  declaration by its count of arguments, and this one has none, and the builder threw on the empty reason it hands on.
  A capability held in a constant asked for nothing, in silence, and a blank reason built and stopped the app: the first
  is read by its value now, and the second is `EQ3003`, as a capability chosen at run time is.
  [#2658](https://github.com/eQuantic/equantic-ui/issues/2658), [#2689](https://github.com/eQuantic/equantic-ui/issues/2689),
  [#2708](https://github.com/eQuantic/equantic-ui/issues/2708). Proposed and archived through OpenSpec
  (`openspec/specs/native-manifests`).
