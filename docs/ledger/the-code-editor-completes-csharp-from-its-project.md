- **2026-12-24 · The code editor completes C# from its project** ([#2933](https://github.com/eQuantic/equantic-ui/issues/2933),
  the first part of [#604](https://github.com/eQuantic/equantic-ui/issues/604)): `eQuantic.UI.Code.CSharp`, a package an app
  opts into, puts Roslyn behind the editor's completion. A `CSharpProject` holds the files, and each `CSharpFile` is the
  provider an editor is handed, so the text comes with the question and nothing is kept up to date by hand. It runs in the
  process of a desktop app, over what Roslyn makes public. Three things its documentation does not say were found by asking
  it: a letter that is not a word's first is answered with nothing when it is given as the trigger, nine entries in ten of a
  word's list are types whose `using` an entry cannot write yet, and a lambda's parameter must close the list to the
  characters that accept. An override is a whole method, and what it writes is known only once it is selected, so an entry can
  say `WrittenOnceResolved` and the editor writes it when its provider answers. A space opens lists too, and it is also where a
  line is broken, so Enter after one ends the line until a word is typed, for every provider. Typing this repository's own files
  key by key found what a list does to somebody who never looks at it: `if` and a space wrote `IFormatProvider`, a discard became
  a field, and `Socket` became the first type it begins. So a word typed whole ranks first, and a character takes an entry only
  where the word is short for it. A published app answers as one that runs from its build with nothing declared: the package keeps
  Roslyn whole when the app is trimmed, and publishes the .NET it completes from in a folder beside it, which a single file
  and a trimmed framework do not have. A page that names the service is refused (EQ2010). Proposed and archived through OpenSpec
  (`openspec/specs/code-csharp`).
