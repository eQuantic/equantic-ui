- **2026-12-24 · The code editor's go-to opens only where its field is drawn**
  ([#2640](https://github.com/eQuantic/equantic-ui/issues/2640)): in a `CodeDiff`, in a cell being edited and in a
  sheet's name box, ⌃G and ⇧⌘O opened a field nobody drew, and everything typed after it went there until Escape. A host
  now says it draws one (`CodeGoTo.HasField`, as the find bar's `HasBar`), and with none the chords go on to the app,
  several definitions take the caret to the first it is not on, with F4 walking the others, and a search that found
  nothing holds no Escape. Proposed and archived through OpenSpec (`openspec/specs/code-navigation`).
