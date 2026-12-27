# Tasks

One pull request, 13 points, closing #2728 and #3012 (`design.md`, Open question 3, says where it splits if the owner
wants two). The order is the engineers': the vocabulary before any realizer, a realizer's C# with its TypeScript twin,
and every group ends with the check that proves it against the real thing. `design.md` names each type and why.

## 1. Measure what the design rests on

- [x] 1.1 In Chromium and Firefox, from one page read with the Web Animations API: which timing a transition takes
      into and out of a rule that sets a custom property its list reads; a time that carries the less-motion factor
      inside one; which entry a property named twice takes; how long a glide turned round at a quarter takes; whether a
      property an animation of a state holds is read once the state ends; a registered length beside a property that
      reads it; a child that reads a name its parent's state sets; a list of several entries under two states that
      name different channels. `design.md`, "Measured".
- [ ] 1.2 The same page on WebKit, on the delivery's runner.
- [x] 1.3 In `PerfHarnessTests`, what a frame allocates for a pressed box whose press states a transition, with the
      merged transition built each frame; it decides between keeping the merged value with the node's tracks and
      resolving a channel through the layers (`design.md` D8).
- [x] 1.4 Read Compose's `Ripple.kt`, `internal/Elevation.kt` and the two button token files again at the version
      #1045 pins.
- [ ] 1.5 Proof: 1.2, 1.3 and 1.4 are each a line under "Measured" with the test or the file that showed it, and a
      difference from 1.1 stops the group that rests on it.

## 2. The vocabulary, its twins and its merges

- [x] 2.1 `TransitionSpec.Others`, `.And`, `.Merge`, `.MotionOf` and `.Snap`, and its equality by entries. One place
      that says which family every glided number belongs to and what `Corners` covers, asked by both realizers.
      `StyleChannels.Corners = 64`, with the enum's summary saying what a family is.
- [x] 2.2 `StyleDiff.Transition` (in `IsEmpty`); `BoxStyle.Collapsed` refuses one, naming `Transition`.
      `PartDiff.Transition` (in `Merge` and `Resolve`); `PartStyle.Merge` and `PartStyle.ApplyTo` lay transitions over
      by channel, the disabled diff's included.
- [x] 2.3 The twins: `TransitionSpec` in `shared/transition-spec.ts`, `StyleChannels`, `TransitionSpecValue` and
      `StyleDiffValue` in `shared/nodes.ts`, the part diff in `shared/theme-slots.ts`, the theme's JSON in
      `ThemeBridge.cs`, the generated enum union.
- [x] 2.4 `./scripts/public-api.sh update`, and read the diff: eight members arrive, nothing leaves.
      `EQ_UPDATE_ENUM_VALUES=1`: one line appended and none changed.
- [x] 2.5 Proof: a table test of `MotionOf` that fails with the first entry read for every channel, with the earlier
      entry winning, and with `Size` or `All` not covering the corners; `PartStyleTests` for the three merges, failing
      with the upper transition taken whole; `PartStyleMirrorTests` and `EnumValueAbiTests` pass; the twin's spec
      builds a transition of three entries and answers what the C# answers; the conformance suite executes a
      component whose `Build` writes `.And(…)` on both sides.

## 3. The web writes an entry per channel (C# and its twin together)

- [x] 3.1 `TokenCss`: every list takes each property's timing from `MotionOf` of its channel (`Transition`,
      `TransitionExcept`, `OutlineColorTransition`, `SizeTransition`, `TypeTransition`), and so do a pinned header's
      list, a text's and an anchored panel's (`MotionTransition`). A property is written once, in today's order.
- [x] 3.2 The twin in `lowering/styles.ts` and `lowering/containers.ts`, byte for byte.
- [x] 3.3 The enumeration: every property a list can write names its family, and one with none fails.
- [x] 3.4 Proof: `S6TransitionRealizerTests` pins today's declaration of every one-entry spec the components and the
      samples write and finds the same bytes; two motions are one list with each property once; the later entry
      wins; `Snap` leaves its properties out. The twin's spec asserts the server's strings. Each fails with the first
      entry's timing written for the whole list.

## 4. Photon runs each track on its channel's entry

- [x] 4.1 Every site that asks `TransitionClock.Only(style.Transition, channel)`, or tests a spec's `Channels`
      itself, asks `MotionOf` of the box's effective transition: opacity, blur and transform in `EmitVisitor.cs`; shadows, colours, the border's colours
      and the corners in `EmitVisitor.Chrome.cs`; the sizes, a state's size and the type in
      `MeasureVisitor.Containers.cs`; a table's marks. A source guard refuses a realizer that reads a transition's
      `DurationMs`, `DelayMs`, `Easing` or `Channels` outside `MotionOf`.
- [x] 4.2 A collapsed look's channels leave the transition as an entry of no time laid over it.
- [x] 4.3 The enumeration: every `GlideChannel` names its family.
- [x] 4.4 Proof: frames at fixed times in `S6PaintTransitionTests` and `StateShapeNativeTests`: the colours on 100 ms
      and the corners on 400, half way and at 100 ms; the corners alone; one for everything and another for the
      colours. `PerfHarnessTests.AGlidingScene_ItsSteadyFrameStaysUnderItsCeiling` keeps its ceiling, and a scene whose
      boxes state three entries stays under the same one. Each frame test fails with the first entry read for every
      channel.

## 5. A state's motion on both realizers

- [x] 5.1 The web, C#: a box one of whose states states a transition declares `--eq-glide-<channel>` at rest and in
      each such state's family, and its list reads it (`design.md` D7); the slot of a box a state resizes, a type's
      properties and an outline's colour the same way; a pinned header's scrolled style; a `Simulated` state. Every
      time through `TokenCss.MotionTime`.
- [x] 5.2 The twin, byte for byte.
- [x] 5.3 Photon: `EmitVisitor.Over` lays a state's transition over the style's, the measure walk reads the same
      answer through `ControlStates`, and a box in a state allocates nothing more per frame (1.3).
- [x] 5.4 Proof, the web: realizer tests of the declarations of the specs' scenarios, the twin's of the same strings;
      a browser test in Chrome and Firefox (`control-states.spec.ts`, or a file beside it) that reads each
      transition's own duration and curve with `getAnimations()` into a hover and out of it, from a hover into a
      press and back, with two states naming different channels, for a box inside a box in its state, and with the
      page's scripts off; `reduce-motion-transitions.spec.ts` gains a box whose hover states a transition.
- [x] 5.5 Proof, Photon: frames half way in (200 ms of 400) and half way out (50 ms of 100) of the same box, the
      hover and press pair, and `TwoStatesOnOneBoxTests` with two channels;
      `PerfHarnessTests.AFrameAfterAPress_StaysUnderItsCeiling` keeps its ceiling with a press that states a
      transition. Each fails with the state's transition replacing the box's whole, with the way out taking the
      state's motion, with no resting declaration on the web, and with a time written without `MotionTime`.

## 6. A glide turned round

- [x] 6.1 `TransitionState`: a track keeps the value its glide left and its factor, and `Resolve` shortens a glide
      sent back to that value (`design.md` D5).
- [x] 6.2 Proof: Photon frames at 0, 12.5 and 25 ms after a glide of 400 ms is turned round at a quarter onto a way
      back of 100, and the same three values read in Chrome and Firefox by seeking the transition; a third value
      takes the whole time; a glide turned round twice. Fails with the whole time taken. `B14TransitionTests` and
      `TableViewportGlideTests` pass unchanged or move only as this rule says, each move named in the pull request.

## 7. Material's buttons

- [x] 7.1 `MaterialButtons`: the colours at 15 ms linear and 45 ms linear into a focus; the shadows at 120 ms on
      (0.4, 0, 0.2, 1) into a hover and 120 ms on (0.4, 0, 0.6, 1) at rest; the corners on an entry of their own, with
      the value they have today and a comment that it waits for #2465 and #341; `Disabled` with
      `TransitionSpec.Snap()`. Each value with its file and constant beside it.
- [x] 7.2 Proof: `MaterialButtonsTests` reads each entry; frames at 22.5 ms into a focus, 7.5 ms out of it and 60 ms
      into a hover, on Photon and from the web's declarations; `CatalogLookTests` and the variant matrix do not move
      under `PhotonTheme`, and Material's goldens at rest do not move.

## 8. Coverage, budgets and the two targets side by side

- [x] 8.1 `StyleCoverageTests` asks `BoxStyle.Transition.Others` and each state's `Transition` of the web's lowering,
      its twin and Photon, and each draws it; the email baseline gains no line and a test holds a message's bytes
      with and without them.
- [ ] 8.2 The served runtime's delta under `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/`, with what it
      bought.
- [x] 8.3 The dashboard sample's `/control-states` gains a row: a box of two motions, a box with a way in and a way
      back, a button under `MaterialTheme`; `captures.json` is followed if a README picture's files change.
- [x] 8.4 Proof: the row in Chrome and Firefox and the same screen on Photon's Reference backend answer the same
      values half way in and half way out, from one table both tests read; `./scripts/check-openspec.sh` passes.

## 9. Documentation

- [ ] 9.1 The wiki in its five languages (Fields and Styles: a subsection under the version mark of the release it
      ships in, the older text left as it is), Upgrading (the merge by channel, the shorter reversed glide on Photon,
      Material's 15 ms), a ledger entry under `docs/ledger/` citing #2728 and #3012, the `AnimatedContainer` row of `docs/FLUTTER-PARITY.md`,
      the rows H22, R20, G5 and G6 of the plans under `docs/design-systems/`, and the company site searched for what
      this changes (its `TransitionSpec` lines compile as they are).
- [ ] 9.2 Proof: `DocsIndexTests`, `WikiVersionMarkTests` and `LedgerTests` pass, and the change is archived in the
      pull request with `openspec archive each-channel-glides-on-its-own-motion-into-each-look --yes`.
