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

- **A node, `Hero(tag, child, motion, path, shuttle, placeholder)`**, Flutter's name and knobs. It is
  layout-transparent: its child lays out and draws where it stands. When one commit (a navigation's page swap, a build
  that switches screens) takes away the Hero showing a tag and shows another Hero of the same tag somewhere else, a
  shuttle flies from the departed one's box to the arriving one's, above everything the app draws, and lands in place.
  Edgar settled the contract on 2026-12-14, and every knob lands before 1.0:
  - `tag` is a `string`. Two Heroes are the same element when their tags are equal.
  - `motion` (`MotionSpec?`) overrides the flight's motion for one Hero; null means the theme's flight role.
  - `path` (`FlightPath?`) is the path the box flies along: `FlightPath.Straight` (the default) or `FlightPath.Arc`,
    Flutter's `MaterialRectArcTween` rule. An abstract type, as `Simulation` is, so a third path is not a break.
  - `shuttle` (`Func<HeroShuttle, VisualNode>?`, Flutter's `flightShuttleBuilder`) builds what flies, on every frame,
    handed the eased progress, the in-flight size and the two Heroes' children as pictures (`From`, `To`). Null means
    `To`: the arriving child's picture, taken when the flight starts, scaled uniformly to cover the in-flight box and
    clipped to it, so a wide header flying into a square thumbnail is cropped and never squeezed.
  - `placeholder` (`Func<HeroPlaceholder, VisualNode>?`, Flutter's `placeholderBuilder`) stands at the arriving Hero's
    place during the flight, handed its size and its child. Null means today's empty box of the Hero's size: the child
    kept in place, drawn transparent, keeping its semantics and its input.
- **A fifth motion role, `Flight`, in the handoff and in the theme.**
  - `Motion.Flight = new MotionSpec(Motion.SlowMs, Curve.Standard)`, 300 ms on the standard curve, on the handoff's
    ladder, published as `motion.roles.flight` in `docs/design/tokens.json` and pinned by `HandoffTokenPinTests`.
  - `IAppTheme.MotionRoles` (a `MotionRoles` record that states the handoff's value, as `SpaceScale` does, and that #2465
    gives the other four roles) lets a theme give its own, and `With(motion: …)` gives one theme another's:
    `MaterialTheme` gives Material 3's container transform, 500 ms (`md.sys.motion.duration.long2`) on the emphasized
    easing, whose cubic is `Curve.Standard`. Where M3 and the handoff disagree (500 against 300), each theme answers
    for its own design system; the design says why.
  - The theme crosses to the browser through the theme bridge, as the rest of it does.
- **The rules are written once in C#** (`HeroFlights`, `HeroFlight`, `FlightPath`, `Rect.Lerp`, in
  `eQuantic.UI.Primitives`) and
  transpiled into the runtime, so the browser and Photon decide the same flights and draw the same box at the same
  time:
  - a tag shown by one side only does not fly; the arriving Hero is drawn in place at once;
  - a tag shown by two Heroes on one side does not fly, and says so in development (`DevelopmentNotices`); a Hero that
    has no box (an adaptive arm the browser hides) is not counted;
  - a matched Hero inside another matched Hero flies inside its outer Hero's picture, and not on its own;
  - a commit that takes the arriving Hero away mid-flight and shows its tag again elsewhere starts the next flight
    from where the shuttle is, as `AnimatedBuilder` starts a new target from where its value is (#1559);
  - the destination box is read again on every frame, so the scroll the router applies after a forward navigation
    (`Router.activate` → `applyScroll`, `src/eQuantic.UI.Runtime/src/router/router.ts`) is followed, not overshot.
- **Reduce Motion** replaces the flight with the arrival half of the handoff's crossfade, as Edgar chose: nothing
  moves, neither builder is called, and the arriving Hero fades in at its own box over `Motion.ReducedCrossfadeMs`.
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

// The knobs, when a Hero wants them
Hero($"photo-{Id}", Image(item.Picture, ImageFit.Cover),
    path: FlightPath.Arc,
    shuttle: s => Stack(width: SizeValue.Fill, height: SizeValue.Fill, children: [
        Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Opacity = (float)(1 - s.Progress) }, s.From),
        Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Opacity = (float)s.Progress }, s.To)]),
    placeholder: p => Box(new BoxStyle { Width = p.Size.Width, Height = p.Size.Height, Background = theme.SurfaceSubtle }))

// A theme's own flight
public MotionRoles MotionRoles => new() { Flight = new MotionSpec(500, Curve.Standard) };
```

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `motion`: ADDED requirements for the shared element's flight, its matching rules, its drawing on each target and
  Reduce Motion. #1559, which created the capability, and #713 are on `main`, and this change's delta only ADDS
  requirements.

## Impact

Parts reached, in order:
- **The design handoff** (`docs/design/`): `tokens.json` gains `motion.roles.flight` (300 ms, standard) with a note
  that Material's theme answers 500 ms; the Foundations page's motion roles (section 06) list the role.
- **The vocabulary** (`eQuantic.UI.Primitives`): `Motion.Flight`; the `MotionRoles` record and `IAppTheme.MotionRoles`,
  forwarded by `OverriddenTheme`; `AppThemeExtensions.With`'s `motion`; the `Hero` node (`NodeKind` `"hero"`) and its
  factory; `FlightPath` with `Straight` and `Arc`; `HeroShuttle` and `HeroPlaceholder`; `Rect.Lerp`; `HeroFlights` and
  `HeroFlight` (client code, `[TwinIsTranspiled]`).
- **The themes**: `PhotonTheme` takes the handoff's role by the record's default; `MaterialTheme`
  (`eQuantic.UI.Material`) sets `MotionRoles` to Material 3's flight.
- **The runtime** (TypeScript): `Rect.lerp` on the hand-written twin in `shared/value-types.ts`; `motionRoles` on the
  browser's `AppTheme`, its default in `interface-defaults.ts` and its wire form in `theme-bridge.ts`; `Motion.flight` in
  the generated design system; a `heroes` module that keeps each Hero's state on its position, reads the boxes at the
  end of a pass, matches after its write, and flies each shuttle in a layer of its own on the frame ticker, rebuilding a
  developer's shuttle builder per frame as `animated-builders.ts` does; the lowering strategy of the node; the two calls
  in `exitPass` and in `AnimatedBuilderState.redraw`.
- **The web realizer and the server** (`eQuantic.UI.Web`): the server lowers a Hero to its child alone, with no
  wrapper; `ThemeBridge.SerializeJson` carries the theme's `MotionRoles`.
- **Photon** (`eQuantic.UI.Native.Components`, `eQuantic.UI.Native.Framework`): a `HeroState` on the position, the
  paint walk records each live Hero's window box and last paint, the host draws the default shuttle as a picture and a
  builder's shuttle in a root of its own laid out at the in-flight size per frame, above the page and its overlay
  layers, and swaps a placeholder in at the start and out at the landing.
- **eqc**: no change of its own beyond transpiling the new types.
- **The SDKs and the templates**: none.

The public surface grows, and nothing is removed, so there is **no break** and no migration line:
- `eQuantic.UI.Primitives`: `Hero` (its constructor and properties `Tag`, `Child`,
  `Motion`, `Path`, `Shuttle`, `Placeholder`), `FlightPath` (`Straight`, `Arc`, `At`), `HeroShuttle`
  (`Progress`, `Size`, `From`, `To`), `HeroPlaceholder` (`Size`, `Child`), `MotionRoles` (`Flight`),
  `IAppTheme.MotionRoles`, `Motion.Flight`, `Rect.Lerp`, `HeroFlights`, `HeroFlight`;
- the factory `UI.Hero`, in the file that declares the factories;
- `eQuantic.UI.Material`: `MaterialTheme.MotionRoles`.

Each project declares them in the file of this change's branch, `PublicAPI.Unshipped.feat-an-element-flies-between-routes.txt`,
and the served runtime's growth is this change's own delta under `Budgets/served-runtime/`.

The developer surface (`tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt`) does not move: a theme is C#.

Principles followed (`docs/PRINCIPLES.md`):
- 2, think as an SDK: the request is "a list-to-detail flies its picture"; the capability is a shared element over
  any commit, on both targets.
- 4, written once and realized per target: the flight's rules and its box over time are one C# source.
- 5, the vocabulary speaks no target's language: `Hero` and `tag` are Flutter's words, and no `view-transition-name`
  or other web word reaches C#.
- 6, ask Flutter and read how it was built: the name, the knobs, the default shuttle, the hidden destination, the
  re-read destination and the arc's rule are Flutter's (`heroes.dart`, `arc.dart`).
- 7, the design handoff is the authority: the flight's role is published in `docs/design/` and pinned, on the
  handoff's ladder; Material's 500 ms lives in Material's theme, not in the handoff.
- 15, customized all the way: the shuttle and the placeholder take the developer's own nodes.
- 9, the structural fix and the instrument that fails: a duplicated tag is reported, never guessed at.
- 13, nothing is kept beside anything.

One rule is **bent**, and the design says why: Flutter flies Heroes only when its `Navigator` changes route; here a
Hero flies at any commit that swaps it, because Photon has no navigator and its screens switch by a build.
