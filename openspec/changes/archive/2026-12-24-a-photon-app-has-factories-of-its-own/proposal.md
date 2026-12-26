# Proposal

Closes #2744, a Bug.

## Why

Trees are written with factories, and the build writes one for each component of an app's own. It did for a web app only.
The generator was in the assembly the web SDK hands an app's compiler and in no other, so a file that says `Card(…)`
compiled for the browser and stopped a Photon build at CS1955. A file both apps share had to write `new Card(…)`, which
is how the Studio drew three of the components it takes from the dashboard. A model marked `[FormModel]` had the same
gap, for the same cause: its form was generated in a web app, and in a Photon one the type did not exist.

## What Changes

For someone who writes a Photon app:

- **A component of the app's own is called by its name**, `SettingRow("Notifications", on, Toggle)`, with no setting and no
  import, and so is one of a class library the app references. The same file reads the same in a web app.
- **`[FormModel]` writes the model's form**, as on the web.
- **`EqGenerateFactorySurface`** in the project turns the factories off, as on the web.

For someone who writes either kind:

- **`EqGenerateFactorySurface=false` leaves out the factories and nothing else.** On the web it dropped the whole analyzer,
  and with it the values a page hydrates, the forms, the content policy eqc reads and the checks EQ3106 to EQ3108.
- **An app whose components share no namespace gets its factories**, under the name of its assembly. It got none, and
  nothing said so.
- **A component with a `required` member its caller sets has no factory**, and is composed with `new` and its initializer. The
  one written for it did not compile, in a file nobody wrote, and a Photon app that has such a component would have met that
  now. So would one whose constructor has a parameter named by a word of C#'s own, whose factory keeps the name's sign now.
- **A factory's defaults are the constructor's.** One with a line break or a quote in it, an infinity, an enum's value under a
  nullable type, or a `params` array after another default did not compile either, and a combination of flags with no member of
  its own built with none of them, and said nothing.
- **An app that treats warnings as errors builds with its surface.** An obsolete or an experimental component, or a default of
  null in a file with no nullable context, stopped it in the generated file. The factory carries the component's mark, so the
  screen that calls it is told. A component whose constructor takes a `ref` or an `out` has no factory: no app with one built.
- **The visual editor draws a native frame of a project whose build generates interceptors or unsafe code.** The native SDK
  turns .NET's configuration binding generator on for every app, and what it writes answers only for the exact text of the
  file it was generated from. Neither does an API marked `[Experimental]` stop a frame: every Photon app's `Program.cs` uses
  the track's own, and the editor refused the app for a warning its SDK silences in the build.

## Impact

- `src/Shared`: the factory surface's generator and the form model's, linked into `eQuantic.UI.Generators` and
  `eQuantic.UI.Native.Generators`, as the analyzers both SDKs hand an app already are.
- `eQuantic.UI.Sdk.Native`: `EqGenerateFactorySurface` joins the developer surface, what the compiler generates is written
  under `obj/`, and three targets of the web SDK are carried over.
- `eQuantic.UI.Sdk`: the generator's package is always referenced.
- `eQuantic.UI.Design`: the native frame's compilation.
- `eQuantic.UI.Templates`: the tabs and drawer shapes of the native template carry a component of the app's own.
- `samples/PhotonDesktop` calls the components it shares with the dashboard by their factories. Two of the shared files are
  pages of the dashboard, `FieldGuide` and `SpecimenWall`, and a page has no factory on any target, so those stay `new`.
- No public API moves. The rules followed are the product principle, "trees are written with factories" and "one concept is
  written once" (`CLAUDE.md`).
