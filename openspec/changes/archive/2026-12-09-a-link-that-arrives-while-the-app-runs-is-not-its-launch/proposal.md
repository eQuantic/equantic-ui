## Why

Part of #874, a Bug under #196 (platform and lifecycle), its Windows half. `IDeepLinks.Launch` is "the URL this app was
launched with, or null when it was started normally". `WindowsPhotonRunner` only offered the launch URL to its
`DeepLinkRelay`, and a relay that is only offered URLs takes the first it sees for the launch: an app started from its
icon answered `Launch` with a link that a second instance forwarded through `WM_COPYDATA` while it ran. Windows knows
the difference, because the launch link is among the process's arguments.

## What Changes

- **The Windows runner says what the start came with.** `WindowsDeepLinks.Start` (internal) forwards the launch URL to
  a running instance first, as before, and otherwise calls `DeepLinkRelay.StartedWith` with the URL or null, as the
  phones have since #777. A normal start answers `Launch` with null whatever arrives later, a link start answers the
  link, and a later link is delivered to subscribers.
- `DeepLinkRelay`'s documentation names Windows among the shells that know.

The macOS half of #874 stays open: its shell calls `finishLaunching` by hand and runs its own loop, and which side of
that line the launch AppleEvent lands on has to be measured on a Mac before its shell says `StartedWith`.

For a developer nothing is written. Parts reached: the Windows shell. Neither the public nor the developer surface moves.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `deep-links`: on Windows, `Launch` answers what the process was started with.

## Impact

- `src/eQuantic.UI.Native.Shell.Windows`: `WindowsPhotonRunner`, `Devices/WindowsDeepLinks.cs`.
- `src/eQuantic.UI.Primitives/Devices/IDeepLinks.cs`: documentation.
- `tests/eQuantic.UI.Native.Engine.Tests/WindowsShellTests.cs`.
