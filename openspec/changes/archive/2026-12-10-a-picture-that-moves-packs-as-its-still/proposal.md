# Proposal

Closes #2200, a Bug under #2069.

## Why

main is red since #2193 put `assets/readme/hero.gif` at the top of the README's body. `ReadmeCapturesTests` fails
twice on every system:
- the GIF has no entry in `assets/readme/captures.json`;
- the README shows a picture that moves.

The second rule is about nuget.org. The README is every package's readme there, and nuget.org gives an animated
image no control to stop it, which fails WCAG 2.2.2's pause rule for anything that moves for more than five seconds.
`hero.gif` is 52 frames of 0.1 s, looping without end. GitHub does give a control, and Edgar chose to keep the GIF
there and give nuget.org a still in its place.

## What Changes

- `assets/readme/hero.png`: a still of the four platforms the GIF shows, a frame of each of its four parts (web,
  native desktop, iPhone and Android, one C# codebase), two by two at 1200×750.
- `assets/readme/captures.json` records `hero.gif`: the files of the screens it shows, the target `tour` (it is
  put together by hand, not by `scripts/capture-readme.sh`), and its `still`, `hero.png`.
- `WritePackageReadme` (`Directory.Build.targets`) writes each GIF's still, the PNG of the same name, where the
  README shows the GIF. `scripts/check-package-readme.cs` reads the packed readmes the same way.
- `web-dashboard.png`, which #2193 replaced at the top of the README and which no other line shows, leaves the folder,
  its record, the capture script's list (`scripts/readme-captures.py`) and `scripts/ci-changes.sh`'s self-test.
- `ReadmeCapturesTests`:
  - a picture is still, or a GIF whose record names its still, which is itself still;
  - the folder holds the pictures on record and their stills;
  - a package's readme shows no picture that moves.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `working-agreement`: "A picture in the README is a capture, taken again when its screen changes". A picture is
  still, or a GIF whose still every package's readme shows.

## Impact

- `assets/readme/`, `Directory.Build.targets`, `scripts/check-package-readme.cs`,
  `tests/eQuantic.UI.Web.Tests/ReadmeCapturesTests.cs`
- Every package's readme on nuget.org shows `hero.png` where GitHub shows `hero.gif`.
