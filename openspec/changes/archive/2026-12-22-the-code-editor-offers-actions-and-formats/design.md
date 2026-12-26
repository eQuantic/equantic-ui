## Prior art

- **Flutter**, **Blazor** and **MAUI** have neither: no text field of theirs knows a problem or a formatter, and each
  leaves an editor of code to a package or to the browser. There is no shape of theirs to follow.
- **VS Code** is the model, as in every slice of the editor. It asks 250 ms after the caret or the problems move,
  asks every provider at once and joins the answers, the fixes first, then the preferred ones. Its bulb stands in
  the line's indent where that has room, by the line otherwise, and its list takes the keyboard. An action's edits
  are asked for when it is chosen, and written before its command runs. It formats with one formatter, makes the
  edits smaller before writing them, and keeps the caret's distance to the top of the view. Only the ideas are here.
- **The Language Server Protocol** gives the answers their shape: a title, a kind, the problems it fixes, whether it
  is preferred, why it is disabled, its edits by document, and edits that may come later (`codeAction/resolve`). A
  formatting answers edits, for a tab size and spaces or tabs.
- What differs: an action here carries no command to be sent back to a server. What it does besides its edits is C#
  the app wrote. And its kind is a closed list of ours, where LSP has a dotted string to look up.

## Context

Everything an editor asks of a language service is a session on the controller: providers in a list, an answer
dropped when it comes too late, a failure raised apart. Edits by document, written as one undo step or refused
whole, came with the rename (#1121). The completion's list is drawn by the code surface as its options, so the
keyboard stays in the code and its input points a screen reader at the entry it is on. The diff engine (`CodeDiffer`)
compares two texts by line.

A controller is also a diff's side, a cell being edited and the sheet's name box, which draw no bulb.

## Goals / Non-Goals

**Goals:**

- Both, from the same C#, on the web and on Photon, driven by keys in a test with no screen.
- A provider written over a language server or over Roslyn maps its answers and nothing else.
- Nothing asked, and no key taken, where the host draws nothing or was handed nothing.

**Non-Goals:**

- Running the preferred action with one key (VS Code's ⌥⌘.), and a fix offered in the problem's card: each is a
  later reader of the same session.
- Formatting as a person types, pastes or saves. An app that saves calls `Editor.Formatting.Format()` first.
- Headings over the groups of the list. The groups are in order without them.

## Decisions

- **Two sessions, `CodeActions` and `CodeFormatting`.** They share nothing but the edits they write.
- **The host says it draws the bulb and the list**, `CodeActions.Enabled`, off until it does, as `CodeOccurrences`
  has it. Formatting draws nothing, so any host that is handed a provider has it.
- **Every provider is asked at once and the answers are joined**, unlike the occurrences, where the first is taken:
  two services offer different actions for one place, and an app adds its own beside the language's. The order is
  the fixes first, then the preferred, then the kind, then as answered. The formatter is one: the first that
  answers, since two would undo each other.
- **⌘. always asks again, and the bulb lists what it stands for.** LSP tells a server which of the two asks, and a
  server answers less when nobody pressed a key. An answer to the caret alone may leave something out that the
  person asked for by hand.
- **The bulb leaves when the caret changes line, and stays while the same line is asked about again.** Dropped at every step
  it would blink along the line. An edit drops it and asks again after the pause, since a fix is what a person
  looks for right after typing.
- **The list is the completion's own**: its frame, its rows and where it stands, handed what to draw, and not a third
  list of the editor's. The keyboard stays in the code while it shows, and only the code surface can say to a screen
  reader which row the arrows are on, through its input's active descendant. The SDK's menu was the first plan: its
  keys live in a panel that takes the keyboard, which would close the list as the code loses it. A row that cannot run
  is dimmed, says why where an entry has its detail, and is announced all the same.
- **The light bulb's glyph is the editor's own**, not one of `Icons`: the page's core carries every one of those, and
  only a page with an editor draws a bulb.
- **The bulb never stands over the code.** It takes the line's indent when that has room for it, else the same place
  on the line above or under when nothing is written there, else past the line's end. Where none of these is in
  view there is no bulb, and ⌘. lists the same. The gutter is left to the problem's own marker, which is on the very lines
  that have a fix.
- **An action's edits may come when it is chosen.** `ResolveActionAsync` is asked only of an action with no edits and
  nothing to run, and answers the action itself by default, so a provider that has everything writes one method. A
  text that changed meanwhile drops it.
- **The app's part of an action is `Run`, after the edits are written.** It does not run when they were refused.
- **The rename's way of writing edits becomes the controller's**, one method for the two: the editor's own first,
  overlapping ones refused whole, then the others to the app in one call.
- **A formatting is narrowed to the lines that change before it is written.** Most formatters answer the whole text,
  and one edit over the whole text has no caret to keep: it would go to the end. The diff engine finds the lines
  that differ, and within each the columns that do, passing over the blanks, which are most of what a formatter moves.
  The caret is carried through those. An answer already in small edits is written as it came.
- **The caret's line keeps its place in the view** after a formatting, by the scroll the controller already asks for.
- **A formatter that says nothing is silent.** Null is "not my language" and an empty answer is "already so". Neither
  is a problem to tell a person about, and `Format()` answers whether something was asked.
- **A formatting leaves folded what is folded.** Any other edit that reaches a hidden line shows it, so a person sees
  what changed. A formatting changes how the lines are written and not what they say, and it reaches most of them: it
  opened every fold in the document. The regions are carried by the text of their first and last lines, before the
  write, because one past the size written edit by edit is written as a single edit over all of it.
- **⇧⌥F in both conventions.** VS Code's other choice, Ctrl+Shift+I, opens a browser's developer tools. A Mac hands over
  the letter ⌥ makes of the key, an Ï on a US keyboard, and not the F, so the Mac's keymap names that one too, as it
  does for the folding chords, until #2629 reads the key itself.
- **A question by hand is dropped by what the person does next**, as the list it would open is closed by it. A list that
  came late opened over a completion and took its arrows.
- **A disabled pressable that may not take the keyboard is no disabled button in the page.** Measured in Chromium: a
  press on a disabled button sends no `mousedown`, not even to what is around it, and the code loses the keyboard. It says
  `aria-disabled` instead, so the press is cancelled as an enabled one's is. This holds for every such pressable, an
  item of a menu included.

## Risks / Trade-offs

- Asking every provider each time the caret rests costs a language service work. → After 250 ms, never in a
  read-only editor, and the question that was out is cancelled.
- Comparing two long texts costs time on the page's one thread. → Measured: 50,000 lines answered whole, all of them
  changed, take under 300 ms in the browser's twin, from the answer to the text and the caret in place, and under
  200 ms in .NET.
- An action that ignores the edits in other documents leaves half a change. → `OnEditRequested` carries them all in
  one call, as it does for a rename, and the wiki says so beside the provider.
