## Prior art

- **Flutter**, web: [`accessibility.dart`](https://github.com/flutter/flutter/blob/3.41.0/engine/src/flutter/lib/web_ui/lib/src/engine/semantics/accessibility.dart).
  Its two `aria-live` elements are in the page from the start, before any message. While a modal dialog is on screen it
  moves the element into the topmost one, writes the message there and moves the element back 300 milliseconds later, since
  a reader ignores what is outside the dialog. An app does nothing for it.
- **.NET MAUI**: [`SemanticScreenReader.Announce`](https://github.com/dotnet/maui/tree/main/src/Essentials/src/SemanticScreenReader)
  raises the platform's own announcement, which needs no element made in advance.
- **Blazor** has no announcer.

Flutter's element arrives in the dialog in the same turn as its words. That is the shape this issue is about, so this change
keeps the region of a dialog in the dialog, there before its first words.

## What was measured

One press of Enter for each step, on a page of its own:

| The region | NVDA 2026.3.3, Chrome and Firefox | VoiceOver on macOS 15.8.3, Chrome 159 |
|---|---|---|
| made as it speaks its first words | the first step silent | the first step silent |
| in the page before its first words | every step | every step |
| in the page, behind a dialog with `aria-modal` | every step | none |
| in that dialog, before its first words | every step | from the second step on: the first press met the button's own hint |

## Decisions

- **The region is made when an item takes the focus**, where the description that names the keys is written already. A page
  with no such item under the focus holds no region.
- **The region belongs to the page the item is read in**: the nearest modal dialog around it, or the body. It is asked for
  once, as the item is picked up, so an item the app builds anew at each step does not change where it is heard.
- **The region is not drawn by the dialog.** Both producers could draw one in every modal layer. VoiceOver counts what a
  dialog holds ("dialog with 2 items"), so every dialog would say one more thing than it has for the few that sort a list.
- **The reconciler keeps its children before what follows them.** It found the place of a new child by counting from the
  element's end, which holds only while every node of the element is its own. The node after the ones it still has to place
  is read once, before anything moves, and is the anchor of all three cases.
