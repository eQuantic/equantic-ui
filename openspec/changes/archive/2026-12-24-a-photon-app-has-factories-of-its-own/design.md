# Design

## Prior art

- **Flutter** has no such gap to close: since Dart 2 a constructor is called without `new`, so a widget of the app's own reads
  as the framework's, on every target, because it is the language that says so. That is the reading this surface exists to
  give C#, and it is worth nothing if a target lacks it.
- **Blazor** finds a component by the namespaces a file imports, whether it comes from the app or from a class library, and
  the Razor compiler is one for WebAssembly, the server and the WebView of a MAUI app. What an app has to write is an
  `@using` for each namespace.
- **.NET MAUI** writes trees in XAML, with an XML namespace declared for the app's own controls, or in C# with `new`.

What this does: one generator, in the assembly each SDK already ships to the compiler.

## Decisions

### The files are linked into both assemblies, and no package is added

The native SDK could reference `eQuantic.UI.Generators` beside its own. That package also writes what only a page served to
a browser needs, the values it hydrates and the content policy, and holds copies of the three analyzers both assemblies
already link, so every EQ3106 would have been reported twice. The two generators that serve any target move to `src/Shared`,
where those analyzers are. Two generators never answer for one type: an app builds with one of the two SDKs.

### The switch is read by the generator

`EqGenerateFactorySurface` was a condition on the reference to the analyzer. In the native SDK that would have taken the
app's entry point with it, and on the web it took hydration. The generator reads it as a compiler-visible property.

### What the compiler generates is on disk in a native build too

No transpiler reads a Photon app. The visual editor does: it compiles the project from its files, and without the surface's
own a screen that calls a factory of the app would not draw. A generated file its generator stops writing is removed by the
web SDK's own target, which matters here for the same reason.

### The web SDK's targets are copied, and compared

MSBuild has a way to share them, a file both SDKs import, and #1784's vector catalog already chose otherwise for the same pair:
each SDK stays whole in its own package, and a test holds the copies to each other element for element.

### The editor leaves interceptors out

An interceptor names the call it replaces by a checksum of the file the call is in. The editor compiles a buffer that has been
typed in since, and rewrites each construction to say where it came from, so the checksum never matches. Each interceptor
stands in for a call that means the same without it, which is .NET's own condition for writing one, so the file goes and the
app's call stays.

### No warning stops a native frame

The build passes the compiler what the project says, `AllowUnsafeBlocks` and `NoWarn` among it, and the editor has the
references alone. It could be handed those settings too, in a file each SDK would write. What they decide has been decided by
then: the project built. A frame is emitted at warning level 0, which leaves the compiler's errors and drops the one warning
that stops a compilation, an `[Experimental]` API's.

### A required member keeps its component out of the surface

A factory could take the member as a parameter of its own and set it in the initializer. It would then no longer mirror the
constructor, which is the one rule a reader of a call goes by, and which the hydration manifest reads a call by. The author has
the choice already: a constructor parameter, or `[SetsRequiredMembers]` on the constructor the factory mirrors.

### A component no factory can call is composed with `new`

A constructor that takes its caller's variable, by `ref` or `out`, or a pointer, has no factory either. The factory could take
the same modifier, and a node built from a variable it writes back to is no part of a tree: nobody has written one, and the
surface only has to leave it alone.

### What C# says of the generated file

The file names every component and every parameter's type whether the app uses them or not, so what C# says of one, that it is
obsolete or experimental, stopped an app that treats warnings as errors in a file nobody wrote. The marks of the component and of
its constructor are written on the factory: C# then says nothing inside it, and says it to the screen that calls it, which is
where `new` said it. Every other warning is off in the file, since nobody can act on it.

### A `params` collection is one the caller may leave out

A factory cannot keep the word `params`: the node's `key` follows it. Written as a plain array it had to be passed, and after a
parameter with a default it did not compile. Dropping the defaults before it would compile and take from the caller what the
constructor gives. It is optional and null instead, and the factory hands the constructor an empty one, so a call that leaves it
out means what it means with `new`. A collection on the stack (`params ReadOnlySpan<T>`) has no null, and its default is empty,
in the browser too, where a span is the array or the text it is over.

## Risks

- A native build writes a few more files under `obj/`. They are the compiler's own, and nothing packages them.
- A Photon app with a component named like one of the SDK's, a `Card` of its own, has two factories of that name in scope. A
  call that fits both is CS0121, and one that fits the app's better takes it. A web app has always met this, and the call names
  which it means as `UI.Card(…)`. The Upgrading page says so.
- A Photon app that already declares a type called `AppUI` in the namespace its components share would meet a second one, as a web
  app does.
