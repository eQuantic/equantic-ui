## 1. The seven members take nodes

- [x] 1.1 `Button.Leading` is a `VisualNode?` taken by the constructor's `leading` and the factory's, with no setter, drawn in the row whose container already states the button's icon size and label colour; the spinner still takes the slot while loading
- [x] 1.2 `IconButton`'s `glyph`, `Glyph` and `SelectedGlyph` are `icon`, `Icon` and `selectedIcon`/`SelectedIcon`, nodes taken by the constructor and the factory, with no setter, drawn whole in a box that states the size step and the tint by kind, selection and disabled state
- [x] 1.3 `TextInput`'s and `FormInput`'s `leading` and `Leading` are `VisualNode?`, drawn in a box that states the slot's `IconSize` and the muted text colour
- [x] 1.4 `CultureSwitcher.Icon` is a `VisualNode?` taken by the constructor's `icon` and the factory's, with no setter, handed to its button's `leading`
- [x] 1.5 `SwipeableRow`'s `actionIcon` and `ActionIcon` are a `VisualNode`, drawn in a box that states the slot's `SwipeIconSize` and the action's on-colour
- [x] 1.6 Prove both ways, on Photon and on the web: `Icon(...)` with no look draws the pinned output unchanged (the variant matrix's Photon geometry and semantics, and the parity fixture, moving only by the new wrapper boxes), a node of the developer's own is drawn whole with its own colour, the selected icon swaps, and the spinner still takes a loading button's slot; each fails with the component's old `new Icon(glyph, size, colour)` put back

## 2. The tree follows

- [x] 2.1 Every call site in the components, the samples, the templates, the tests, the runtime's specs and the wiki's snippets writes `Icon(...)` where it handed a glyph, and names `icon:`, `Icon` and `SelectedIcon` on `IconButton`
- [x] 2.2 The seven `glyph` entries leave `buttons-selection-and-progress.baseline.txt`, `inputs-and-pickers.baseline.txt` and `lists-and-tables.baseline.txt`
- [x] 2.3 The change's PublicAPI file, the transpiled twins, the parity fixture and the variant matrix regenerated, and the served runtime's budget
- [x] 2.4 A ledger entry citing #2091, and the wiki's pages in every language they are written in, with the Upgrading page's migration lines in the release this ships in

## 3. Proof and archive

- [x] 3.1 The full local suites, `TestRuntime` and the samples (`DefaultUIDashboard`, `PhotonDesktop`, `WalletMobile`) build and pass
- [x] 3.2 A sample in a browser: the dashboard's buttons led by a node, its icon buttons and its revealed action, drawn at their slot's size in their box's colour, the icon centred on its button and named by its label; an icon button whose icon names its own colour and a field led by a row, which no sample draws, are held by the web's markup in `GlyphSlotsTakeTheDevelopersNodeTests`
- [x] 3.3 `./scripts/check-openspec.sh`, then `openspec archive buttons-fields-and-revealed-actions-take-the-developers-glyph --yes`
