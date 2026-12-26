## 1. The manager

- [x] 1.1 `TraversalStop` says whether the stop takes text and whether a walk goes past it, and an autofocus yields only to
      a stop that takes text inside its nearest scope
- [x] 1.2 `Suspend` and `Resume`: the nodes told, the decisions kept, `Unfocus()` meanwhile, a layer opened meanwhile
- [x] 1.3 Cases of `focus-traversal.fixture.json` for 1.1 and 1.2, run on the C# manager and on its transpiled twin, each
      failing with its rule taken out

## 2. The vocabulary and the engines

- [x] 2.1 `TextEntry.Autofocus`, `TextEntry.OnFocusChanged` and `CodeSurface.Autofocus` go. `ICodeSurfaceModel` and
      `ISheetSurfaceModel` hold a `FocusNode` in the place of `FocusVersion` and `FocusChanged`
- [x] 2.2 `CodeEditorController`, `SheetController`, the formula bar and the name box hear their nodes, `RequestFocus()` of
      the controllers goes, and `CodeEditorController.KeyboardLeft()` serves the entry a sheet draws
- [x] 2.3 The go-to field's node, asked as it opens

## 3. The components

- [x] 3.1 `focusNode:` and `autofocus:` on `TextInput`, `FormInput`, `NumberInput`, `MoneyInput`, `DatePicker` and
      `SearchField`, their factories, and a disabled field that is no stop
- [x] 3.2 `CodeEditor`, `CodeDiff`, the find bar, the go-to field and the tree's rename field
- [x] 3.3 Every ready-made field that draws a `TextEntry` takes the two, held by a test that reads the library

## 4. Photon

- [x] 4.1 The surfaces' nodes in their stops' chains, a field inside a composite handed over, and the nodes told inside the
      call that begins or ends an edit
- [x] 4.2 `AdoptAutofocus`, `AdoptFocusRequests` and their tables go
- [x] 4.3 A request enters a surface, and a surface the walk reached takes the keys its model claims and text
- [x] 4.4 The macOS and Windows shells suspend the host with the window's keyboard, and Android and iOS do not
- [x] 4.5 The host's suites, and the macOS shell's on a Mac

## 5. The browser

- [x] 5.1 `text.ts`, `code-surface.ts`, `sheet-surface.ts` and `text-door.ts` lose their focus systems, `eq:mounted` goes,
      and both lowerings write the parse-time autofocus and the surfaces' marks
- [x] 5.2 The driver: the window's focus, a frame's, the selection of a Tab, the caret of a request and of a field the
      server's page focused
- [x] 5.3 End to end in Chromium and Firefox: every scenario of the deltas that names the web
- [x] 5.4 The driver keeps what it read of the page until something in it may have moved a stop

## 6. Proof and documentation

- [x] 6.1 The served runtime's delta, the walk's bytes on a page with a field, and the document sizes
- [x] 6.2 `docs/FLUTTER-PARITY.md`'s row reads SAME, the ledger's file, the public API files
- [x] 6.3 The wiki, in five languages: FieldsAndStyles, Interaction, ListsAndData, CodeEditor, DeclarativeSurface and
      Upgrading
- [x] 6.4 The company's site searched for what the change alters
