## Why

Closes #2091, a sub-issue of the feature #1545 (every ready-made component takes the developer's own content,
builders and style) under the epic #898 (1.0: the web SDK stable). #1580's design settled the shape: where a
component draws what the developer hands it, the parameter is a `VisualNode`, and #1577 lets the box around that
node state the look it is drawn in, an `Icon` with no size or colour of its own included (`BoxStyle.Content.IconSize`
and `Foreground`).

Measured on main by the guard #2001 taught to see a glyph where content belongs: seven members take only a glyph, and
their entries in the family baselines name this issue:
- `Button.Leading` (`IconGlyph?`) in `buttons-selection-and-progress.baseline.txt`
- `IconButton.Glyph` and `IconButton.SelectedGlyph` (`Icon`) in the same file
- `TextInput(leading)` and `FormInput.Leading` (`Icons?`) in `inputs-and-pickers.baseline.txt`
- `CultureSwitcher.Icon` (`IconGlyph?`) in the same file
- `SwipeableRow.ActionIcon` (`Icons`) in `lists-and-tables.baseline.txt`

A developer who wants a button led by a coloured dot, an avatar or a pack's glyph at its own tint, an icon button that
shows a badge on its glyph, a field led by a flag, a language menu led by the app's own mark, or a revealed action
drawn as their own has no way to say it. `IconButton` even takes an `Icon` node today and throws away everything but
its glyph.

## What Changes

- **A glyph slot is a node.** Each of the seven takes a `VisualNode`:
  - `Button.Leading`, `TextInput`'s `leading` and `Leading`, `FormInput`'s `leading` and `Leading`, and
    `CultureSwitcher.Icon` keep their names, which name the slot and not what fills it.
  - `IconButton`'s `glyph` becomes `icon` and its `SelectedGlyph` becomes `SelectedIcon`, as Flutter's `IconButton`
    names them: the member holds a node now, and a node is not a glyph.
  - `SwipeableRow`'s `actionIcon` keeps its name, beside the `actionTitle` #1615 made a node.
- **The node takes the size and the colour the glyph took.** Each component states, on the box around the node, the
  icon size and the colour it gave its glyph: the button's size-table step in the label's colour, the icon button's
  step in its kind's tint (the selected tint included), the field's leading step in the muted text colour, and the
  revealed action's step in its on-colour. `Icon(Icons.X)` with no size or colour of its own is drawn as the glyph
  was, and a node that names its own keeps it.
- **Nothing else moves.** A loading button still swaps its leading slot for the spinner, an icon button is still named
  by its required `label`, and a selected icon button still swaps to its selected icon.
- **The guard shrinks.** The seven `glyph` entries leave the three family baselines.

What a developer writes:

```csharp
Button("New invoice", onPressed: Create) { Leading = Icon(Icons.Plus) }
IconButton(Icon(Icons.Heart), "Favourite", onPressed: Toggle) { Selected = liked, SelectedIcon = Icon(Icons.HeartFilled) }
TextInput(value, onChanged, "Phone", leading: Row(gap: 4, children: [Text("🇧🇷"), Text("+55")]))
new SwipeableRow(row, actionTitle: "Archive", Icon(Icons.Check), onAction: Archive)
```

Parts reached: the components (`eQuantic.UI.Components`) and their transpiled twins. The web realizer, the Photon
shells, eqc, the SDKs and the templates do not change. The public surface moves: the members and constructors named
above take nodes. The developer surface (csproj, appsettings, templates) does not move.

**Breaks, preview.** A glyph does not convert to a node, so a call that handed one writes `Icon(...)` around it:
`Leading = Icons.Plus` is `Leading = Icon(Icons.Plus)`, and so for `leading:`, `CultureSwitcher.Icon` and
`SwipeableRow`'s `actionIcon`. A call that names `glyph:` on `IconButton` names `icon:`, and code that read
`IconButton.Glyph` or `SelectedGlyph` reads `Icon` or `SelectedIcon`, a node. `IconButton(Icon(Icons.Close), "Close")`
compiles unchanged.

Principles followed (`docs/PRINCIPLES.md`): 15, composed from the base and customized all the way; the preview rule,
a signature widens and the old one goes; and the vocabulary speaks no target's language. None is bent.
