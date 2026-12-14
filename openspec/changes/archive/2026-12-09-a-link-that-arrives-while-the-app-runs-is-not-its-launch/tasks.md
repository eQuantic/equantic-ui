## 1. The Windows runner

- [x] 1.1 `WindowsDeepLinks.Start`: forward to a running instance, and otherwise `StartedWith` the launch URL or null;
  `WindowsPhotonRunner` starts through it.
- [x] 1.2 Check: `WindowsShellTests` — a normal start has no launch after a link arrives, a link start keeps its link,
  a forwarded link ends the start. With the runner's old `Offer`, the first fails.

## 2. Records

- [x] 2.1 `DeepLinkRelay`'s documentation; the ledger entry; #874 keeps its macOS half.
- [x] 2.2 Check: the Native.Engine suite on Windows, `check-openspec.sh`.
