## Prior art

- **Flutter**, web: [`accessibility.dart`](https://github.com/flutter/flutter/blob/3.41.0/engine/src/flutter/lib/web_ui/lib/src/engine/semantics/accessibility.dart).
  `AccessibilityAnnouncements` keeps two `aria-live` elements in the page from the start, one polite and one assertive,
  writes a message into one of them and empties it 300 milliseconds later, a time its comment says was found by trial. The
  elements exist before their first message, because a reader only follows a region it already knows. It costs an app
  nothing: `SemanticsService.sendAnnouncement` is one call. On the phones the same call is the platform's announcement.
- **.NET MAUI**: [`SemanticScreenReader`](https://github.com/dotnet/maui/tree/main/src/Essentials/src/SemanticScreenReader).
  `Announce(text)` raises the platform's announcement event on Android and a UI Automation notification on Windows. The
  words are an event and are on no element.
- **Blazor** has no announcer. Its QuickGrid writes `aria-live` on the paginator's own text.

The three agree that an announcement is an event, not content. This change keeps what the SDK already does better: an app
calls nothing, since the sheet's model says what moved.

## What was measured

The dashboard sample's `/sheet`, moved in with the system's own keys, on GitHub's runners. NVDA 2026.3.3 on Windows, with
Chrome and with Firefox:

| Shape | What NVDA says after a move |
|---|---|
| the status as it was, keeping its words | every move and every range |
| the field itself live (`aria-live` on the textarea), no status | nothing in Firefox, only "Spreadsheet" in Chrome |
| neither | an arrow's cell, read from the field's line, and nothing for a growing range |
| a status emptied after 500 ms | the same words as the first row, key by key, in both browsers |

So a live field is not an answer on the web, and a region that empties loses nothing. The same run on the sample built
with the change, beside a second region that kept its words, said the same moves key by key.

VoiceOver on macOS 15.8.3, with Safari 27.2, says the same for every key with the change and before it: "A2, Entry 1" for
the first ↓, "B3, 14.02" for →, "B4, 21.03" as Enter closes an entry, "B4:B5, 2 rows by 1 column" for a range that grows. The
status is empty 1.2 seconds after each key with the change, and holds the last move before it.

VoiceOver with Chrome 159 was heard on pages whose status ends its words with a mark, which tells them from the field's. With
the change and before it the status says every move and the growing range: "A3, Entry 2 from status", "B3, 14.02 from status",
"B4:B5, 2 rows by 1 column from status". With the change it says the cell as Enter closes an entry too, and is empty 1.2
seconds after each key. The page without the change and without the mark was lost: VoiceOver was still reading it when the
keys began, and they moved its own cursor.

Two things it showed are issues of their own: both readers take ↓ and ↑ from the field too, so they are said twice (#2842), and
the region of a keyboard's carry, made as it speaks, loses its first words (#2841).

## Decisions

- **The status stays inside the sheet's surface.** Flutter's hosts stand at the page's root and are carried into a modal
  dialog while they speak, since a reader ignores what is outside one. A region inside the surface is inside the dialog
  already. It is drawn by both producers, empty, so it is in the page before its first words.
- **The status stands right after the grid, before the entry's caret.** The browser matches children by position, so a
  status after the caret traded elements with it each time an entry opened or closed, and the words said as one closed went
  to a region that had only just become live.
- **Half a second**, the time measured, rather than Flutter's 300 milliseconds, which was not.
- **A move is said when what the grid says differs from what the sheet at that position said last**, remembered by position
  as Photon's announcer does. The first drawing says nothing.
- **The field stays live on Photon.** The shells speak a change through the platform's announcement, and Android needs the
  node it comes from to be a live region (#1081). The reader meets the words in one place there already.
- **The field comes first.** The door is out of sight and under the grid (`z-index: -1`), so its place in the markup moves
  nothing on the screen, and carets that come and go after it no longer change its index.
