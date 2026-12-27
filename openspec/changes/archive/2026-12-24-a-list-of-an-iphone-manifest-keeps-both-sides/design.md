## Prior art

- **Flutter** generates `ios/Runner/Info.plist` once and hands it to the developer, who edits it by hand. A plugin that
  needs a scheme says in its README which lines to add, so two sources never meet in a build and nothing is lost, at
  the price of a platform file every app keeps. Its Android half is Gradle's manifest merger, which joins entry by entry.
- **.NET MAUI** ships `Platforms/iOS/Info.plist` in the template, with the orientations and the device capabilities in
  it, and offers `PartialAppManifest` for a package's part. The merge is .NET for iOS's own task: a dictionary is merged
  into the one there, and any other value, a list included, replaces it, unless the item says `Overwrite="false"`, which
  keeps the one there. A package that adds a scheme that way takes the app's out, and nothing says so.
- **Blazor** has no manifest of its own. In a MAUI Blazor app it is MAUI's.

This design keeps .NET for iOS's merge, and adds the one thing it has no word for: a list that holds both.

## Decisions

**The lists are joined after Apple compiled the app's own files, and merged last.** The manifest Apple's
`_CompileAppManifest` writes is the one place that holds what the app's `Info.plist` and every package's partial manifest
came to. Reading the app's `Info.plist` alone would miss a package's, and joining before the compilation would have to find
each file Apple finds. Where a package and the app's file fill one list, that merge has already kept the package's alone.
It is .NET for iOS's own answer, with or without this SDK, and a package whose item says `Overwrite="false"` keeps the
app's alone. What the app states in C# joins what is left.
The joined file holds nothing but the lists both sides fill, so an app with one side alone is merged as it was.

*Handing the declared lists over before the compiled manifest, as today, or after it:* each loses one side, which is the
defect.

*Writing the final `Info.plist` ourselves, after Apple's:* the file is signed and copied by steps that read it by their
own inputs, and an incremental build that skips them would keep the old one.

**`plutil` writes the compiled manifest as text.** Apple's task saves it in its binary form, which no reader in .NET
has. `plutil` is part of macOS, on every machine that packages an iPhone app. A reader of our own for the binary form
would be the same work as a program that is always there. On another system the manifest is on the paired Mac, not on the
machine that builds, and the target does not run: the schemes keep the answer they have today, and what the device must
have is the app's file's alone where it lists any.

**What tells an entry apart is the scheme, and the case of its letters does not count**, as it does not to iOS. The app's
own entry goes through as it was written, its name and role included, and the declared one follows with the schemes the
app does not answer already.

**Only three lists are joined, by name.** `CFBundleURLTypes`, `LSApplicationQueriesSchemes` and
`UIRequiredDeviceCapabilities` are sets: each entry stands by itself. The third has a second form, a dictionary that
says of each word whether the device must have it or must not, and the declared words go into it as the app's own do.
The orientations are a choice, and an app that lists the landscape ones chose against portrait. A list the SDK starts
writing tomorrow is replaced whole until someone decides which of the two it is.

**The SDK's own lists move to a file that overwrites nothing.** `UILaunchScreen` and the scene manifest stay in
`PhotonApp.plist`, over the app's: a Photon app has one window and draws its first frame, and an app that says otherwise
is wrong about itself. `Overwrite="false"` is .NET for iOS's own word for a default.

**The app's `Info.plist` is made an input of the step that compiles it.** .NET for iOS writes the file's path among that
step's inputs and not the file, so an edit left the compiled manifest, and the lists joined from it, as they were. The
SDK adds the file to the same list of inputs, which is where a partial manifest already is.

**A capability is read by the parameters of the call, not by how many arguments it has.** `UseNetworkStatus()` has none
and named arguments come in the caller's order. Which capability needs no reason is said twice, in the generator and on
the builder, because the generator is loaded by the compiler and cannot reference the vocabulary. One test runs both.

## Risks

- **A build reads `_TemporaryAppManifest`, a property of .NET for iOS that its name says is private.** The SDK already
  hands its facts over through it, and `IosManifestTargetsTests` and `check-ios-launch.sh` both fail when it goes.
- **An app that lists `metal` out of its capabilities cannot take it out.** It could not before either, and Photon draws
  through Metal.
