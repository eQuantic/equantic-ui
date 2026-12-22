# Track W — Photon on the desktop

> The gaps between Photon today and a shippable desktop APP platform, verified in this repo's code
> on 2026-08-25, and the workstreams that close them. The first consumer is the OS Cleaner
> migration (its plan lives with that app and maps its S1–S6 onto W1–W6 here); nothing in this
> track is app-specific — every piece is what any desktop app would ask next.

## The gaps, with evidence

Each was verified by reading the code, not the docs. File references are the proof.

| # | Gap | Evidence |
|---|---|---|
| W-B1 | No Windows/Linux shell; Vulkan creates only Android surfaces — **Windows CLOSED 2026-09-05** (`eQuantic.UI.Native.Shell.Windows`, `vkCreateWin32SurfaceKHR`; W6 below); Linux open | `VulkanSurfaceNative.cs` — `vkCreateAndroidSurfaceKHR` was the only surface entry point |
| W-B2 | No arbitrary paths/arcs in the engine — nine draw commands, all SDF/texture (the ninth, `FillAnnularSector`, is W1's first shape, shipped 0.2.0-preview.45) | `DisplayList.cs` — `Clear..FillAnnularSector` (0..8); paths are a normative "v2+" fence in `NATIVE-GPU-ENGINE-PLAN.md` |
| W-B3 | No app-facing frame clock | `IClock.cs` — the fence is verbatim: "this is a PERIODIC clock, not a frame clock… Per-frame animation is a [different thing]" |
| W-B4 | Hit-testing is rectangle-only | `PhotonHost.cs:1973-2009` — every pointer resolution is `Bounds.Contains(point)` on AABBs; `OnPressed` carries no coordinates |
| W-B5 | No desktop shell surface (menus, tray, file dialogs, notifications, deep links, drag & drop, dock, launch-at-login) | the macOS shell exposes a window + capabilities; none of these seams exist |
| W-B6 | Ad-hoc signing, no notarization hook | `src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets` — grep `codesign --force --deep --sign -` (cited by line until 0.2.0-preview.45 moved it: an anchor that rots is not proof); TCC grants (Full Disk Access) are keyed to the identity, so they break every build — **the bundle's three rules landed in 0.2.0-preview.45** (rebuilt from the payload, RID allowlist, a signing failure fails the build); the real identity, entitlements and notarization remain W5 |
| W-B7 | One window per process | `PhotonContentView` / `PhotonAccessibility` hold static fields; `PhotonWindow.Run` blocks |

**What already exists and shrinks the work** — found in the same sweep, and the reason estimates
below are smaller than a cold reading suggests:

- **A deterministic time channel already runs through layout.** `TransitionStore` (`TransitionClock`
  since #975, its tracks on each node's position; pure in
  `(path, target, timeMs)`, CSS-parity rules: first sighting mounts at target, mid-flight retarget,
  Reduce Motion snaps) resolves against `ctx.TimeMs` — wired today at two call sites (flex
  weights). `LoopEffect` resolves from the same clock. W2 is therefore *exposure and vocabulary*,
  not plumbing: the interpolation semantics and the time thread exist.
- **The 120 Hz driver exists but is a run-loop timer**, not a display link
  (`PhotonWindow.cs:298` — `CFRunLoopTimer` at 1/120). W2 should swap it for `CVDisplayLink` (or
  keep the timer as fallback) when exposing the ticker; "vsync" today would overpromise.
- **Two-stop elliptical radial gradients exist** (`Paint.cs` — `RadialGradient = 2`, center +
  radii), which is the shading an annular sector needs.
- **The shader toolchain self-resolves** (`scripts/generate-shaders.sh` downloads and
  SHA-256-verifies the pinned slangc) — which is how W1's first shape shipped within days.
- **Headless screenshots** (`--Photon:ScreenshotPath`, Reference backend) already give any
  desktop app golden tests in CI.

## Workstreams

Estimates are orders of magnitude for one person familiar with the base, for DECISION — not
commitments.

### W1 — Engine: annular sector + convex polygon (3–5 w)

`DrawCommandKind.FillAnnularSector` (center, inner/outer radius, start/end angle, corner
smoothing — angular gap is a CALL-SITE concern, see the F0 feedback below) as an exact SDF in
`Sdf.slang`, Reference↔Metal↔Vulkan parity like every other
command. This is NOT a path engine — it is one more shape in the SDF family the engine is built
on, and the existing radial gradient covers its shading.

For blob-like art the decision stays OPEN, and the constraint that decides it is spelled out so
the consumer's spike measures both routes: the shape is DYNAMIC — on the order of 16 points
re-tessellated **every frame**. A `FillConvexPolygon` command (triangulated fan or half-plane SDF)
pays per-vertex work on the GPU each frame; the texture route (`IconRasterCache` eviction + the
dynamic-texture path that `TextureData.Version` already supports) pays a CPU re-raster per frame
instead. Neither is obviously right at that cadence — the spike benchmarks both on the real
16-point blob before W1 commits to either.

Unblocks: sunburst charts, ring selections, donut gauges, mascot bodies.

**F0 consumption feedback (2026-08-26, the consumer's spike passed all three proofs):** the
signature `(center, rIn, rOut, start, end, paint, rounding)` carried a full partition layout with
zero friction; rounding 3 with the builder's clamp behaves on thin slices; and the ANGULAR-GAP
question is CLOSED — call-site shaving (min(0.006 rad, 15% of sweep) per side, children laid inside
the parent's unshaved span) is the right home, so gap does not become an engine parameter. A real
sunburst of a 5.38M-file scan rendered headless through the Reference backend. `FillCircle` sugar
was added for the hub (a circle is `FillRRect` at full radius; the sugar exists so nobody reaches
for a 2π sector to draw one).

### W2 — Framework: frame clock + animation (3–6 w, revised down)

The `IClock` fence closed from the side it names: an `IFrameTicker` exposed from the shell's
driver (upgraded to `CVDisplayLink`), tweens over named curves (the exact curve pack is already
called out as a motion fence in `TransitionStore`), springs, and `BoxStyle.Transition` honored
natively by widening `TransitionStore` beyond its two call sites. Includes `IUiDispatcher` (a
`SynchronizationContext`) so state published from worker threads stops racing the render thread —
today `SetState` from a thread pool runs with no barrier at all.

Revised down from the consumer plan's 4–7 w: the time channel, the store semantics and the loop
resolution already exist (see above).

Unblocks: entrance/hover/zoom animation, physics-driven art, and a safe threading contract for
any streaming producer (scanners, network monitors).

### W3 — Primitives: custom drawing node with pointer (2–4 w)

A `Canvas` node (name open) that takes a per-frame command builder inside its layout box, and
pointer events with LOCAL coordinates (down/move/up/hover + modifiers). Polar hit-testing and
per-item picking become the app's arithmetic, not the engine's. Honest fence: only display-list
commands — no generic paths, coherent with the engine's v1 philosophy. This is also the
hit-testing seam the headless-browser instrument proposal has been waiting for.

### W4 — Shell macOS: the desktop surface (6–10 w)

The largest slice, all of it generic:

**Started (2026-09-03).** The two the plan sequences early are in: `IDeepLinks` delivers the URL
for the scheme W5 made declarable (`kAEGetURL`, installed before the run loop), and `IFileDialogs`
wraps NSOpenPanel/NSSavePanel. One thing the live test taught, which is now in the contract's own
docs: `Launch` is NOT readable in a constructor on macOS. AppleEvents are delivered by the run loop
and the run loop starts after the first tree is built, so a cold launch reaches a SUBSCRIBER and
finds the property still null a moment earlier. An app that does both is right everywhere.

`IWorkspace` followed (reveal in Finder, open a file, open a URL), and finding it work took finding
why it did not: every one of its answers was FALSE, including revealing a folder that plainly
exists. `objc_getClass` on a framework nobody loaded answers nil, a message to nil is a silent
no-op, and the zero it returns is indistinguishable from the system declining. `MacFileDialogs` had
the same hole and was worse for it — a panel that never opened looks exactly like a panel someone
closed. Both go through one `AppKit.Class(name)` now, which loads before it looks. It works inside
a running app either way, because the runner loads AppKit as its first act, and that is precisely
what kept it invisible.

- Native menu bar (`NSMenu`, declarative). Context menus are the app's own since #1531: every shell delivers the
  right-click and the menu key to `ContextTarget`, and `ContextMenu` draws the menu
- Status item (tray) + an auxiliary panel window (`NSPanel`) — closes W-B7 for the real use case;
  general multi-window can wait
- `IFileDialogs` (open folder/file/save), `INotifications` (`UNUserNotificationCenter` — the
  `DeviceCapability.Notifications` slot is already reserved), `IWorkspace` (reveal in Finder, open
  URL), dock badge/menu
- Dark-mode follow (KVO on `effectiveAppearance` → the existing `IThemeController` seam), runtime
  window title, fullscreen
- Real `NSApplicationDelegate`: deep links (`kAEGetURL`), single-instance, open-file,
  launch-at-login (`SMAppService`), global shortcuts
- Dynamic DPI on monitor change — `backingScaleFactor` is read once today (`PhotonWindow.cs:122`)

### W5 — Sdk.Native: real packaging (4–6 w; SEQUENCE FIRST) — DELIVERED but for one proof

MSBuild properties for a real signing identity, entitlements, hardened runtime and notarization
(`notarytool` + stapler); arbitrary `Info.plist` keys; bundling from PUBLISH output; DMG generation;
a minimal `IAppUpdater` (manifest endpoint → download → verify → swap → relaunch).

Sequenced FIRST among the independents deliberately: signing identity unblocks three things at
once — TCC grants that survive builds, notifications (which require a signed bundle), and any
auto-update story. W4's notification work lands on it.

**State.** Signing identity and entitlements shipped in 0.2.0-preview.46. The rest landed together:
the bundle is assembled from the PUBLISH output (it was assembled from the build output, so trimming
and self-contained never reached the `.app` — measured 172 MB against a 23 MB publish), the plist is
declared in C# (`builder.Bundle.Copyright(…).Category(…).Agent().UrlScheme(…)`), notarization runs
`ditto` → `notarytool submit --wait` → `stapler staple`, and `EQuanticPackageFormat=Dmg` writes a
signed image. Trimming had to be made to WORK for any of it to mean anything: four defects, all of
them the trimmer reading the same evidence the design relies on and concluding the opposite.

**Owed.** Two things, and neither is more code:

- **A notarized bundle has never been produced.** The steps run in order and fail loudly on a
  credential that does not exist, but nobody on this machine holds a Developer ID. This is the one
  line of the acceptance below still open, and it needs a certificate.
- **`IAppUpdater` is not started.** It is the last piece of W5, and the acceptance ("installed and
  relaunched by the minimal updater") depends on it.

  **It comes AFTER the certificate, and that ordering is a decision rather than a queue.** A
  consumer proposed it as a new track, reasonably: the SDK already knows how to sign, notarize,
  staple and build the disk image, so the app knows how to be born and not how to grow. The pieces
  are ours and the design is not hard. What decides the order is the `verify` step: it verifies a
  SIGNATURE, and no bundle has ever carried a real one. Building the updater first means shipping
  a security step that has never once said no — the same shape as the consumer's own best finding
  this week, where an error card rendered as a perfectly valid 42 KB PNG and their render script
  went green on a broken section. An instrument that cannot fail is not an instrument.

  So: certificate, then the updater, and then W5's acceptance closes with a measurement instead of
  an intention.

**Handed to W4.** `builder.Bundle.UrlScheme("acme")` now declares the scheme, so macOS launches the
app for `acme://…` — and nothing delivers the URL, because `kAEGetURL` handling is W4's and the
macOS shell has none. The plist half shipped first deliberately (a handler for a scheme no app can
declare would be the wrong order), and the delivery seam is the first thing W4 should take.

### W7 — The developer loop: run, debug, hot reload (2–3 w)

Raised by Edgar on 2026-08-25, and verified: TODAY only the DESKTOP loop is one command —
`dotnet run` opens the Photon window, `dotnet watch` hot-reloads it in process (the window wakes).
Running on a SIMULATOR or EMULATOR is a hand recipe: discover the device (`xcrun simctl list` /
`adb devices`), boot it, install, launch with environment variables — steps that live in nobody's build.

- **One command per target, embedded in `Sdk.Native`**: `dotnet build -t:RunIos` (find or boot a
  simulator, install, `simctl launch` with environment variables), `-t:RunAndroid` (`adb` discovery, `-gpu host`
  boot when needed, install, `am start`). The recipe already exists as prose; it becomes MSBuild.
- **`launchSettings.json` profiles in the native template**, so Rider/VS can run and debug in one click:
  a "Photon (desktop)" profile (`commandName: Project` — full debugging, it IS the project
  process) and "iOS Simulator"/"Android Emulator" profiles invoking the targets. Honest limit:
  DEBUGGING inside a simulator/emulator process is its own story (attach), out of this slice.
- **Hot reload**: desktop stays `dotnet watch` (works today). For simulator/emulator the first
  honest rung is REDEPLOY-on-save through the same targets; true in-process hot reload across the
  device boundary is future work and says so.

Unblocks: the everyday loop of every native app — and the OS Cleaner's F1 onward.

### W6 — Shells Windows/Linux (Windows STARTED 2026-09-05; Linux post-M5)

The Windows shell exists: `eQuantic.UI.Native.Shell.Windows`, the macOS shell's shape file for
file, written on a Windows 11 ARM64 machine with no Vulkan driver — which is why it has two ways to
put pixels on a window and both were exercised on the first day.

- **Window + loop.** One HWND, per-monitor-V2 DPI (`WM_DPICHANGED` re-scales the host), the same
  cooperative loop as the Mac (`MsgWaitForMultipleObjectsEx` blocks while idle, motion paces at
  ~16 ms), a live resize drawn from `WM_SIZE` inside Windows' own modal loop with a timer for
  motion that continues meanwhile, dark-mode FOLLOW (`AppsUseLightTheme` + `WM_SETTINGCHANGE` —
  the seam W4 still lists for the Mac) and the system title bar tinted to match.
- **Unified chrome.** `WM_NCCALCSIZE` removes the caption, `WM_NCHITTEST` keeps the strip
  draggable and the frame resizable, and the shell DRAWS the three caption buttons into the display
  list (hover wash, the red close). Its first consumption found the design gap: the Studio's toolbar
  reserved the traffic lights' corner BY HAND, and Windows puts its controls in the other one.
  Closed with `SafeEdges.WindowControls` + `PhotonHost.WindowControlsInsets` (the Mac reports
  Start = 74, Windows End = 138): a title-bar toolbar keeps clear on whichever side the platform
  chose, and the sample no longer knows a corner.
- **Presenting.** Vulkan through `VK_KHR_win32_surface` (`VulkanBackend.CreateWin32Swapchain`)
  where `VulkanBackend.IsSupported`; otherwise the NORMATIVE Reference backend blitted through GDI,
  exactly as the Android shell falls back — a VM, a Remote Desktop session, a driver without an ICD.
  The Reference backend gained an opt-in `MaxDegreeOfParallelism` for that one use (goldens stay
  single-threaded and the pixels are the same). MEASURED on the 1-vCPU VM: 647 ms per frame for
  the Studio at 1280×824 — correct and slow, as a fallback is allowed to be. The Vulkan path is
  compiled and unproven until this runs on a machine with a driver.
- **Text, icons, images.** DirectWrite measures AND rasterizes (uniform line spacing on the
  style's grid with the face's ascent+descent centred, as CoreText is placed by hand; LINEAR
  coverage through custom rendering params so a glyph weighs the same as on the Mac), Direct2D
  fills and strokes icon paths, WIC decodes images to straight RGBA — all through hand-numbered
  vtable slots (`Com.Method`), the Windows twin of `objc_msgSend`, with every slot exercised by
  `WindowsShellTests` against the real system. The Studio screenshot came out of it on the first
  run, Segoe UI and Cascadia Mono in place.
- **Input.** Mouse with capture, wheel lines from the system, keys as DOM names (Ctrl IS
  `KeyModifiers.Command`, the ⌘K/Ctrl+K idiom; the Windows key is nobody's), `WM_CHAR` text with
  surrogate pairs, IME composition through `WM_IME_*` with the candidate window anchored at the
  caret and the context associated only while a field holds focus.
- **Capabilities.** `IFileDialogs` (the Common Item Dialog), `IWorkspace`
  (`SHOpenFolderAndSelectItems`, `ShellExecuteEx`, association queries), `IPhotoLibrary` (the
  picker IS the grant), `ITextClipboard`, `IAppStorage` (the registry under the app's own
  Company\Product), `ISecretStore` (DPAPI files — the Credential Manager caps a blob at 2,560 bytes,
  which a refresh token can pass), `INetworkStatus` (the connectivity hint), `IDeepLinks` (per-user
  scheme registration from `builder.Bundle.UrlScheme`, the launch argument, `WM_COPYDATA`
  forwarding to the instance already running). Biometrics, location and camera report themselves
  Unavailable: they are WinRT, and the shell does not speak WinRT yet.
- **SDK.** `Sdk.props` picks the desktop shell by HOST OS — the same csproj opens an NSWindow on a
  Mac and an HWND on Windows, and nobody names either. `Sdk.targets` turns a Windows desktop head
  into a `WinExe` (no console window behind the app; the runner attaches to the parent's so
  `dotnet run` still prints) and embeds `Assets/AppIcon` as the executable's `.ico` (eqicon
  `--windows`).
- **Accessibility (#310).** UI Automation reads the same semantics tree the Mac, iOS and Android
  bridges read: the window answers `WM_GETOBJECT` with a fragment root, and every node is an element
  of its own, a direct child of the root, with its control type pinned beside the other three
  targets' words in `NativeRole`. Patterns follow Chromium's Windows provider, so a check is Toggle
  and never Invoke beside it and a reader is never handed two ways to press one thing; focus moves,
  each pattern's state and the live regions (`UiaRaiseNotificationEvent`, polite or assertive) are
  raised after the frame that changed them, and only once a reader has asked and still listens. The
  providers are .NET's own `ComWrappers` over hand-written vtables, as the shell's DirectWrite is,
  and they answer on the window's thread (`ProviderOptions_UseComThreading`), so a reader never
  races the frame; the `Main` the SDK writes is `[STAThread]` for it, since .NET puts one that
  declares nothing in the multithreaded apartment. `UiaClientTests` asks UI Automation itself, from a second apartment, what it
  reads in a real window: the names, the control types, the patterns, a toggle that goes through,
  the element at a point, and a focus that lands.

**Owed:** Narrator heard on the wallet sample's desktop head by a person, beside the test that asks
UI Automation; the IME verified with a real input method rather than by reading; the Vulkan path on
a real GPU; and Linux, which stays post-M5 as the engine plan decided. This track's rule is
unchanged: nothing new re-couples to a platform — every OS call behind a capability or a shell seam.

## Sequencing

```
W5 (packaging)  ──────────────►  smallest independent; unblocks TCC/notifications/updates
W1 (engine)     ──────────────►  sector SHIPPED (0.2.0-preview.45, consumer-proven); polygon decision waits on W2's blob benchmark
W2 (framework)  ──────────────►  after W1's first shape lands (shares the golden harness)
W3 (primitives) ──────────────►  with W2 (pointer events ride the same host loop work)
W4 (shell)      ──── partial early (file dialogs + deep links), rest after W5
```

## First-contact friction ledger (consumer reports)

What tripped a fresh consumer on their FIRST build — none blocking, all resolved at the call
site. Recorded because each cost someone a build cycle, and the fix (rename, new API, doc line,
editor suggestion) is a decision, not an oversight. Newest first.

- **`IWorkspace.OpenUrl` handed every scheme to the system** (2026-09-05, OS Cleaner on adopting
  0.2.0-preview.49; RESOLVED). The consumer kept its own `/usr/bin/open` strategy rather than adopt
  the capability, because that strategy is where its `http`/`https` filter lives — the licensing
  site's URL and the release feed's arrive from outside and pass through that one door and no other
  — and `OpenUrl` had no door at all: `open` obeys any scheme registered on the machine, a `file://`
  opens a folder or launches what it names, and some schemes execute. Their words: "se o OpenUrl
  vier a recusar esquemas fora de http/https por omissão, aí a troca paga-se." It does now.
  `OpenUrlPolicy` (Primitives) is the one rule every realization applies before a URL reaches the
  platform: `http`, `https`, every scheme the app declared with `builder.Bundle.UrlScheme(…)` — the
  SDK knows those, nobody says them twice — and what `builder.Workspace.Opens(…)` added
  (`OpensMail()`, `OpensPhone()`, `OpensMessages()`, or a name). A refused URL answers `false`, as
  the system does for a scheme nothing claims, and the realization logs the scheme and the one line
  that opens it; it is not an exception, because the policy exists for URLs the app did not write
  and a hostile link must not need a try/catch. `CanOpen` applies the same policy, so a gated button
  disappears for exactly the links `OpenUrl` refuses. `file` cannot be opted in: `OpenFile` and
  `Reveal` are its typed doors and check what a URL would skip. The consumer's other case — sending
  a person to the Full Disk Access pane, `x-apple.systempreferences:…?Privacy_AllFiles` — is one
  `builder.Workspace.Opens("x-apple.systempreferences")`. On the way, `builder.Bundle.UrlScheme`
  stopped accepting what is not a scheme name (`"acme://"`) — it throws at its own line instead of
  shipping a `CFBundleURLTypes` entry nothing matches.
- **A unified-chrome toolbar knew which corner the window controls were in** (2026-09-05, the
  Windows shell's first run of the Studio; RESOLVED). The sample reserved the traffic lights'
  corner with a `Gap(74)` — a platform fact hard-coded in an app, and on Windows the caption
  buttons sit in the OTHER corner, so "Run sample" opened under the close button. The fix is
  vocabulary, not a wider gap: `SafeEdges.WindowControls` on a `SafeArea` pads the side the SHELL
  reports through `PhotonHost.WindowControlsInsets` (Mac Start = 74, Windows End = 138, zero
  wherever the window has a bar of its own, including the browser). Not part of `SafeEdges.All`:
  only the row that lives in the strip wants it. Pinned by `SafeAreaTests`.
- **Nine fixture tests failed on a Windows checkout for no reason the diff could show** (2026-09-05).
  `core.autocrlf=true` handed the working tree CRLF fixtures and `CodeWriter.AppendLine` wrote CRLF
  on Windows, so generated text and committed pins disagreed byte for byte while looking identical.
  `.gitattributes` now fixes LF in every working tree and the writer emits LF on every host — a
  plist for macOS or TypeScript for bun must not change with the machine that generated it.

- **`ICanvasPainter` is a narrow window onto a display list that has more** (2026-09-03, OS Cleaner
  sunburst + bubbles). Three reports in one day, and the third made the first two into one finding:
  the painter draws no TEXT, takes a colour where the engine takes a PAINT, and draws no TEXTURES.
  Each was met by redesigning around it, and the consumer judged two of the three redesigns better
  — but they were choices made without a choice.
  - *Text* is the deep one. There is no rotated text anywhere in Photon, `Text` included: the raster
    measures an ink box and draws it upright. Giving the painter text is one thing; text along an
    arc needs rotation in the rasterizer, and they are separate tickets so neither hides the other.
  - *Gradient* looked like the cheap one and is NOT, which is worth recording because the wrong
    estimate went out before it was checked. `Paint.Radial` exists and the shader honours it, but
    its ramp starts at the CENTRE (`Sdf.slang`: `t = clamp(distance / radius, 0, 1)`) — there is no
    inner radius, so a two-stop gradient ACROSS a band is not expressible. Extrapolating the stops
    closes the arithmetic and dies on the representation: `Color` is a byte per channel, so the
    extrapolated endpoints saturate exactly when the band is thin, which is every outer ring of a
    sunburst. It needs an inner radius in the radial paint: a shader change with Reference↔Metal↔
    Vulkan parity goldens behind it, W1-sized.
  - *Texture* is decoration and they are content with the approximation.
  - The consumer's own finding on the workaround is the part worth keeping: approximating that
    gradient with TWO concentric bands LIES — the boundary reads as an extra ring, so a uniform disk
    appears to have eight levels when it has four. Five bands is their floor, pinned by a test.

- **`SizeValue` has no Fraction** (2026-08-26, OS Cleaner F1): width proportional to the parent —
  usage/size bars, a common data-app pattern — is done today with `Flexible` weights sharing
  leftover main-axis space: `Row(children: [Flexible(bar, flex: 62), Flexible(track, flex: 38)])`.
  That IS the intended idiom — with an honest wrinkle the same consumer hit: `flex` is an `int`
  clamped to ≥ 1, so a CONTINUOUS fraction (disk usage 0..1) scales first —
  `flex: (int)(fraction * 1000)` — and a 0%/100% side still occupies weight 1 of 1001. Whether
  `SizeKind.Fraction` (or a float weight) earns a slot is open and waits on this pressure
  repeating.
- **`VariantColors.Base` reads as `.Solid` from web-land** (2026-08-26, OS Cleaner F1): the record
  is `Base/OnBase/Pressed/Subtle/OnSubtle` (`ColorToken.cs`) — the `On*` pairing is the Material
  contract, and `Base` is the anchor that pairing names. A rename is a surface decision, not a
  patch; registered, not promised.
- **`Devices/` types live in the ROOT namespace** (2026-08-26, OS Cleaner F1): `using
  eQuantic.UI.Primitives.Devices` fails by design — Primitives is ONE flat namespace and folders
  only organize files. Every capability (`IClock`, `ICamera`, `ILocation`…) is
  `eQuantic.UI.Primitives`.
- **The imperative native samples taught the wrong idiom** (2026-08-26, OS Cleaner F1): the
  canonical authoring surface — factories, no `new` — is injected by BOTH SDKs (web
  `Sdk.props:136`, native `Sdk.props:24`); `samples/DefaultUIDashboard/Screens/DeclarativeScreen.cs`
  is the proof screen. PhotonDesktop's Studio and WalletMobile predate the surface and compose
  primitives imperatively as framework instruments; both now carry a signpost saying so.
- **The `Pressable` factory cannot express accessibility state** (2026-08-26, OS Cleaner F1;
  RESOLVED): the factory mirrored the constructor — `Pressable(child, onPressed)` — and `Label`,
  `Selected` and `PressedBackground` were init-only properties the mirror never reached, so a
  fully declarative screen could not mark a nav item selected or name an icon-only button for
  VoiceOver; the consumer stayed imperative deliberately rather than work around it. The fix
  widened the FACTORY pair, not the constructor: the constructor's trailing slot is where eqc
  lands object initializers (`new Pressable(c, p) { Label = x }` →
  `new Pressable(c, p, { label: x })`), so reshaping it would have broken every emitted
  initializer — the factory tail applies the same properties via an initializer and compiles
  through the existing protocol. Shipped for the three factory-bearing nodes with semantic
  init-only props: `Pressable` (+label, selected, disabled, pressedBackground, expanded), `Link`
  (+label, current — and the vocabulary twin gained the typed `current` the C# side already had),
  `TextEntry` (+label, placeholder, disabled, obscure). Composite/modal machinery (`Role`,
  `Mixed`, `InitialFocus`) stays initializer-only on purpose — it belongs to the components that
  own those patterns. Pinned by `FactorySemanticSurfaceTests` (factory call → rendered ARIA).
  Since #2142 for `TextEntry` and #2143 for `Pressable` and `Link`, each of these is a constructor parameter
  the factory mirrors, `Mixed`, `InitialFocus` and `TreePlace` included, and no node keeps the initializer.
- **`TypeRole.Body` does not exist** (2026-08-25, OS Cleaner F0): the ramp's body rungs are
  `BodyL/BodyM` (the dense-scale work split them). Second and third consumers hit the same
  guess; an editor suggestion for role names is Track I territory.

## What stays fenced, on purpose

- Generic vector paths (the "v2+" fence in the engine plan stands; W1 adds a shape, not a path
  engine).
- General multi-window (the auxiliary panel covers the desktop tray/popover case; a full
  multi-window story waits for a consumer that needs it).
- The Linux shell (W6) — Windows landed its first slice on 2026-09-05; Linux waits for a consumer.

## Acceptance, per workstream

- W1: golden parity Reference↔Metal↔Vulkan for the new commands, like every command before them.
- W2: a fixed-t golden of a mid-flight transition (determinism is the contract), and a
  threading test that publishes from a worker through `IUiDispatcher`.
- W3: a canvas sample whose polar hit-test is app arithmetic; pointer events golden-tested by
  coordinates.
- W4: each seam behind a capability with the macOS implementation registered, VoiceOver intact.
- W5: a notarized, stapled bundle from `dotnet publish` in CI, installed and relaunched by the
  minimal updater — the test the consumer's Electron never managed.
