## Context

Permissions and bundle facts are stated in C#, read by a generator into assembly attributes, and read by `eqicon` out
of the assembly's metadata into each platform's file.

## How Flutter answers it

Flutter leaves the manifests to the developer, and a plugin's README says what to add. The product principle rules
that out: here the SDK writes the file, so it owes the file only what is true.

## Decisions

- **Refuse at the build, not by the absence of a method alone.** The general form `Use(DeviceCapability.X, …)` reaches
  the same permission, so the generator refuses it too, and the mapping tables lose the four. Each comes back with the
  API that decides what it asks of each platform, which `PhotoLibraryAdd` shows: `WRITE_EXTERNAL_STORAGE` has no
  effect from Android 11.
- **Which facts a phone reads is a list of what it does not.** An Apple key an app names through `Key` is one the SDK
  cannot know, and the next one Apple adds should work, so what is left out is named: the three keys the typed
  builder methods write for a Mac.
- **What a phone leaves out is said at the line, by the compiler.** A line of the build's log is not enough: `dotnet
  build`'s terminal logger, the default on a developer's machine, prints no message at any importance, and the console
  logger CI uses prints one only at high importance. So `Category`, `MinimumSystemVersion` and `Agent` carry
  `[UnsupportedOSPlatform]` for the phones, as .NET marks an API a platform has no use for, and `CA1416` names the call,
  with the reason. A fact stated through `Key` or `Flag` has no method to mark, so the generator names it, with `EQ3009`,
  in an iPhone's build. `eqicon` says nothing of its own: one fact is named once, where it is written.
- **.NET's own guard says which system a line is for.** One `Program.cs` often serves a Mac head and a phone head, and
  there `if (OperatingSystem.IsMacOS())` keeps the line for the Mac: `CA1416` reads it, and `EQ3009` reads the same
  branches (`!`, `&&`, `||` and `else`). The generator reads the call wherever it is written, so the Mac's manifest has it.
- **What the app states wins, on the phone as on the Mac, and a list never replaces another.** Apple's packaging merges
  its own manifest, compiled early with a name and a version, after every one handed over late, and the last one merged
  wins a key whole. So the facts stated by name are a partial manifest of their own, `Facts.plist`: the SDK's target puts
  the compiled one before it for that one step, and gives it its place back after it. The permissions and the schemes stay
  in `Capabilities.plist`, merged before the compiled one, as they were: merged last, one scheme declared in C# would
  replace every scheme an app's own `Info.plist` or a package's partial manifest had put there.
- **Three keys belong to the project.** The app is compiled for `MinimumOSVersion`, signed under `CFBundleIdentifier`
  and launched by `CFBundleExecutable` before the manifest is merged, so another value there would describe an app that
  was not built. They are left out, and `EQ3009` names the property that says each.
- **A refusal names the way out.** An app with platform code of its own may well use the microphone today. `EQ3008`
  says where it states the permission: Apple's sentence through `builder.Bundle.Key`, Android's through .NET for
  Android's `UsesPermission` attribute.

## Risks / Trade-offs

- A key only a Mac reads that the list does not know, stated through `Key`, reaches the phone's manifest, where it does
  nothing.
- An app that keeps a list of its own in an `Info.plist` and declares a scheme in C# has its file's list, as before this
  change: the packaging merges a key whole.
