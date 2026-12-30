# Changelog

## Unreleased

- **A screen that uses an icon pack, a class library or a source package is drawn.** The editor is handed what your
  last build handed the compiler. Such a screen said there was no component in the file. What is still missing is
  marked where the page names it, and so is anything the build would refuse, in the page or in a file it reaches.
- **What you type in a library of the solution is on the page as you type it**, as in a file of the app. A library's file was
  read as the last build left it.
- **A file git, a formatter or an agent makes, renames or deletes is read as it is now.** A file that was renamed kept
  declaring its types until the window was reloaded, and a new one was not seen.
- **A component made through `?.` or `new T()` is on the Photon frame.** `_card?.Header()` stopped the frame with an error,
  and what a generic method made could not be clicked.
- **A component written `new(…)` opens its own properties.** One whose type is said by the field, the variable or the
  parameter it goes to was drawn, and a click on it emptied the panel, or opened the component around it. It is inspected
  and edited as `new Type(…)` is now, on the page and on a Photon frame. Moved into a list of another type, it is written
  with its own, and an edit beside one that would make it another component is refused.
- **A button's label is in the inspector.** A content the file writes as a string, a label or a title, is a text box in
  the panel like any other string. It was left out, because its parameter takes any component. A string
  with an escape only C# has, `\'` or `\U0001F600`, is edited as the C# it is, where it used to empty the panel.
- **A comment goes with its element.** Removing an element takes the comments above it and at the end of its line, and
  moving it, by a key, by a drag or to another container, carries them. A removal used to take the next element's comment
  and leave its own.
- **A container from the palette takes children at once.** Adding a `Column` or a component of your own that takes a list
  writes the list too, empty, so the next insertion or drag goes into it.
- **A Photon frame, from the native engine itself.** The cube button renders the current buffer
  through Photon's normative rasterizer — real glyphs, real theme, the exact pixels the GPU backends
  are pinned against — in a disposable child process, so a page that hangs comes back as a sentence
  instead of a hung preview.
- **The Photon frame is clickable.** Every rendered node carries the C# span that built it, so a
  click on the picture finds the topmost component under the cursor, marks it on the frame, opens
  the inspector and reveals the exact line — the same selection the web canvas answers with,
  because it is the same identity.
- **State survives a recompile.** Click a counter to 7, edit the file, and the preview repaints with
  the new code and the count still 7 — the page's own fields are carried through the same door the
  SSR handoff uses, and a renamed page still starts fresh.
- **Native (Photon) projects preview too.** The design host compiles them against the reference list
  the native SDK now writes, and the extension bundles the browser runtime they don't carry. The
  toolbar says what it is looking at — *native project · web realizer* — and opens in the phone shell,
  because that is the shape the app ships in.
- **An app built for Android previews with its own catalogs.** What the SDK generates for it, the class of a
  `.resx`, `Vectors` and `Fonts`, moved out of the folder .NET for Android keeps the Java bindings in, and the
  preview reads it there.

## 0.2.0 — 2026-08-15

- **A layers list** in the Explorer: the whole screen as a tree, each row naming where it is written
  (`PaymentsPage.cs:28`). Picking a row selects on the canvas; selecting on the canvas marks the row.
- **A toolbar of the preview's own**, with the inspect toggle (a real pressed state) and a **format
  selector**: phone, phone L, tablet, desktop — applied as the framework's own two axes (window size
  class and density), with the adaptive gates resolved against the chosen width and the tree
  re-mounted so density is honest. Phone formats render inside a device shell.
- **Drag between containers.** A node can leave its list for another one in the same file — one edit,
  one undo, re-indented to its new depth, refused with the compiler's own words when it would not
  compile there.
- **Duplicate** (Cmd/Ctrl+D), and a **keyboard** for everything: arrows walk the tree, Alt+arrows
  move the node, Delete removes, Esc lets go.
- **Every list, not only children**: a Grid's `columns` gets the same gestures, with a palette of the
  element type's own values. A `BoxStyle` opens as a key/value sheet — pick a key, type a value,
  remove a row.
- **Closed sets are selects**, whatever the type says: enums, and scale tokens like `Space.S3`
  (inferred from what is written, qualified the way the file qualifies it).
- **A pile is not a row**: inside a `Stack`, the drop mark covers the child the node would land in
  front of, the badge says *in front of Card*, and the panel's arrows read *Send backward / Bring
  forward*.

## 0.1.0 — 2026-08-15

- **Live preview of the unsaved buffer.** A long-lived design host holds the project's Roslyn
  compilation and compiles what is in the editor, not what is on disk; C# errors arrive as ordinary
  diagnostics, and the last good frame stays up while an edit does not compile.
- **Click to select**: every rendered element knows the C# expression that built it, and a click
  lands the editor's cursor on that exact span — in whichever file it is written.
- **A property panel that writes C#** through the document's own undo stack, with every candidate
  edit compiled before it is offered.
- **Insert, move, remove** in declarative `children: [ … ]` lists, with refusals that explain
  themselves before the affordance is drawn.
- Snippets: `eq-page`, `eq-comp`, `eq-stateful`, `eq-action`, `eq-row`, `eq-col`.
