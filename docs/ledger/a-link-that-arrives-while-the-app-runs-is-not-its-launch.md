- **2026-12-09 · On Windows a link that arrives while the app runs is no longer its launch link**: the Windows half of a
  Bug under #196 ([#874](https://github.com/eQuantic/equantic-ui/issues/874)). `WindowsPhotonRunner` only OFFERED the
  launch URL to the deep-link relay, and a relay that is only offered URLs takes the first it sees for the launch, so an
  app started from its icon answered `IDeepLinks.Launch` with a link that a second instance forwarded through
  `WM_COPYDATA` an hour later. The runner now tells the relay what the start came with, the URL among its arguments or
  nothing (`DeepLinkRelay.StartedWith`, as the phones do since #777), through `WindowsDeepLinks.Start`, which also keeps
  the forward to a running instance first. An app started by a link still answers it, and a later link is still heard.
  The Mac half stays open on #874: its shell calls `finishLaunching` by hand and runs its own loop, and which side of
  that line the launch AppleEvent lands on is to be measured on a Mac before the shell says `StartedWith`.
