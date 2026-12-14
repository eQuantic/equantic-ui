## Why

Closes #1561, a sub-issue of #193 (motion: Hero, simulations beyond the spring, and what `AnimatedBuilder` means in a
declarative model), in the 1.0.0 milestone's block catalog: Edgar decided on 2026-11-15 that 1.0 waits for every block a
complex component needs, so a developer builds any component in C# with the base blocks alone and no line of
JavaScript.

The general capability is a **shared element**: one thing shown in two places of an app, which the reader should see
travel from the first place to the second instead of vanishing from one and appearing in the other. A list of
pictures that opens a detail page, a contact's avatar that becomes the header of the contact's screen, a card that
grows into the page it opens. Nothing in the vocabulary expresses it today. A page swap on the web replaces the
outgoing page in one reconcile (`navigateToPage`, `src/eQuantic.UI.Sdk/Resources/boot.ts`), and a screen switch on
Photon is one build, so the element jumps. `docs/FLUTTER-PARITY.md` lists `Hero` / shared element as a GAP, and
`FlutterParityPinTests` pins its absence.

## What Changes

- **A node, `Hero(tag, child, motion)`**, Flutter's name and shape. It is layout-transparent: its child lays out and
  draws where it stands. When one commit (a navigation's page swap, a build that switches screens) takes away the Hero
  showing a tag and shows another Hero of the same tag somewhere else, the arriving child flies from the departed one's
  box to its own, above everything the app draws, and lands in place.
  - `tag` is a `string`. Two Heroes are the same element when their tags are equal.
  - `motion` is the flight's `MotionSpec`, the arriving Hero's, and `null` means `Motion.Enter` (300 ms,
    decelerate), the handoff's role for "things arriving": the handoff names motion by role and never by
    milliseconds, and it has no role for a flight yet (an open question in the design).
- **What flies is the arriving child's picture**, taken when the flight starts, as a sortable item's copy is taken on
  both targets (#1537), scaled uniformly to cover the in-flight box and clipped to it, so a wide header flying into a
  square thumbnail is cropped and never squeezed. The arriving Hero keeps its box, its semantics and its input during
  the flight and draws nothing there until it lands.
- **The rules are written once in C#** (`HeroFlights`, `HeroFlight`, `Rect.Lerp`, in `eQuantic.UI.Primitives`) and
  transpiled into the runtime, so the browser and Photon decide the same flights and draw the same box at the same
  time:
  - a tag shown by one side only does not fly; the arriving Hero is drawn in place at once;
  - a tag shown by two Heroes on one side does not fly, and says so in development (`DevelopmentNotices`); a Hero that
    has no box (an adaptive arm the browser hides) is not counted;
  - a matched Hero inside another matched Hero flies inside its outer Hero's picture, and not on its own;
  - a commit that takes the arriving Hero away mid-flight and shows its tag again elsewhere starts the next flight
    from where the picture is, as `AnimatedBuilder` starts a new target from where its value is (#1559);
  - the destination box is read again on every frame, so the scroll the router applies after a forward navigation
    (`Router.activate` → `applyScroll`, `src/eQuantic.UI.Runtime/src/router/router.ts`) is followed, not overshot.
- **Reduce Motion** replaces the flight with the handoff's crossfade: nothing moves, and the arriving Hero fades in at
  its own box over `Motion.ReducedCrossfadeMs`.
- **The web flies on the runtime's own frame ticker, not on the browser's View Transitions API.** The design says
  why: a view transition must be started before the change it animates, and a Hero learns that it flies only after a
  commit; and its box at a given time would not be the C# one Photon draws.
- **The parity table moves.** The `Hero` / shared element row reads SAME, and its pin probes `Hero` in the public
  surface instead of its absence.
- **The samples.** `DefaultUIDashboard` gains a list-to-detail pair of pages whose picture flies (`/gallery` →
  `/gallery/{id}` and back), and `PhotonDesktop` a list-to-detail screen switch that flies the same picture.

What a developer writes:

```csharp
// The list
Pressable(Hero($"photo-{item.Id}", Image(item.Thumbnail, ImageFit.Cover)), () => Navigator.Of(context).Go($"/gallery/{item.Id}"))

// The detail page
Hero($"photo-{Id}", Image(item.Picture, ImageFit.Cover))
```

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `motion`: ADDED requirements for the shared element's flight, its matching rules, its drawing on each target and
  Reduce Motion. **Depends on #1559 / PR #2358**, which creates `openspec/specs/motion/spec.md`, `Simulation`,
  `CurveSimulation`, `ValueAnimation` and `AnimatedBuilder`. The spec is not on `main` at the time of writing; this
  change's delta only ADDS requirements, and it is applied after #2358 merges.

## Impact

Parts reached, in order:
- **The vocabulary** (`eQuantic.UI.Primitives`): the `Hero` node and its factory, `NodeKind.Hero` (appended, as the
  enums are append-only), `Rect.Lerp`, `HeroFlights` and `HeroFlight` (client code, `[TwinIsTranspiled]`), and the
  handoff's motion roles read as they are (no new token).
- **The runtime** (TypeScript): `Rect.lerp` on the hand-written twin in `shared/value-types.ts`; a `heroes` module
  that keeps each Hero's state on its position, snapshots the boxes before a commit, matches after it, and flies a
  copy of the arriving element in a layer of its own on the frame ticker; the lowering strategy of the node; the
  seams in the render flush and in `navigateToPage`.
- **The web realizer** (`eQuantic.UI.Web`): the server lowers a Hero to its child alone, with no wrapper.
- **Photon** (`eQuantic.UI.Native.Components`, `eQuantic.UI.Native.Framework`): a `HeroState` on the position, the
  paint walk records each live Hero's window box, and the host lays out and paints a flying child a second time at the
  in-flight size, above the page and its overlay layers, as a sortable item's copy is drawn (#1537).
- **eqc**: no change of its own beyond transpiling the new types.
- **The SDKs and the templates**: none.

The public surface grows (`Hero`, `UI.Hero`, `NodeKind.Hero`, `Rect.Lerp`, `HeroFlights`, `HeroFlight`) in `src/eQuantic.UI.Primitives/PublicAPI.Unshipped.txt` and the factory's file. Nothing is
removed, so there is **no break** and no migration line. The developer surface
(`tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt`) does not move.

Principles followed (`docs/PRINCIPLES.md`):
- 2, think as an SDK: the request is "a list-to-detail flies its picture"; the capability is a shared element over
  any commit, on both targets.
- 4, written once and realized per target: the flight's rules and its box over time are one C# source.
- 5, the vocabulary speaks no target's language: `Hero` and `tag` are Flutter's words, and no `view-transition-name`
  or other web word reaches C#.
- 6, ask Flutter and read how it was built: the name, the default shuttle, the hidden destination and the re-read
  destination are Flutter's (`heroes.dart`).
- 9, the structural fix and the instrument that fails: a duplicated tag is reported, never guessed at.
- 13, nothing is kept beside anything.

One rule is **bent**, and the design says why: Flutter flies Heroes only when its `Navigator` changes route; here a
Hero flies at any commit that swaps it, because Photon has no navigator and its screens switch by a build.
