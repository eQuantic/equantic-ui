# Design

## What the runtime has is said by the type, and the manifest checks it

The issue asks for a predicate over the runtime's manifest (`runtime.modules.json`). eqc has the manifest when the SDK
builds an app, and nowhere else: the playground compiles a page in the browser without one, and so do the compiler's own
tests. A refusal that depended on it would be told in one and not in the others, for the same page. The import writer
already reads it, and refuses a type the manifest lacks (EQ0003) once the module names it.

What the refusals ask is therefore what the import writer asks first, `IsRuntimeProvided`: whether the type's assembly
is one the runtime carries, or the type says the runtime provides it. The manifest is the oracle of the test instead,
which compiles a page that names each public class of each contract assembly and compares the compiler's answer with
what the bundler exported.

## Prior art

Flutter, Blazor and .NET MAUI compile every package from source or run it as it is, on the target. None of them has a
type that a package brings and the target lacks, so none has this question. The nearest is .NET's platform analyzer
(CA1416), which reads an attribute a type declares and refuses a call the target does not have, at the line that calls
it. The decision here is the same: the declaration is on the type, and the refusal is at the line that names it.

## What a value of such a type does

Nothing changes for a value. One the server sends keeps reading its members, a constant and an enum's member are their
values, and `nameof` is its text, as they are for any other package (#822).

## Two shapes the test lists

- `HtmlNode` and `RenderContext` are objects of the runtime's own shape and have no export: a construction is the object
  itself.
- A `FrameTick` is its data, `{ timeMs, deltaMs }`. It says so (`[TwinIsData]`), which makes a page's own construction of
  one that data too, where it named a class no module exports.
