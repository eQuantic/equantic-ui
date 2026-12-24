# Design

## Prior art

- **Flutter** has no id to state in one place. `flutter create` writes one into each platform's folder, from `--org`
  (`com.example` when none is given) and the project's name, and cleans the name twice, once for each system: Android's
  loses every mark but the underscore and has a `u` put before a part that starts with a digit
  (`createAndroidIdentifier`), and Apple's keeps the hyphen (`createUTIIdentifier`). So one app can have two ids from its
  first day, and changing it later is an edit in several files.
- **.NET MAUI** states it once, `<ApplicationId>com.companyname.mauiapp</ApplicationId>`, which its template writes in
  the csproj. .NET for iOS puts it in the manifest when the app's own Info.plist has no identifier
  (`CompileAppManifest`), and .NET for Android takes it when the app's own `AndroidManifest.xml` names no package, makes
  one of the assembly's name when there is neither, and refuses a part that is no Java name (`GetAndroidPackageName`,
  XA4258).
- **Blazor** has none.

This takes MAUI's one statement and Flutter's cleaned default, and has one default for both systems.

## One name, and .NET's honoured

The SDK's settings are named `Eq…`, and this one is already `EqBundleId`. `ApplicationId` is .NET's, and apps that came
from MAUI state it. Refusing it would break them for a spelling, so it stays an equal way to state the one id. What is
refused is two different ones: whichever won, some platform's app would change its name in a store without a word.

An app that ships under another id on one platform gives `EqBundleId` a `Condition` on the `TargetFramework`, as any
MSBuild property.

## The default

One id for both systems means the letters both take. Apple refuses `_`, Android refuses `-`, and a part of Android's
package is a Java name: it starts with a letter and is no word of the language. The default is `com.equantic.` and the
assembly's name in lower case, with everything but letters, digits and dots left out, and `app` before a part that starts
with a digit or is a word of Java. A name with nothing left is `app`.

Two apps whose names differ by a mark alone (`My-App`, `MyApp`) share a default, and so do all whose names are written in
another script (`com.equantic.app`). A default is for the first days, and the warning below is what keeps it there.

## A default id does not ship in silence

An id cannot change once an app is in a store or on a customer's Mac: another one is another app, with none of the first
one's settings, keychain items and permissions. So the build says a default as a warning, EQ4015, with the property that
sets it. A Debug build says nothing: the app of a first day has nothing to state yet, and a warning that everybody meets on
the first run is one that nobody reads later. It is a warning and no error because a Release build is also what a benchmark
and a CI make of an app that goes nowhere.

It is said where the default is the app's id: on a phone and on a Mac, and not where the phone's own manifest names one,
which wins over both properties.

## Where it is settled

In a file of its own, imported by `Sdk.targets` below .NET's targets. What an app states its id in is not its csproj alone:
.NET's targets import `Directory.Build.targets`, the project's `.user` file and the targets of its packages, and MSBuild
reads them in the order they are imported. Settled above .NET's targets, an id stated in one of those reached the phones
and not the Mac, two different ones were not refused, and an `OutputType` set there left an app with no default.

Nothing of .NET's reads `ApplicationId` before that: .NET for iOS and .NET for Android read it inside their targets, when
the whole project has been read. What an app is has another name there, though: .NET for Android turns an `Exe` into a
`Library` that says `AndroidApplication`, so the default asks for both.

The two ids are compared as they are written. MSBuild's `!=` ignores case, and to Android `com.acme.cash` and
`com.acme.Cash` are two apps.

An app with an Info.plist or an `AndroidManifest.xml` of its own that names an id keeps it: both of .NET's builds read
`ApplicationId` only when the file names none, so neither an id the project states nor a default renames such an app.

.NET for Android's next version reads an executable with no `ApplicationId` and no manifest as a console program
(`_AndroidConsoleApplication`), and it asks while the project is read, above the place where the default is settled. A
Photon app is never one, so the SDK says so with the property .NET has for it, `AndroidConsoleApplication`.
