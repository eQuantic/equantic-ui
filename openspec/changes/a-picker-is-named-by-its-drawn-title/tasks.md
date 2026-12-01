## 1. The combobox is a nameable control

- [x] 1.1 The anchored node whose panel is a listbox and whose anchor is a `Pressable` is a nameable control on the server's lowering (`WebLoweringVisitor`, `NamingParts`), the browser's (`lowering.ts`, `naming-parts.ts`) and Photon's (`NamedByParts`), claimed against the naming parts when its anchor carries a label
- [x] 1.2 Prove it on the three: a combobox named by the part beside it, one that names itself kept by its own label, and a part beside a combobox and a field refused; each case fails with main's resolvers

## 2. The pickers and the select

- [x] 2.1 `TimePicker`'s title is a naming part, its trigger unlabelled while the title names it; `semanticLabel` names it over the title; the SDK's word with neither; `DateTimePicker` hands its time half both
- [x] 2.2 `Select(title:, semanticLabel:)` replacing `label:`, `TitleHidden` replacing `LabelHidden` and refused with no `semanticLabel`; a blank title or semantic label is none
- [x] 2.3 Prove a picker and a select titled by an app's own component named by its words on the web and on Photon, and fails without the part

## 3. The tree follows

- [x] 3.1 Every call site that named `Select(label:)` or set `LabelHidden` on a select, in the samples, the templates, the tests and the wiki's snippets
- [x] 3.2 `Select(label)` leaves `inputs-and-pickers.baseline.txt`, `Select(semanticLabel)` enters as #1609's members did, and `TimePicker(semanticLabel)` takes their reason
- [x] 3.3 The public API declared; the transpiled pins, the parity fixture, the variant matrix and the served runtime's delta written again

## 4. Documentation

- [x] 4.1 The wiki's Components page drops #1609's note on the pickers, and the Upgrading page gains the select's migration line and loses the note, in every language each is written in, on the wiki branch named like this one
- [x] 4.2 One ledger entry under `docs/ledger/`, citing #2061

## 5. Proof against the real thing

- [x] 5.1 The full local suites (Web, Server, Native.Engine, Testing, Compiler, Conformance), the runtime's `TestRuntime` and the samples
- [ ] 5.2 Archive with `openspec archive a-picker-is-named-by-its-drawn-title --yes` before the merge
