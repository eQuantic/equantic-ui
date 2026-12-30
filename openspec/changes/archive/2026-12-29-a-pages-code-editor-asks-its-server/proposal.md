# A page's code editor asks its server

Closes #2937, a sub-issue of #604 (`eQuantic.UI.Code.CSharp`: Roslyn behind every contract of the code editor).

## Why

A desktop app hands a `CSharpFile` to its editor and gets the lists, the notes and the places of a real project. In a page the
editor runs in the browser and Roslyn cannot, so a page has the language's keywords and the words of the document.

An app can carry the questions itself, with a provider of its own over a server action. It then writes what every such app writes
again: the text sent once and its edits after, a list cut to what a word can use, an entry found again when it is resolved, what
the server keeps for each editor and for how long, and who may ask.

## What changes

- **On the server**, an app names what it serves, says who may ask, and hands an object that answers:

  ```csharp
  var project = new CSharpProject(new CSharpProjectSettings { Usings = ["MyApp.Shapes"] });

  builder.Services.AddUI(ui => ui
      .ScanAssembly(typeof(Program).Assembly)
      .UseCodeServer(code => code
          .Serve("pad", editor => project.Fork().File("Program.cs"), rule => rule.RequireAuthorization())));
  ```

- **In the page**, a component takes the server in its constructor and hands what it opens to its editor:

  ```csharp
  private readonly IServedCode _csharp;
  public ScriptPage(ICodeServer server) => _csharp = server.Open("pad");

  new CodeEditor(text, "csharp") { Completions = [_csharp], HoverProviders = [_csharp], SignatureProviders = [_csharp] }
  ```

  No endpoint, no JavaScript and no Roslyn is in what they write.
- The next key ends the question before it, in the browser and on the server.
- An edit sends the lines that changed. A server that does not hold the text any more says which text it does hold, and is sent
  the difference or the whole.
- A list is matched against the word where it is made, and the best of it crosses.
- `CSharpProject.Fork()`: a project that starts as another stands and shares its references, for each person who edits.
- What is served is not C# alone. The object is asked through the engine's contracts, so any provider an app has, of any language,
  is served the same way.

## Impact

- **`eQuantic.UI.Server`**: `UIOptions.UseCodeServer`, `CodeServerBuilder`, `CodeServerRule`, `CodeServerEditor`,
  `CodeServerOptions` (`Eq:CodeServer`). An app that does not call it maps no endpoint.
- **`eQuantic.UI.Code`**: `ICodeServer` and `IServedCode`, the contracts a page writes against, and the page's half behind them.
- **`eQuantic.UI.Code.CSharp`**: `CSharpProject.Fork()`.
- **The runtime**: the browser's line to the server, and the twins of the page's half, modules a page loads only when it asks for
  the capability. The core names that module, 73 bytes compressed, and holds none of it.
- **eqc**: a list in a record is declared with what its items cross as, as a class's already was. A twin with a list of an enum
  named the enum, which no module exports.
- The web realizer, the Photon shells, the SDKs and the templates do not change. On Photon the capability is absent, and an
  app hands its editor the `CSharpFile` itself.
- Developer surface: the section `Eq:CodeServer`.
- No break.
- Principles: the developer writes C# alone (§1), what the SDK can keep for them it keeps (the text, the entries, the limits), and
  a refusal is stated and never silent.

## Not in this change

- Problems, colours, hints, formatting and rename over the wire (#2935), and fixes (#2936): `CSharpFile` answers none of them
  yet. Each contract joins the same table when it does.
- Two people in one text. Each editor has its own.
