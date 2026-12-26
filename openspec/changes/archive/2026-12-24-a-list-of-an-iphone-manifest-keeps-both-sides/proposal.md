## Why

Closes #2658, #2689 and #2708, sub-issues of #2498.

An iPhone app that declares a scheme with `builder.Bundle.UrlScheme("acme")` and keeps an `Info.plist` with a scheme of
its own, a sign-in package's say, was built without the declared one: `acme://` opened nothing, and the build said
nothing. The schemes an app asks about (`builder.Workspace.OpensMail()`) went the same way. Apple's packaging merges
manifests in order and takes a list whole from the last one that holds it, so no order keeps both sides.

The lists the SDK writes for every app had the opposite loss. `PhotonApp.plist` said the app's own keys win over it, and
a partial manifest wins over the app's: an app whose `Info.plist` lists the landscape orientations was built upright
only, and one that lists a device capability lost it to `metal`.

And an entry written into the app's `Info.plist`, or taken out of it, reached the app only after a clean build: the step
that compiles the manifest is told the file's path and does not watch the file.

On Android, `builder.Capabilities.UseNetworkStatus()` asked for nothing. The generator knew a declaration by its count of
arguments, and this one has none, since nobody is ever shown a reason for it. The builder refused the empty reason the
method hands on, so an app that made the call stopped as it started, and one that did not was refused the network's state.

A capability held in a constant of the app's, `Use(Reader, "…")`, asked for nothing on either platform, and the build said
nothing: the generator knew the spelling `DeviceCapability.Camera` alone. A blank reason, `UseCamera(" ")`, built, and the
builder stopped the app as it started.

## What Changes

- The URL types, the schemes an app asks about and what the device must have hold what the app declares in C# and what
  its own `Info.plist` lists, each scheme and each word once. Where a package's partial manifest fills the same list, .NET
  for iOS keeps the package's in place of the file's, as it does without this SDK, and the declared entries join it.
- The orientations an app's `Info.plist` lists replace the SDK's portrait, whole: such a list says which way the app
  does NOT turn, so joining the two would undo it.
- A key with a single value keeps the answer it has today: a fact stated by name wins over the `Info.plist`, and the
  `Info.plist`'s sentence for a permission wins over the declared one.
- An app that fills a list from one side alone is built as before, and an app writes nothing new.
- An edit of the app's `Info.plist` reaches the app on the next build.
- `UseNetworkStatus()` is a permission in Android's manifest, needs no reason and stops no app. A declaration is read by
  its parameters, so `Use(reason: "…", capability: DeviceCapability.Camera)` is one too.
- A capability is known by its constant value, and one chosen at run time, or a blank reason, fails the build with `EQ3003`,
  whose message says which it is.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `native-manifests`: a list of the iPhone's manifest that two sides fill, a capability nobody is asked about, and one the build cannot read.

## Impact

- **The native SDK** (`Sdk.targets`): a target that joins the lists from the manifest Apple compiled, right before the
  final one is written, and `PhotonDefaults.plist`, the part of `PhotonApp.plist` an app may state its own way.
- **eqicon**: a `lists` command. `eQuantic.UI.Codegen`'s `PropertyListWriter` gains `Copy`, a tool's surface, which no
  app compiles against. Neither the contract's surface nor the developer surface moves.
- **The native generators and `PhotonCapabilitiesBuilder`**: how a declaration is read, and the reason that is not required.
  No signature moves.
- **`scripts/check-ios-launch.sh`** builds the Wallet with an `Info.plist` of its own, reads the lists of the built app
  and opens a link on the declared scheme.
- **Android and the Mac** are checked for the same loss and are unchanged. Android's merger joins the two manifests entry
  by entry, and the Mac's bundle is written whole from C#.
