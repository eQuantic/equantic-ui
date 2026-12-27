## Prior art

- **Flutter** hands every platform the whole value of a field. On Android its `AccessibilityBridge` puts the value whole in
  the selection event, with the selection's two ends and the value's length, and never trims it. On Windows the document
  range of its text provider (Chromium's, which the engine carries) covers the node's whole text, and the visible ranges are
  the lines inside its frame. An offset means the same place before and after a move, so there is nothing to tell.
  What it costs: a very long value crosses between processes whole.
- **Android's own field** (`TextView`, read in the platform's sources for API 36) counts its selection and its length in the
  whole text, and hands a reader the first 100,000 code units of it (`TextUtils.trimToParcelableSize`). Past that place its
  events hold no text at the caret, and a reader says nothing there.
- **.NET MAUI** wraps those native fields and inherits both answers. **Blazor** writes a `textarea`, which the browser reads
  whole.
- **VS Code** draws its own text as this editor does, and hands a reader pages of lines that stand still while the caret moves
  inside one. A caret that leaves the page changes the text under the reader, which then reads the line again.
- **UI Automation's own documentation** says a provider should reflect changes of the text in the ranges a client holds, that
  the text-changed event follows a change of the text, and that the visible ranges are what the viewport shows.

What this does better: the whole text while a platform takes it, as Flutter does, and past Android's limit a page as VS Code
turns one, with the reader told where the caret is counted now, so a caret reads right at any place in any length of code.

## Decisions

- **The model says its whole text, and no shell says that the lines slid.** The issue allowed either. An offset in the
  document's lines (`TextReading` with a start) would have left each shell to translate every place it holds or is asked for:
  a client's spans on Windows, the reader's last place on Android. With one text there is one count. The node carries it only
  when the value is a part of it, so a field whose value is all there is costs and says what it did.
- **The value stays the lines around the caret.** It is what VoiceOver speaks when it lands on the field, on the Mac and on
  iOS, and what the tests of an app read. Thousands of lines read aloud at once help nobody.
- **`ReadWhole()` is a method, marked `[ServerOnly]`.** It joins the document, which a property would hide, and a page's field
  holds the lines alone, so the served runtime carries none of it.
- **One joined text is kept for each controller, and none for a document.** A document is immutable and the history holds
  many: a text kept in each would hold every version of a file twice. A move answers the one kept again. It is kept in a
  `[ServerOnly]` class beside the controller, whose own fields would cross to the browser for nothing.
- **Android's page is a pure function of the text and the caret.** Pages start half a limit apart, at a line, and the caret is
  an eighth of the limit or more from both ends of its page. So the page needs no memory that could disagree with the
  reader's, and the place the caret came from is on the page it moved to.
- **A page is 32,000 code units, and not the 100,000 Android's own field keeps to.** An event crosses to the system in the
  half of a process's binder buffer kept for calls nobody waits for, about 508 KB that every event on its way shares, and one
  that finds no room is dropped. The text before an edit goes in UTF-8 and the text after it in UTF-16, twice, since the caret
  that moved has an event of its own. That is up to seven bytes a code unit, so at 100,000 one character typed into a long
  Chinese text asked for 700 KB. At 32,000 two keystrokes fit together. A shorter page takes nothing from a reader, since the
  pages turn.
- **When the page turns, the caret's old place is told first, over a text with nothing at it.** TalkBack speaks what lies
  between the last place and this one out of the event's own text. It is silent when the text does not reach, and remembers
  the place all the same. One event of that kind moves its count to the new page, and the real move is read as any other.
- **What a fold hides stays in the text, and a move over it leaves it out.** A fold is no edit: a text without its lines
  would change each time one opened or closed, and a reader would be told that a method was deleted. So the text holds every
  line, and the model says which spans of it no row draws. A caret steps over them, and TalkBack would speak them all, since
  they lie between its two places. The move goes as the page's turn does: the reader is told the caret stood as far from
  where it is now as what is drawn between the two is long, and reads the move out of a text that holds just that there. VS
  Code hands its reader a page of the lines its view draws, so what a fold hides is not in it, and the page is other text
  after each fold.
- **An edit is found over the whole text** (`FieldEdits.Between`), so the guess about where one ends goes, with its flag.
- **Android is told of the field typed into, and of one that shows what is typed.** Android's own field sends these events
  only while it is focused. A sheet shows why: moving to another cell gives its surface another announcement and its formula
  bar another text, and neither is an edit. A field that does not hold the keyboard is told of only when its caret moved with
  the edit and stands where it ends, which is the formula bar while a cell is typed into. Of any other edit there, another
  file opened in an editor say, the reader is told where the caret is counted now, over a text with nothing at it, or the
  next arrow would read from the old place.
- **A control nobody types into says its name, and its value as its state.** Flutter draws the same line: a text field has
  its value as the text and its label as the hint, and any other node has the value, the label and the hint joined in its
  content description. Android 11 added a state for what a control holds, and a reader says it apart from the name, so it goes
  there, and only an older Android has the two joined. A slider with a field's text and hint would have left its name where a
  reader may look only in a field.
- **Windows' value is the whole text too.** The value and the document of one element said two things otherwise, and each move
  raised a value change. Microsoft's guidance keeps the value pattern for single-line fields. The formula bar and the name box
  are code fields of one line, so the pattern stays on the role.
- **Characters are found from the line's start.** Narrator's move by character walked the text from its beginning, which in a
  document of any length is a walk of the document for each key.

## Fences

- A span held across an EDIT keeps its offsets, as it did: text inserted before it moves what it covers. The tree learns of an
  edit after the frame, and following it is a matter of its own.
- The visible range is the lines around the caret, and not the lines the scroll shows, which the node does not know.
