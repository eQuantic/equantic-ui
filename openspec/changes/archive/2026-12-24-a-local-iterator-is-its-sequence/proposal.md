# A body that yields answers its sequence, whatever declares it

## Why

A local function that is an iterator built, and the module it was written into did not load: the arrow it became held a
`yield`, a SyntaxError in JavaScript, so the page was dead from the start and the build said nothing (#2884). An operator
that yields was the same, a class's and a record's.

Each emitter told the lowering whether the body it handed over was an iterator's. A method and an accessor asked the
body. The operators passed `false`, and the local function called the block's conversion without asking anything.

## What Changes

- One place lowers a function's block, and the block itself says whether it yields: a method, an accessor, an operator and
  a local function go through it. One that yields fills a buffer and returns it, and one that never ends is refused with
  EQ2005.
- A function inside another has a buffer of its own, and the outer one goes on filling its own after it.
- The buffer is named `$seq$`, which is no name of C#'s, nor one eqc makes of those: `_seq` met a variable of that name, a
  parameter the body never reads, which crosses with an underscore in front, and an indexer's or an extension's own.
- A `yield` in a body no caller lowered as an iterator's fails the build with EQ1004, so the next one cannot be silent.

## Impact

- Affected specs: `transpiler-statements`.
- Affected code: `FunctionBody` (new), `MethodLowering`, `LocalFunctionStatementStrategy`, `TypeScriptEmitter`,
  `RecordTypeEmitter`.
- `CSharpToJsConverter.SetIteratorBuffer` goes. It is the compiler's own surface, which no app compiles against.
- What stays as a method's always was: the body runs when the function is called, to its end, and the sequence it answers is
  that one array. The wiki's Supported Features says so.
- An async iterator stays as it is, a promise of an array its loop refuses: #2889.
