## Context

- The set is a build output embedded in the Server's assembly and answered under a folder its hash names, immutable
  (#2196). `AddUI` puts ASP.NET's response compression in front of the pipeline (#1002), at Brotli's quality 4 (#2333).
- A page's modules are files of the app, defined as static web assets by the build. The .NET SDK compresses those when
  the app is published, and CI holds each copy to decompress to its module (`scripts/check-compressed-assets.cs`, #361).
- In an app on minimal hosting the routing runs before `UseStaticFiles`, so the SDK's route answers every module.

## Prior art

**Flutter.** `flutter build web` writes `main.dart.js` and compresses nothing: its deployment guide leaves the encoding to
the host the files are put on. Source: <https://docs.flutter.dev/deployment/web>.

**Blazor and .NET.** The static web assets pipeline compresses each asset with gzip when it builds and with Brotli at the
best level when it publishes, and `MapStaticAssets` picks the copy by `Accept-Encoding` from the manifest the build wrote.
Source: <https://learn.microsoft.com/aspnet/core/fundamentals/map-static-files>.

**.NET MAUI.** It serves nothing to a browser of its own, so it has no answer here.

**What this does.** .NET's rule, a file that is built once is compressed once and the request chooses the copy. It
differs in where the copies are: the set belongs to the Server, which embeds it (#335), so its copies are embedded with it.

## Decisions

### 1. The build compresses, never the server's start

The best Brotli quality takes 2 to 3 seconds of a processor over the whole set. Done as the app starts, every start of
every app would pay for it, and a request that came first would wait or be sent the larger one.

### 2. A copy is a module's when it decompresses to it

The Server is built on every hot reload's start, so a build compresses only what has no copy yet. A copy is checked by
its bytes and never by a date: a publish once held the previous build's modules under the new names (#361), and a build
stopped halfway leaves a copy cut short. Reading every copy of the set takes milliseconds.

The same check holds a published module's copy in a running app. A module replaced in a published folder keeps the old
copy, so the copy is read before it is first used, and again when either file changes.

Rejected: a hash beside each copy, a second record that can disagree with what it describes.

### 3. The copies are kept out of the set's folder

They are written under the Server's `obj/`, and embedded from there. The set's folder is what the package ships for the
tools that load the runtime outside a server, and what is copied beside an app's modules, where the .NET SDK compresses
it again. Neither uses a copy, and a copy there would be served under an address of its own.

### 4. Every module has a copy, the smallest ones too

Seven modules of a few dozen bytes come out no smaller. Left without a copy they would be compressed as they are
answered, which is the same bytes at a cost per request.

### 5. The set's maps are not compressed

Development alone serves them.
