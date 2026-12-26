# Tasks

Taken out of #815's change (`a-text-field-takes-every-parts-look-from-the-theme`), with the same numbers where they
had one. `design.md` names each type and why.

## 1. Measure what the design rests on

- [x] 1.2 In Chrome and Firefox, from one page with its scripts off: whether `:placeholder-shown` matches an empty input
      whose placeholder is a single space, and an input the browser filled in; and that a rule on a control that holds a
      shown value applies. WebKit on the delivery's runner.
- [x] 1.3 Whether a `Text` and a `TextEntry` that state no type take `font-size`, `line-height`, `letter-spacing` and
      `font-weight` from a rule on the box around them, as lowered before this change.
- [x] 1.5 Photon's frame for a text shaped again at each frame of a 300 ms glide, in `PerfHarnessTests`.
- [x] 1.11 Proof: each of 1.2, 1.3 and 1.5 is a paragraph in `design.md` under "Measured", with the script or the test
      that showed it.

## 2. A control's populated state, a state's type and an entry's look: the vocabulary, both realizers, the twin

- [x] 2.1 `BoxStyle.Populated`, `PartStyle.Populated` (in `Merge` and `ApplyTo`), `Control.Populated`.
      `StyleDiff.Type`, `PartDiff.Role` and `.Type` (in `Merge` and `Resolve`). `ContentStyle.Caret`,
      `PartStyle.Caret`. `TextEntry.DrawsPlaceholder`, `.ReadOnly`, and `role` as `TypeRole?`.
- [x] 2.2 The web realizer: the populated family in `StyleAtomizer` beside the three node families, held to the
      nearest control; the placeholder an entry writes inside a control; a state's type; the caret; `readonly`.
- [x] 2.3 The TypeScript twin: `shared/nodes.ts`, `shared/lowering/styles.ts`, the entry's lowering. The twin writes the
      declarations byte for byte.
- [x] 2.4 Photon: the control's populated fact from the entry's editing value, in the type both walks ask; a state's
      type in shaping, interpolated while it glides; the caret's colour; a read-only entry.
- [x] 2.5 The order of the states in both realizers: populated over the collapsed look and under the hover.
- [x] 2.6 `PublicAPI.Unshipped.<branch>.txt` through `./scripts/public-api.sh update`; read the diff.
- [x] 2.7 Proof: `StyleCoverageSuite` fails on each new member until both realizers draw it, and passes;
      `PartStyleMirrorTests` passes with the new members; the sample's `/control-states` gains a populated field, and
      `control-states.spec.ts` asks Chrome and Firefox for it with scripts off and after a keystroke; a Photon frame of
      the same field before and after a character. Each fails with the rule removed, and with the rule written on the
      focus's selector.

- [x] 2.8 A field of the catalog says its ink and its type, found by reading the `VariantMatrix` pins of the six inputs:
      `TextInput`, `SearchField`, the find bar, the go-to and the rename field stated a fill and no ink, and three of
      them no role, so in a section with a look of its own their text took that section's. `AFieldKeepsItsInkTests` puts
      every control of the matrix that holds an entry in such a section, and the three that open one, and each is
      written there as it is outside.

## 10. Documentation

- [ ] 10.1 The wiki in its five languages, a ledger entry, the company site searched: the delivery's, not this slice's
      engineer's.
