# A chord with Option names the key

## Why

On a Mac a chord with Option and a letter never answers, on the web or on Photon (#2629). Option changes the character
the key types, and the press is compared by that character: ⌥⌘C types `ç` on a US keyboard and `©` on a Portuguese one,
and neither is the C the chord names. The code editor's keymap wrote its two bracket chords twice, by the key and by the
quotation mark the US layout types with ⌥, which answers one layout.

Reading Photon's side of it found the same gap with Control: for ⌃G a Mac event's `characters` is the control character
U+0007, so the editor's ⌃G, ⌃J and ⌃- never answered in a Mac window. A browser names the letter there.

Naming a press by its key ALONE is no answer either. Option is also how a layout reaches a character: `[` is ⌥5 on a
German Mac, where ⌥⌘5 folds today. So a press has two names, and a chord answers to either.

## Prior art

- **Flutter**'s web engine (`web_locale_keymap/locale_keymap.dart`) names the logical key from a table of `code` and `key`,
  and its entries say where to answer `keyCode` instead. On macOS and iOS its embedder
  (`FlutterEmbedderKeyResponder.mm`) reads `charactersIgnoringModifiers`, and keeps that one name. The table it builds of a
  Mac's layout (`FlutterKeyboardManager.mm`) makes sure every letter and digit is on some key, by the US keyboard's place
  where the layout types none, and names punctuation by the layout alone.
- **Blazor** hands a page the DOM's `KeyboardEvent` as it is, `key` and `code` both, and leaves the question to the page.
- **.NET MAUI** hands a menu's `KeyboardAccelerator` to UIKit as a `UIKeyCommand` (`KeyboardAcceleratorExtensions.cs`), so
  the system compares the press.
- **CodeMirror** (`view/src/keymap.ts`) asks for the typed character first and then for the key `keyCode` stands for, never
  for AltGr on Windows, and never for Option alone, which types text.

What we do is CodeMirror's order on both targets, with the platform's own answer where there is one: AppKit and UIKit say
what the key types with no modifier, and only the browser has to be read through `keyCode`. The three engines take that
number from the layout for a letter, which `code` does not: it calls the A of an AZERTY keyboard Q.

For punctuation the number says too little. Chromium and WebKit give two characters one number (`<` has the comma's) and
number by its place a key they do not know, so a German Ü is `[` and ß is `-`, and Firefox has three numbers of its own. So
the web names a punctuation key by what Option typed: a US keyboard's ⌥[ types “ and no German key does at that place. On
another layout such a chord does not answer on the web, where Photon answers it, which is better than answering for another
key. One pair stays: Option types æ on a German or a Swedish Ä and on the US apostrophe, at the same place, so ⌥⌘' answers
on that Ä. Digits and letters follow Flutter on both targets.

## What Changes

- A press carries the character it types and, where Option changed it, the key it stands on. `Shortcut` and the code
  editor's keymap ask for the first and then for the second.
- The web reads the key on an Apple keyboard alone, and never for Option alone while a field takes the text.
- A Mac window names a press with ⌃ by its letter.
- The editor's keymap drops the second spelling of its two bracket chords.
- `ICodeSurfaceModel.HandleKey`, `CodeEditorController.HandleKey`, `CodeKeymap.Handle` and `PhotonHost.KeyDown` take the
  key as a last, optional argument.

## Impact

- Specs: `keyboard-shortcuts`, `code-keymap`, `code-folding`.
- Code: the runtime's `dom/keyboard.ts`, `dom/shortcuts.ts` and its text door, `PhotonHost`, the macOS and iOS shells,
  `eQuantic.UI.Code`, and the two sheet fields that share the interface.
- An app writes nothing new: a chord it already declares starts to answer.
