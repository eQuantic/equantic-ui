# Design

## What .NET for Android does with the folder

`Xamarin.Android.Bindings.Core.targets` (read at 36.1.69) defines `GeneratedOutputPath` as `$(IntermediateOutputPath)generated\`
and works on `$(GeneratedOutputPath)**\*.cs`, before .NET's own `CompileDependsOn`:

- `_ClearGeneratedManagedBindings`, with no library to bind, deletes them all.
- `GenerateBindings`, with one to bind and something changed, removes the folder first.
- `AddBindingsToCompile`, with one to bind, adds them all to `Compile`.

So each of the SDK's files had its own way to fail there:

| File | Written | Nothing to bind | A library to bind |
|---|---|---|---|
| the class of a `.resx` | in `PrepareResources`, before the cleaning | deleted, CS2001 on every build | removed with the folder, or in `Compile` twice |
| `Vectors.g.cs`, `Fonts.g.cs` | just before `BeforeCompile`, after the cleaning | deleted and written again by every build | in `Compile` twice |
| `Vectors.g.cs` in an app with an icon | by the icon's step, which reads it, before the cleaning | deleted, CS2001 on every build | in `Compile` twice |
| what the compiler writes | by the compiler, when the app asks for it | gone after a build with nothing to compile | compiled as source beside the generator that wrote it |

The catalogs of an app with no icon survived because of the moment they are written at, at the cost of running eqicon on every
build.

## Prior art

.NET for Android keeps what it generates by kind: an app's Java sources in `android/src`, its bindings in `generated`. The
name it took for the bindings is also the .NET SDK's default for what source generators write, so an Android app with no part
of this SDK in it meets the last row of the table as soon as it sets `EmitCompilerGeneratedFiles`. A folder per writer is
the rule it follows elsewhere, and the one followed here.

## The choice

**A folder of this SDK's own on Android.** It depends on nothing .NET for Android promises, and holds for whatever it does with
its folder next.

Two others were weighed:

- **Skipping the cleaning** (an empty `_ClearGeneratedManagedBindings`, or our files taken out of its list) replaces a private
  target of another SDK, and an app that stops binding a library would go on compiling the bindings of it.
- **Moving the bindings**, by giving `GeneratedOutputPath` a value, is one line and covers everything. The property is not
  documented, and an app that sets it, or a tool that reads the bindings where they have always been, would meet the change.

**The folder is called `generated` too**, the name that is swept for under `obj` where no folder is given.

**The visual editor reads both.** It names one folder, `obj/…/generated` of the build it previews, so that an app with several
targets is not read as all of them at once. On Android that is the bindings', and a page that names `Vectors.BrandMark` stopped
compiling in the preview of an app whose build had passed. The design host reads the SDK's folder beside the one it is given,
where the host allows it, and not the extension: every client of the host then gets it.

**Both SDKs name it with one property**, `_EqGeneratedDir`, which only the native SDK moves and only on Android. The two write
the vector catalog with the same targets and properties, held to one another by a test, and a literal path in one of them
would end that.

**The compiler's folder is changed after .NET's import**, where .NET has given it its default, and only when it is the bindings'
folder or one inside it, compared as paths: the bindings are taken from every folder under theirs, so an app that names one of
them, however it spells it, would have what the compiler writes deleted there. An app that names another folder keeps it.

## An app that takes this SDK over an earlier one

What an earlier SDK wrote is still in the bindings' folder of an app's `obj`. With nothing to bind, .NET for Android's cleaning
takes it. With a library to bind, the folder is emptied only when the bindings are written again, which happens when a library,
a transform, a reference, the project or one of the properties .NET for Android records changed. Taking a newer SDK need not be
one of them, so the old catalogs were compiled as bindings beside the new ones, and the app stopped with
CS0101 until a clean. The SDK removes the folders of its own name from there before the bindings are read. It removes nothing
else: with every `.cs` of the folder removed, the app loses its bindings (measured, CS0103 on the bound class). What other
generators wrote there, in an app that binds Java and had set `EmitCompilerGeneratedFiles` under the earlier SDK, stays until
its next clean: that app did not build twice in a row before either.

Two things the cleaning did by accident are now the SDK's to do, on both SDKs, since the web's had the same gap:

- **A catalog is written again for another version of the SDK.** Its inputs were the artwork and `eqicon.dll`, whose time in a
  package is the day it was packed, so a catalog built after that day by the SDK the app had stayed. The version is in the record
  of what the catalog is made from.
- **`dotnet clean` removes the catalogs**, which the build now says it wrote.
