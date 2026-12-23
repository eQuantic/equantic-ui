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

Two apps whose names differ by a mark alone (`My-App`, `MyApp`) share a default. The build says the id and which property
sets it, so the one who has both sees it.

## Where it is settled

In a file of its own, imported by `Sdk.targets` above .NET's targets and below the project's body: in `Sdk.props` the
body has not been read, and below .NET's targets a property computed from `ApplicationId` would already have its value.

An app with an Info.plist or an `AndroidManifest.xml` of its own that names an id keeps it: both of .NET's builds read
`ApplicationId` only when the file names none, so neither an id the project states nor a default renames such an app.

.NET for Android's next version reads an executable with no `ApplicationId` and no manifest as a console program
(`_AndroidConsoleApplication`), so an app that states nothing needs the default there as well.
