## Prior art

- **Flutter** has no find in a text field: neither `EditableText` nor the Cupertino field exposes one, and its
  repository never names iOS's find interaction. **Blazor** has none, since an `InputTextArea` leaves find to
  the browser, and **MAUI**'s `Editor` has none either. There is no shape of theirs to follow for the bar. For
  the keys there is: a Flutter app picks its shortcuts by platform, a map of activators per
  `defaultTargetPlatform`, which is what a `Shortcut`'s convention is here.
- **VS Code** is the model, as in every slice of the editor. Its search runs line by line unless the pattern
  can match a line break, its whole word is a check on both edges of a match, a replacement goes to the next
  match, and replace all is one command between undo stops. Past 19,999 matches it rewrites the whole text as
  one edit. Only the ideas are here.
- What differs: VS Code's patterns are JavaScript's. Here they are .NET's on both targets, the decision taken
  for #1131, so a pattern written in a C# test finds the same text in the editor.

## Context

The bar's state is three fields of the `CodeEditor` component, and ⌘F is a chord of the component's own, so an
app cannot open find from a menu, drive it in a test with no screen, or rebind it. The go-to field and the
folding, which came later, are sessions on the controller with their commands in the keymap.

An edit rebuilds the document's list of lines. Measured on .NET over 50,000 lines, one edit takes 0.4 ms, so
50,000 replacements made one at a time took 19 seconds, while finding them took 7 ms.

## Goals / Non-Goals

**Goals:**

- The three toggles and the replacement of VS Code, with its keys in both conventions.
- One search, one answer, on both targets.
- Replace all in one undo step, over a large file without freezing it.

**Non-Goals:**

- Find in the selection, preserve case, and the `\u` `\l` case operations of a replacement: VS Code's later
  additions, each a follow-up if an app asks.
- Find across files: the app owns its documents.
- A history of searches in the field.

## Decisions

- **What is looked for is one value, `CodeSearch`**: the text, `MatchCase`, `WholeWord` and `IsRegex`. The bar,
  the app's `Search` and `FindAll` take the same one. `Error` answers why its pattern cannot be searched, and a
  search with an error finds nothing, so a pattern half typed never throws out of a build.
- **A session on the controller, `CodeFind`**, holds whether the bar shows, whether it replaces, the search,
  the replacement and the matches, found again only when the document or the search changed. The component draws
  it, as it draws the go-to field.
- **The host says whether it draws the bar**, `CodeFind.HasBar`, off until it does. A controller is also a
  diff's side, a cell being edited and the sheet's name box, where a key that opened the bar would be taken and
  show nothing, and the browser's own find would no longer open. The ready-made editor turns it on. A search an
  app gives a controller with no bar is still walked by F3.
- **Whatever moves the selection or writes raises `Changed`**, once, so an app's menu that runs the session is
  drawn and told like a key.
- **Plain text stays a search for text**, with no `Regex` built, and `IsRegex` builds one, with
  `CultureInvariant`, and `IgnoreCase` unless the case matters. The compiled pattern is kept for the last search.
- **Line by line, unless the pattern can cross one.** `^` and `$` then stand at each line's ends with nothing
  said. A pattern holding a line break, `\n`, `\r` or `\W`, VS Code's own rule, is run over the whole text with
  `Multiline`, and its matches are turned into positions in one walk.
- **Whole word is a check on the match**, the engine's own `Whole`, which selecting occurrences already uses: a
  match that cuts a word at either edge is left out, in plain text and in a pattern alike.
- **A step never sticks.** A pattern may match nothing at all (`^`, `x*`), and a step from an empty match goes
  to the first match after it.
- **Replace takes the match the selection is on.** When the selection is no match, it selects the next one and
  writes nothing, as VS Code does, so a person always sees what will change. The replacement is read through
  the match itself (`Match.Result`), found again on its own line, so a lookaround sees the text around it.
- **Replace all is one edit per match up to 1,000, and one edit over the stretch they span past that.** One
  edit per match carries every mark exactly. One edit over the stretch costs what a single edit costs, and the
  marks inside it are the next answer's to settle. Both write the same text, which a test compares, and both
  are one undo step.
- **The bar's keys come from the keymap.** In the code the keymap answers them. In the bar's fields no model
  hears a key, so the bar is wrapped in a `Shortcut` for each chord the editor's bindings give its commands,
  and an app that rebinds one has it rebound in both places.
- **A `Shortcut` says which tradition it belongs to.** Alt+C is the toggle on Windows and types `ç` on a Mac,
  where a bar that bound it would take the character from the person typing it. Only the host knows where it
  runs, so the binding carries the convention and the host compares.

## Risks / Trade-offs

- A pattern that backtracks without end freezes the page, since a browser cannot interrupt a match. → On Photon
  the match has a time limit and the bar says so. In the browser this is VS Code's exposure too: the pattern is
  the person's own, in their own editor.
- A page with an editor loads 9.3 KB more. → It is a module of its own, cached with the runtime's set, and
  only such a page loads it.
- A pattern .NET has and the browser's twin refuses (#1131 lists them) works on Photon alone. → It says so
  under the field, in the exception's own words.
