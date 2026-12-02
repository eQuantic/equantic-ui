## 1. The controls take their content

- [x] 1.1 `child:` on `Button`, `FormSubmit` and `Chip`, a node, replacing `label:`; the members `Child`, mirrored by the factories, carried by `AdoptConfig`
- [x] 1.2 `title:` on `Checkbox`, a nullable node, replacing `label:`; the member `Title`
- [x] 1.3 Each states its look on the box around the content (`BoxStyle.Content`, `Foreground`), and the button and the chip their icon size
- [x] 1.4 The `Pressable` each returns states no `Label`, so its content names it
- [x] 1.5 Prove both ways: a string draws the pinned output unchanged, a node with a badge or an icon is drawn in the control's look, and a child that is an app's own component names the control, on Photon (the semantics label) and on the web (the button's accessible name); each case fails with the component's old `Text` or `Label` put back

## 2. A chip's avatar

- [x] 2.1 `avatar:` on `Chip`, a nullable node, drawn before the child at the chip's icon size and in its text colour
- [x] 2.2 A selected filter chip draws its check in the avatar's place
- [x] 2.3 Prove the chip's width does not move when it toggles with an avatar, on Photon (its laid width) and on the web (the markup holds one glyph either way, the browser laying it out)

## 3. A group's heading (on #1916's part)

- [x] 3.1 `title:` on `RadioGroup`, a nullable node, replacing `label:`, drawn in `Caption` on one line in the muted colour
- [x] 3.2 The heading names the group through #1916's part, and the `Adjustable` takes no string for it
- [x] 3.3 Prove a heading that is an app's own component names the group on the web (`aria-labelledby` resolves to its words) and on Photon, and fails without the part

## 4. The tree follows

- [x] 4.1 Every call site in the components, the samples, the templates, the tests and the wiki's snippets that named a renamed parameter or read a renamed member
- [x] 4.2 The family's five content entries leave `buttons-selection-and-progress.baseline.txt`; the kept ones stay
- [x] 4.3 The public API declared in this change's file; the transpiled pins and the parity fixture regenerated, and the variant matrix's Photon boxes and semantics unchanged, its markup moving the label's colour onto the control's box and dropping the `aria-label`

## 5. Documentation

- [x] 5.1 The wiki's Components page and the Upgrading page's migration lines, in the five languages, on the wiki branch named like this one
- [x] 5.2 One ledger entry under `docs/ledger/`, citing #1607

## 6. Proof against the real thing

- [x] 6.1 The full local suites (Web, Server, Native.Engine, Email, Compiler, Conformance), the runtime's `TestRuntime` and the `DefaultUIDashboard` and `PhotonDesktop` samples, and a button with a component child read by the browser's accessibility tree
- [x] 6.2 Archive with `openspec archive buttons-selection-and-progress-take-the-developers-content --yes` before the merge
