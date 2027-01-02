- **2026-12-31 · On a phone a finger selects, copies and pastes the text of a field**: a User Story under #195
  ([#3432](https://github.com/eQuantic/equantic-ui/issues/3432)). Photon draws its fields, so nothing of the platform's text view was there to
  answer a finger, and only the chords of an attached keyboard pasted. A finger held on a field takes the word under it, two quick touches take it
  too and three the whole text, the ends and the caret are dragged, and the platform's own menu opens over the selection:
  `UIEditMenuInteraction` on iOS, whose paste asks the person nothing, and a floating `ActionMode` on Android. Which command goes with which field is
  said once, by the host. Beside it, a finger that scrolls a page from a field of one line no longer opens the keyboard, a line longer than its
  field stands still while the caret moves inside it and a press on it finds the character drawn there, an obscured field tells nobody
  where its words end, a field that is only read opens no keyboard, and what iOS writes in an app is in the language of the phone.
