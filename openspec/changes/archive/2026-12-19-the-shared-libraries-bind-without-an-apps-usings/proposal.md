# Proposal

Closes #2520, a Bug under #2498, found while proving #2519.

## Why

A web app with `ImplicitUsings` off failed its build with EQ2004 in `eQuantic.UI.Spreadsheets`, code that is not the
app's: `new string('#', Math.Max(…))` in `Spreadsheet.cs` and `StatusBar.cs`. The SDK hands eqc the shared libraries'
sources beside the app's own (`_EqcSourceDirs`: Components, Charts and Spreadsheets), and each icon pack's catalog joins
the compilation to be inlined. eqc binds them all in the app's compilation, whose global usings are the app's. The
libraries leaned on their own project's implicit usings, so with the app's off, `Math` and `CultureInfo` did not bind, the
creation had no `IObjectCreationOperation`, and it fell through to the refusal of a type with no twin. With the three
names written in full, the same app builds. 101 files of the three libraries leaned on implicit usings.

## What Changes

- **Each file states its usings.** The 101 files of Components, Charts and Spreadsheets that read a namespace of the
  implicit set (`System`, `System.Collections.Generic`, `System.Linq`, `System.Threading.Tasks`…) now say so. Nothing else
  in them changes.
- **The libraries' projects turn implicit usings off**, and so do the twelve icon packs', whose catalogs need none, so a
  library's own build fails on a file that forgets one.
- **A test holds it**: every source the SDK puts in an app's compilation, the libraries read from the SDK's targets and
  the packs by their marker, compiled together as eqc compiles them, with no global using, binds with no error.

## Capabilities

### Modified Capabilities

- `referenced-projects`: the SDK's shared libraries bind the same in any app, whatever usings the app has.
