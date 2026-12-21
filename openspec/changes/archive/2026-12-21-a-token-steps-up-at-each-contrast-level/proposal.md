# Proposal

Closes #2480, a sub-issue of feature #2450 (every value a design system varies is a theme value) in epic #1035. It is slice 9 of that feature's plan (`docs/design-systems/2450-the-theme-holds-every-value-a-design-system-varies.md`, decision M6, gap G7), and it builds on #499, which made every shell state the person's contrast.

## Why

A colour steps up with the person's contrast setting in two rungs, `Standard` and `More`, and the design languages the SDK ships or plans do not all have two. Measured on 2026-12-20 (design.md, "The start"):

- **Material 3 has three.** Google's colour algorithm states every role's contrast at four points of a number from -1 to 1, and names 0.5 medium and 1 high. Android's setting writes 0, 0.5 or 1, and Google's own library picks a medium or a high palette from it at 1/3 and 2/3.
- **Android's middle setting paints `More` today.** The Android shell folds the number into two (`modes.Contrast > 0`), so a person who asked for medium is drawn at the highest palette, and a theme has no way to state the one they asked for.
- **A token cannot hold a third pair.** `ColorToken` keeps a light and a dark leg and one pair above them, so Material's medium scheme has nowhere to live, whichever package states it.
- **`MaterialTheme` states no pair above Standard at all**, so the gap never showed: it paints the same at every level.

Apple defines two levels (standard and increased), and so does Photon's own design language (its handoff's "Standard / More"). Both are said exactly today, and stay so.

## What Changes

- **`ContrastLevel.Medium`**, appended with the value 2. The enum's numbers are the order the levels arrived in, never an order of contrast.
- **A `ColorToken` states a pair at each level its language defines.** `WithMedium(light, dark)` states the middle pair, beside `WithMore`. The two are written in either order. A level a token does not state answers the nearest one it does: Medium answers the More pair, then Standard; More answers the Medium pair, then Standard. So a theme that states only More paints it at Medium, which is what Android's middle setting paints today, and a token that states only Medium never drops back to Standard when the person asks for more.
- **A token is what it paints.** Two tokens are equal when they answer the same colour in both modes at every level, however each was written. A derived token (`WithOpacity`, `MidpointWith`, a spreadsheet's reference tones) keeps every level.
- **Android selects one of three.** The shell maps the system's number as Material Components for Android does: `More` from 2/3, `Medium` from 1/3, `Standard` below, and on a version before Android 14.
- **Photon paints the level's own pair**, through the one `Resolve` every paint already calls.
- **The web keeps its two.** A browser reports `prefers-contrast: more` or nothing, and Chrome on Android reports `more` only at the highest setting, so a page paints Standard or More and writes no CSS for Medium. The Medium pair still crosses to the browser with its token, so the token a page's code reads is the one the server held.
- **iOS, macOS and Windows keep theirs**: Increase Contrast and a contrast theme each select `More`.
- **The samples' brand inks state a Medium pair** (`BrandInks`, which the dashboard and the desktop sample share), so a real token with six legs is drawn by both targets' tests.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `design-system`: a colour resolves at one of three levels; a token states a pair per level, answers the nearest stated one, is equal by what it paints, keeps every level when derived, and crosses with the fewest legs that say it.
- `system-settings`: Android states one of three contrast levels.

## Impact

- **Public surface:**
  - `eQuantic.UI.Primitives` (contract): `ContrastLevel.Medium`, and `ColorToken.WithMedium`, `.MediumLight`, `.MediumDark` and `.DiffersAtMedium` are new. Nothing goes. `ColorToken`'s `Equals`, `GetHashCode` and `==` keep their signatures and compare what the token answers.
  - `eQuantic.UI.Native.Components` (experimental): the function that maps Android's number, beside `SystemSettingsFollower`.
  - Nothing outside C# moves: no MSBuild property, configuration section or template parameter.
- **Break:** none an app meets. A theme, a token and a host written before this change compile and paint as they did at Standard and at More. On Android 14 and later, a person whose contrast is medium now sees a theme's Medium pair where it states one, and its More pair, as before, where it does not.
- **What changes in how a value crosses:** a token whose Medium pair is its own is written with it, in the theme's JSON and in a Server Action's argument and result. A theme whose tokens state none sends the JSON it sent before, byte for byte.
- **Parts reached:** the vocabulary (`ColorToken`, `ContrastLevel`, `ReferenceTones`); the runtime's twins of the three; the serializer and the theme bridge of the web target, and the generator of the runtime's design system; the Android shell; the samples' brand. eqc is not reached: the new members belong to a type the runtime already twins by hand. The web realizer's CSS, the iOS, macOS and Windows shells and the email realizer are read and left as they are.
- **Not in this change, and proposed as slices of their own** (design.md, "What this change leaves"):
  - `MaterialTheme` stating its medium and high schemes, which needs Google's contrast curves ported into the package.
  - The person's own palette, a contrast theme on Windows and forced colours in a browser, which Microsoft and the CSS specifications define as a palette that replaces the theme's and never as a level of it.
- **Principles:**
  - 1 and 3: a person's contrast reaches an app with nothing written by its developer.
  - 4: one token, realized by every target.
  - 5: `Medium` is the word both authors who define the level use for it, and it is no element or property of any target.
  - 6: read against Flutter, Compose, SwiftUI, .NET MAUI and Google's own libraries (design.md, "Prior art").
  - 9: the levels are enumerated where they are proved, so a fourth is asked of every paint without anyone remembering.
  - 13: the store that dropped a leg equal to its Standard one goes with the rule it served, and nothing is kept beside the new one.
  - It bends none.
