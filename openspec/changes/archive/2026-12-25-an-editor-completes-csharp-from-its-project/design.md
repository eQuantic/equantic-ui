## Context

`ICodeCompletionProvider` asks for a document, a position and what triggered the question, and is handed a cancellation. The
session around it (`CodeCompletion`) asks once a word, filters locally, resolves the entry selected, and drops an answer whose
word was left. What is missing is an answer for C#.

## Prior art

- **Flutter** has no code editor. Its own playground, DartPad, runs the Dart analysis server in a web worker beside the page and
  speaks the Language Server Protocol to it. A Dart analyzer compiles to JavaScript. Roslyn does not without WebAssembly, which
  this SDK does not ship, so the service runs where .NET does.
- **.NET MAUI** and **Blazor** have none either.
- **OmniSharp** holds a workspace loaded from the project's files and answers over a protocol. It reads `CompletionService`, and
  asks for an entry's change when it is accepted.
- **VS Code's C# extension** runs Roslyn's own language server out of process, a hop between each key and its answer.
- **RoslynPad** runs in the editor's process, over internal services it reaches by other means than their public surface.

Here the service is in process and reads only what Roslyn 5.9 makes public. `CompletionService` is.

## What was measured

A project of 109 files and 1 MB, the open file being `CodeEditor.cs`, Release, on a Mac with other builds running:

| | First | p50 | p95 |
|---|---|---|---|
| Compose the services | 240 ms | | |
| Bind the project | 160 ms | | |
| Complete a word | 266 ms | 41 ms | 58 ms |
| Complete after a dot | 165 ms | 22 ms | 32 ms |
| Resolve an entry | | 3 to 29 ms | 6 to 36 ms |

That was Roslyn alone, before the package. Over the package, 108 files of the same project typed key by key with other builds
running (a load of 75 to 90 on 14 cores): a word 57 ms (p95 121), after a dot 50 ms (p95 74 to 182), an entry resolved 10 ms. The first list, asked at
once and with the services and the project still to be made, took 1.9 to 3.6 s, which is why naming a file starts that work.

And what its answers look like (`Microsoft.CodeAnalysis.CSharp.Features` 5.9.0, .NET 10):

- With the character typed as the trigger, it answers for the FIRST letter of a word and not for the second. `Su` typed after a
  dot answers nothing, and the same place asked without a character answers.
- 3,220 of the 3,615 entries at a word are types whose namespace is not imported. Their change adds a `using` at the top.
- An `override` replaces the keyword before the word with a whole method and puts the caret in its body. An element of a
  documentation comment puts it between its tags. `await` after a dot goes before what the dot follows.
- Where a new name may be declared (a lambda's parameter) the answer has a `SuggestionModeItem`: nothing in the list may be
  taken by a character typed on.
- The assemblies a process runs on have no documentation beside them. The reference pack of the same version does, when the
  .NET SDK is installed.

## Decisions

**A project, and a file of it that is the provider.** The contract hands a document and no name, so the name is in the object
asked. One type per contract and file would be thirteen objects by the end of #604; a `CSharpFile` answers every contract it
can, and an app hands the same object to each parameter of the editor.

**The text arrives with the question.** The provider is handed the whole `CodeDocument`, whose lines are shared with the one it
was handed before. The lines that differ are found from both ends, and Roslyn is given that change alone, so it parses what
changed. An app that edits two files of a project in two editors sets the other one's `Document` when it changes, and forgets
nothing by not asking.

**An immutable solution behind one lock, and no workspace.** Every question takes the solution as it stands and works on it
outside the lock. Two questions at once never wait for each other.

**The work leaves the thread that asked.** A question runs on the pool from its first line. The editor's thread pays for the
call and for the answer's arrival.

**The start is paid before it is asked for.** Making a project starts composing Roslyn's services, once a process, and naming a
file starts binding the project. A question that comes first waits for the same work and never repeats it. There is no method to
call and nothing to await.

**References default to the .NET the app runs on**, from the reference pack beside it when there is one, for its documentation,
from the pack beside a published app, and from the runtime's own assemblies otherwise. An app that edits a project of its own hands the paths its build resolved.

**The symbols of the framework come with its references.** `NET10_0` and the `_OR_GREATER`s are what the .NET SDK adds to a
project's own, so they are read from the version of the `System.Runtime` it references, and `DefineConstants` stays what a csproj
says.

**The settings speak a csproj's words**: `AssemblyName`, `References`, `Usings`, `LangVersion`, `Nullable`, `AllowUnsafeBlocks`,
`DefineConstants`. A developer has written each of them.

**An entry that writes more than its name is a snippet**, once resolved. The change's text becomes the snippet, its caret `$0`.
Roslyn indents each line of it for the file, and a snippet indents its lines by the line it goes on, so that indentation comes
off first. It counts four spaces a level from the margin whatever the file uses, and its `UseTabs` option changes nothing here,
so each line is read as how deep it is under the first, and a level is written as the editor's own step.

**An entry accepted before its change arrives waits for it.** Making the change of every entry when the list opens costs a method
for each member a class can override, a hundred and more, so it is made for the one selected. Enter can come first. An item says
so (`WrittenOnceResolved`), and the session holds the acceptance until the answer lands, or until the person does anything else.
The Language Server Protocol has a resolve say the documentation and the detail, and more only where the client says it can wait
for it, and OmniSharp asks for the change when the entry is accepted. Here both meet: it is asked for when the entry is selected,
and accepting waits for what is left. What there is to write before it is a name that is no code, so the wait has no limit, and
Escape ends it. The edit comes after the key returned, so the session raises `AcceptedLate`, as a paste
from the web's clipboard does.

**A method is written without the `using` its types need.** The change of an override is known only once it is selected, too late
to leave it out of the list. The part on the caret's line is what a person asked for, and the import is #2947's.

**A few entries are asked their change at once**: `await`, the conversions and operators after a dot, and what a string holds.
Whether the first three can be written here is whether they are offered. `await` where it was typed is the keyword alone in any
method that is not `async`, on one line too, since the method is for a person to change. A `+` is an operator and a sign, two entries
of one label, told apart by what they write.

**What is inside a string writes the string's text.** Roslyn answers there with the parts of a regular expression and of a date's
format, whose labels read as documentation: `\A`, `(?<  name  >  subexpression  )`. What they write is in their change, with the
string's own escapes and the caret inside a group, and it costs nothing to read, 62 entries in under 3 ms. They carry no tag, since
they name nothing, which is what tells them from a type that is not imported: both have words beside the name.

**The characters that accept an entry are Roslyn's**, and none in a list where a new name may be declared. Visual Studio selects
an entry softly where nothing says it is the one meant, and a character does not take it. The editor had no such rule, so the
second dot of `a[s..]` took the first member of `s`. Code typed key by key, from this repository's own files, showed the rest: a
filter that finds characters anywhere nearly always has an entry to select, so `_` before a space became a field, `customer.`
became `ICustomFormatter.`, and a parameter `u` became `uint`. The rule goes in the editor's session, for every provider: a
character takes the entry somebody asked for, or the one the word is short for, which it begins, part by part, in its case where it
has a capital. Enter and Tab still take whatever is selected. An entry that writes more than a name takes no character: it would go
where the caret was left inside it.

**A word typed whole is the word.** The filter scored the capitals of a longer name above a word's own letters, so `if` selected
`IFormatProvider` and `readonly` selected `ReadOnlyMemory`, and the space after them wrote it. A whole word now scores one above
the most a longer one can.

**A type nobody imported still ends a word.** It is not offered (#2947), and the name typed can begin one that is: `Socket` is
short for `SocketsHttpHandler`. 27 of a word's 544 entries begin with the name of a type that is not imported, and no character
takes them unless the place expects one. Of the 2,975 names not imported, a dot typed after them still rewrites two, whose parts
are the start of another's: `TypeReference` becomes `TypedReference`, and `IFormatter` becomes `ICustomFormatter`.

**A tuple is made with parentheses.** Where one is expected Roslyn preselects its type after `new`, `(int, string)`, which C#
refuses there, so the `(` typed next wrote code that does not compile. The type is left out, and the space that would have opened a
list on it opens none.

**A bracket and a brace after `new` begin something else.** Roslyn has the type expected taken by both, and leaves the brace out
for `object` alone, whose `new {` is an anonymous object. The same holds beside it: `new [] { 1, 2 }` handed to an `object` became
an array of objects, and `Aggregate(new { Sum = 0 }, …)` became the `Func` of the first overload. So neither takes a type
expected. The parenthesis does, as in Visual Studio, since `new (1)` and `new Line(1)` are one object.

**What is written ends its lines as the editor does.** Roslyn writes a member with the system's own line ends, two characters on
Windows, and an editor's document has one kind. A project carries a global analyzer config that says `end_of_line = lf`. The
option of the workspace that names the line end changed nothing here, and neither did a section of an `.editorconfig`.

An entry Roslyn prefers softly takes no character either. Its documentation gives the case, a list that comes up on a space and must
not get in the way of the next one, and a date's format is another: the list opens on `G`, and `%d` typed over it is `%d`.

**An argument opens a list only on what it expects.** Roslyn answers over 500 entries after any `(` or `[`, and after the space that
follows one or a comma. The editor's Enter takes the entry selected, and a call written over several lines breaks there, so a list
opens when an entry is preselected: the enum a parameter is of.

**Enter after a space ends the line.** The members of an initializer do open after `{ ` and `, `, none of them expected, and it is
where an initializer is broken over lines too. So the rule is the session's, for every provider: a space is typed for the layout as
much as for the list it opens, and until a word is typed Enter takes only what the provider preselected or somebody moved to. Tab
takes the entry at once. A dot is typed for its list, so Enter after one stays as it was.

**A word begun before a character's answer is asked about when the answer is empty.** The service asks at every space, and most
have nothing after them. A letter typed while the question was out found a session open and asked nothing, so a word typed at speed
had no list until its second letter.

**A published app answers as one that runs from its build.** Two things go missing when an app is published, and neither is an
error of the build. A trimmer takes the services Roslyn finds by reflection, and the list never opens. The framework the project
references is the machine's, and on a machine with no SDK it has no documentation, in a trimmed app it has the members the app
itself uses, and in a single file it is not there. So the package's `buildTransitive` targets keep Roslyn and System.Composition
whole (`TrimmerRootAssembly`), and publish the reference pack the app compiled against in a folder beside it, which is where the
default references look first. Android and Apple's own frameworks are left out: their SDKs build the app from the same list and
would pack a second `System.Runtime.dll`. The app declares nothing. Measured on a console app that asks four questions: trimmed it is 50 MB
and answers, and trimmed without the roots it fails at the first one. The pack is 37 MB, 5 MB compressed. What a developer still
sees is the build naming Roslyn's assemblies in IL2104.

**An app that carries its .NET** runs from its build on a copy of the runtime, in the folder of its own assemblies and with no path
to an SDK. So a build with `SelfContained` has the same folder of references, and where the targets were not there to write it the
runtime's assemblies are told from the app's by the list of what the app is made of, `App.deps.json`, which names the runtime's
pack. A single file that extracts itself runs from the folder it extracted to, and the references are looked for beside its
executable too.

The folder is `csharp-references`, and not the package's name: inside a Mac app `codesign` takes a folder with a dot in its name
for a bundle, and refuses the whole app (#2965).

**Ahead of time is not promised.** With Roslyn whole, Apple's linker refused the native compiler's object in three publishes of
the same console app, and took it in an earlier one. The cause is not known, and Linux and Windows were not tried: #2966.

**A page is refused.** The types are `[ServerOnly]`, so a page that names one hears it from eqc.

**The budget is counted in work, not in milliseconds.** A test edits one line of one file in a project of many and holds what
the next question does: every other file's tree and the references' symbols are the same instances, the edited file is parsed as
a change, and what is allocated stays under a ceiling, with a floor beside it so the count cannot be of nothing. The times above
stay in the bench.

### What was not chosen

- **Opening a csproj** (`MSBuildWorkspace`). It needs the .NET SDK on the machine of whoever runs the app, and starts a build
  host. An app that has one hands over what its build resolved.
- **A list capped or filtered here.** The session filters locally, and 400 entries cost it nothing. A page's answer will need it,
  and that is #2937's to decide.
- **The types that need a `using`, inserted without it.** The code would not compile, and nothing on the screen would say why.
  Writing both is #2947.

## Risks

- Two versions of Roslyn in one process, when an app references another. NuGet settles on one, and the package asks for 5.9.0 or
  later.
