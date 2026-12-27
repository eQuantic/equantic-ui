## Prior art

- **Flutter**, **Blazor** and **MAUI** have nothing of the kind: their text fields take styled runs an app computes,
  and none knows a language service. There is no shape of theirs to follow.
- **VS Code** is the model, as in every slice of the editor. It draws the grammar's tokens first and lays the
  semantic ones over them, the theme deciding the colour of each kind. It asks 300 ms after an edit at the least, and
  waits longer for a slow service. An answer about a text edited meanwhile is moved through those edits. A service
  that fails leaves the colours as they are, and one that answers null clears them. Only the ideas are here.
- **The Language Server Protocol** answers a document's tokens as a flat list of numbers, each relative to the one
  before, with a legend of kinds and modifiers, whole or as a difference from the last answer, or for a range.
- **Roslyn** classifies a document into spans with a name for each kind, several over one place where a name is static
  too.
- What differs: a token here is a range and a kind, of the kinds the theme already colours. The numbers and the legend
  are how a protocol saves bytes on a wire, and a provider written in C# has no wire.

## Context

The highlighter colours a line at a time from a grammar, incrementally, and everything that draws code asks it for a
line's tokens. The controller tells its sessions of every edit, each as one `CodeEdit`, and `CodeShift` says where a
place goes. The other services are sessions on the controller, whose question to their providers is one type since this
change's branch: `ProviderQuestion`.

## Goals / Non-Goals

**Goals:**

- A provider over a language server or over Roslyn maps its kinds and nothing else.
- No flicker: a colour that was right stays, and moves with its text, until a better answer.
- A keystroke in a long file costs what one line costs.

**Non-Goals:**

- Asking for the lines in view alone, and answers that say only what changed. Both save work on a wire, and the first
  has to be asked again at every scroll. The interface can gain either beside what it has.
- The modifiers of a token: static, deprecated, read only. They are a style over the colour, and no theme has one.
- Colouring a language no grammar here knows. It works, since a plain line takes the service's colours as any other,
  and nothing is built for it.

## Decisions

- **The colours are laid in the highlighter**, over the grammar's tokens of the line it was asked for. Everything that
  draws the document has them with no call of its own, and the grammar's cache is not touched.
- **The completion asks the grammar alone** what the caret is in. A service's token over a comment or a string is a
  colour, and says nothing of where completion opens.
- **One service's answer is taken, the first that gives one.** A name has one colour, and joining two answers would
  let the order of arrival decide it. Null passes to the next, and an empty answer is an answer.
- **They are asked when a document opens and 300 ms after an edit, and a key does not start the wait again.** A
  person who types without a stop would otherwise never be answered. VS Code does the same.
- **What was answered stays until the next answer, and is carried through every edit.** The same edits are kept while
  a question is out, so an answer about an older text is moved through them and shown, and the text is asked about
  again. Dropping it, as the other sessions drop a late answer, would leave a slow service with nothing to show for
  as long as somebody types.
- **What could be part of a name grows the name it is typed at**, in the middle or at either end. That is a name being
  typed, and it keeps its colour. Anything else typed in it cuts it in two, and what is typed beside it has no colour of
  the service's until the next answer. An operator, a bracket, a string and a comment are no names, so nothing typed
  beside one grows it, and a word typed inside a string or a comment does.
- **The tokens are kept by line.** An edit rewrites the lines it touched, and the lines under it move with the list.
  Kept as one list of the document's places, every key would move every token after it.
- **Of two tokens over one place, the one that starts first is drawn**, and the other is left out. Roslyn answers a
  static method twice, the second time as "static symbol". A provider that wants another order answers one.
- **`Plain` is an answer.** It draws a name in the text's own colour where the grammar guessed a type, which leaving
  the name out cannot say.
- **A provider that throws keeps the colours**, is reported through `Failed`, and the next one is asked. When every
  provider says null, nobody knows the document, and the grammar has it back.
- **A parameter is a kind of its own**, `CodeTokenKind.Parameter`, at the end of the enum. It is what a service tells
  best and a grammar never does. A local variable is `Plain`: coloured as well, every name would
  be, and none would stand out.
- **A theme's palette gives the parameter its colour**: the text over the primary colour's subtle ground, which every
  theme has and no kind had taken. `CodeInk` holds the palette's answers apart from the interface, since C# lets no
  implementation call the default it replaces.
- **Photon's function and parameter have hues of their own.** Its tertiary colour is its info colour, which is a
  type's, so a function and a type were one colour and the point of this change was not to be seen. Both hold 4.5:1
  on the code's surface, in light and dark, at either contrast.

## Risks / Trade-offs

- A service answers the whole document for one character typed. → At most once in 300 ms, never two at a time, and
  the interface can gain a range later.
- A name typed over a coloured one keeps the old colour until the answer. → That is what being right most of the time
  costs, and VS Code shows the same.
- An answer of a file's every name is laid out on the page's one thread. → Measured: 50,000 lines of three tokens each,
  500 keys and a paste of 10,000 lines take under 5 seconds together in .NET, the grammar's colouring included.
