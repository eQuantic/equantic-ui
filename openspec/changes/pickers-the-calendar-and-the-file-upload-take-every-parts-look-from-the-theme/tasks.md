# Tasks

The three groups after the first are the three slices of `design.md`. Each is taken over by the change of its own
slice. A group's C# lands with its TypeScript twin in the same commits.

## 1. Measure what the design rests on

- [ ] 1.1 Pin, before any edit: the variant matrix, the transpiled pins and the goldens of the six components; what
      each says (role, name, state) on the web and in Photon's semantics, a panel open and closed;
      `ThemeBridgeTests`; the census as cut, and how it draws an open panel.
- [ ] 1.2 Whether the active cell of a `Navigable` shows its box's `Focus` diff, on the web and on Photon; written
      into `design.md` beside D2.
- [ ] 1.3 `DatePicker.kt` and `ExposedDropdownMenu.kt` read whole, and the same calendar and dropdown built in
      Compose for the goldens of groups 2 and 3.
- [ ] 1.4 What #815 left `FileUpload` reading, on the branch as cut.
- [ ] 1.5 Check: the pins of 1.1 are green on the branch as cut, on both targets.

## 2. A picker's panel and its rows (K1) (#3136)

- [ ] 2.1 `OptionsTheme`, `OptionParts` and `InputTheme.Options` with their `Merge` and `Default`;
      `InputTheme.PanelElevation`, `.PanelBorderColor` and `.PanelRowHeight` go. The twins and the bridge's pin, read
      line by line.
- [ ] 2.2 `Select` and `TimePicker`: one builder of the panel and of a row, read by both; `Highlighted` then
      `Selected`; the check not built where its look states no size; the panel's `Enter` and `Exit`.
- [ ] 2.3 `PhotonTheme` answers the default; `MaterialTheme` states `MenuTokens` and the select's selected row.
- [ ] 2.4 The census draws both panels open, with a chosen, a highlighted and a disabled option and a group; the
      21 lines of `Select` and the 18 of `TimePicker` regenerated, each remaining one `kept:`; a source test each.
- [ ] 2.5 Proof: the matrix's files byte for byte; a row at rest, hovered, highlighted, chosen, and chosen and
      hovered, on both targets, an assertion beside each; Material's dropdown against the tokens and beside
      Compose's; the listbox's keys and what it says unchanged.

## 3. A calendar's days and a date picker's panel (K2) (#3137)

- [ ] 3.1 `CalendarParts` and `CalendarTheme` with `Merge` and `Default`; the 20 members go. The twins and the
      bridge's pin.
- [ ] 3.2 `Calendar`: the parts from the sets, today then selected; one box where no layer sizes the mark, two
      where one does, the cell pressed; a day out of range by `Day.Disabled`; the paging buttons' `style:`.
- [ ] 3.3 `DatePicker`: `Panel`, `Opener`, `PanelGap`, `Enter` and `Exit`; the sheet by its own slot, and
      `BottomSheet`'s internal `Fill` goes. `DateTimePicker`: `FieldGap`.
- [ ] 3.4 `PhotonTheme` answers the default; `MaterialTheme` states the calendar and the panel from the tokens.
- [ ] 3.5 The census draws a calendar with today, a chosen day and a day out of range, and an open `DatePicker`;
      the lines regenerated; a source test per component.
- [ ] 3.6 Proof: the matrix's files byte for byte; Material's grid 336 wide with marks of 40 on both targets, and a
      press at a cell's corner chooses its day; today, chosen and today chosen on both targets; right to left; the
      grid's keys and what a day says unchanged.

## 4. A file upload's drop area and its rows (K3) (#3138)

- [ ] 4.1 `UploadTheme`, `UploadParts` and `InputTheme.Upload` with `Merge` and `Default`. The twins and the
      bridge's pin.
- [ ] 4.2 `FileUpload`: the parts from the sets; `DraggedOver` on the rebuild it makes; `Failed` over a row;
      `Area.Disabled`.
- [ ] 4.3 `PhotonTheme` answers the default; `MaterialTheme` keeps the anatomy with its roles and says so.
- [ ] 4.4 The census draws the area under a carried file, disabled, and with a failed row; its ten lines
      regenerated; a source test.
- [ ] 4.5 Proof: the matrix's file byte for byte; a dashed area at rest and a solid one under a carried file, on
      both targets (a browser test that carries a file, and Photon's drop); what the upload says unchanged.

## 5. The documents, in each slice

- [ ] 5.1 The wiki's Fields and Styles page in five languages, each section under the mark of the release it
      ships in; the Upgrading entry for the lines of `design.md`.
- [ ] 5.2 The ledger entry under `docs/ledger/`, citing the slice's issue; `docs/design/tokens.json`; the served
      runtime's delta; the company site's `src/` searched for `CalendarTheme` and `InputTheme`.
- [ ] 5.3 The plan (`docs/design-systems/2452-…`): slice 9's row and paragraph. The census's reason for
      `CalendarTheme.PanelBorderWidth`, which names two files that read another record.
- [ ] 5.4 Check: `./scripts/check-openspec.sh`.
