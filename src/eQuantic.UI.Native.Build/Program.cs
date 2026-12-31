using System.Reflection;
using System.Runtime.Loader;
using eQuantic.UI.Build;
using eQuantic.UI.Codegen;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Primitives;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

// eqicon — the app's icon, into the catalog its platform installs from.
//
// The SOURCE can be either: a `.cs` declaring an IAppIcon, which is rendered here by the same
// engine that draws the app, or a `.png` a designer produced. A real brand mark comes from a
// designer and pretending otherwise would be dogma; what the framework owes an app author is that
// neither path makes them hand-write an asset catalog, a Contents.json or a manifest key.
//
// The C# path compiles the icon file ON ITS OWN, against the vocabulary and nothing else — the
// app's own assembly may target a device this build machine cannot load, and an icon has no
// business reaching into the app anyway.
//
//   eqicon --source <file[;file]> [--out <catalog-dir>] [--web <dir> --app <name>]
//          [--android <res-dir>] [--macos <file.icns>] [--size 1024] [--name AppIcon]
//
// `--out` writes the platform's asset catalog; `--web` writes what a browser asks for — the
// manifest's install icons, the one iOS Safari pins, the one in the tab. Same source, both ways:
// an app states its icon ONCE and it appears everywhere it belongs.

// `capabilities` — the Apple manifest keys for what the app declared: the sentence behind each
// permission, and the URL schemes that open it. Read off the compiled assembly, where the generator
// put them; written where the SDK hands them to Apple's packaging.
if (args.Length > 0 && args[0] == "entitlements") return Entitlements(args);

// `queries` — the links an Android app may ask the system about: the web's, and what the app
// opened with builder.Workspace.Opens…, as the manifest fragment the Android build merges.
if (args.Length > 0 && args[0] == "queries") return Queries(args);

// `lists` — the lists of an iPhone's manifest that the app declares in C# and its own Info.plist holds
// too, put together: Apple's packaging takes each whole from the last manifest it merges.
if (args.Length > 0 && args[0] == "lists") return Lists(args);

// `fetch-fonts` — the families the app declares from Google Fonts with `[assembly: GoogleFont(…)]`,
// fetched, pinned in fonts.lock.json and kept in the folder the SDK embeds them from, BEFORE the app
// compiles, so the catalog `fonts` writes next carries them as it carries a face under Assets.
if (args.Length > 0 && args[0] == "fetch-fonts") return await FetchFonts(args);

if (args.Length > 0 && args[0] == "capabilities")
{
    string? Arg(string flag)
    {
        var index = Array.IndexOf(args, flag);
        return index >= 0 && args.Length > index + 1 ? args[index + 1].Trim() : null;
    }

    var appAssembly = Arg("--assembly");
    var plist = Arg("--plist");
    if (appAssembly is null || plist is null)
    {
        Console.Error.WriteLine("Usage: eqicon capabilities --assembly <app.dll> --plist <out.plist> [--facts <out.plist>] [--id <app identifier>]");
        return 1;
    }

    if (!File.Exists(appAssembly)) return 0;      // nothing built yet; the build will come back
    var wrote = CapabilityManifest.Write(appAssembly, plist, Arg("--id"));
    Console.WriteLine(wrote
        ? $"eqicon: wrote {WrittenPath.OnALine(plist)}"
        : "eqicon: no device capabilities or URL schemes declared");
    // And what the app stated about itself by name, in a file the build merges after every other.
    if (Arg("--facts") is { } facts && PhoneFactManifest.Write(appAssembly, facts))
        Console.WriteLine($"eqicon: wrote {WrittenPath.OnALine(facts)}");
    return 0;
}

// The families an app declares from Google Fonts: read from the files that mention them, then fetched,
// pinned and kept (GoogleFontFetch). Every error is one MSBuild line, against the declaration or the lock.
static async Task<int> FetchFonts(string[] args)
{
    string? Arg(string flag)
    {
        var index = Array.IndexOf(args, flag);
        return index >= 0 && args.Length > index + 1 ? args[index + 1].Trim() : null;
    }

    var sources = Arg("--sources");
    var lockPath = Arg("--lock");
    var store = Arg("--store");
    var directory = Arg("--dir");
    if (sources is null || lockPath is null || store is null || directory is null)
    {
        Console.Error.WriteLine("Usage: eqicon fetch-fonts --sources <the source files that mention GoogleFont, a line each> --lock <fonts.lock.json> --store <the project's folder of fetched files> --dir <the folder this build embeds them from> [--symbols <a,b>]");
        return 1;
    }

    var paths = File.Exists(sources) ? File.ReadAllLines(sources).Where(line => line.Length > 0).ToList() : [];
    var symbols = Arg("--symbols")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
    var (declarations, unreadable) = GoogleFontDeclarations.Read(paths, symbols);
    foreach (var error in unreadable) Console.WriteLine(error);
    if (unreadable.Count > 0) return 1;

    var errors = await GoogleFontFetch.FetchAsync(declarations, lockPath, store, directory, GoogleFonts.OverTheNetwork());
    foreach (var error in errors) Console.WriteLine(error);
    if (errors.Count > 0) return 1;
    if (declarations.Count > 0)
        Console.WriteLine($"eqicon: {declarations.Count} famil{(declarations.Count == 1 ? "y" : "ies")} from Google Fonts → {WrittenPath.OnALine(directory)}");
    return 0;
}

// The RELEASE half of the same idea: what the app needs the SYSTEM to permit, read from
// `[assembly: PhotonEntitlement(…)]` and written where codesign can be handed it.
static int Entitlements(string[] args)
{
    string? Arg(string flag)
    {
        var index = Array.IndexOf(args, flag);
        return index >= 0 && args.Length > index + 1 ? args[index + 1].Trim() : null;
    }

    var appAssembly = Arg("--assembly");
    var plist = Arg("--plist");
    if (appAssembly is null || plist is null)
    {
        Console.Error.WriteLine("Usage: eqicon entitlements --assembly <app.dll> --plist <out.entitlements>");
        return 1;
    }

    if (!File.Exists(appAssembly)) return 0;      // nothing built yet; the build will come back
    var required = (Arg("--also") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries
        | StringSplitOptions.TrimEntries);
    var written = EntitlementsManifest.Write(appAssembly, plist, required);
    Console.WriteLine(written.Count > 0
        ? $"eqicon: wrote {WrittenPath.OnALine(plist)}"
        : "eqicon: no entitlements declared");

    // EQ4003 — a declaration the signature about to be produced will not consult.
    //
    // WHICH KEYS is a question about Apple's families, so it is asked here, of the vocabulary that
    // already names them, rather than by a condition in the SDK's targets that nothing could test.
    // Only the hardened runtime's own exceptions qualify: they exist to relax protections the
    // hardened runtime imposes, so without it they relax nothing. The App Sandbox's permissions are
    // NOT in this set — their gate is the sandbox, which an ad-hoc signature enforces perfectly
    // well, and reporting them here is what made the warning this replaced wrong about the one
    // sample that triggered it.
    //
    // WHICH BUILD is a question about configuration, so the SDK answers it and passes the answer —
    // and an EMPTY answer is an ordinary development build, which never asked for the hardened
    // runtime, cannot be blamed for not having it, and is the case the previous warning fired on
    // every single time.
    //
    // MIRRORING THE SDK'S OWN QUESTION, rather than testing for the word "false". `Sdk.targets`
    // signs with `--options runtime` when and only when EqHardenedRuntime is `true`, compared
    // the MSBuild way — case-insensitively — so EVERY other non-empty value is a build with the
    // hardened runtime off. `False` is one (measured: flags=0x2(adhoc), no `runtime` flag), and so
    // are `off`, `0`, and `ture`. A test for the word would have covered the spellings of "false"
    // and missed the TYPO, which is the one case where the developer believes they turned it on.
    // Empty is not in the set: that is an ordinary development build that never asked.
    var hardened = Arg("--hardened");
    if (!string.IsNullOrEmpty(hardened)
        && !string.Equals(hardened, "true", StringComparison.OrdinalIgnoreCase))
    {
        // Over everything the file will carry rather than the app's own half: `--also` is empty
        // whenever hardening is off, so the two are the same list here, and a message phrased about
        // the SIGNATURE stays true if that ever stops holding.
        var ineffective = written.Where(PhotonEntitlements.IsHardenedRuntimeException).ToList();
        if (ineffective.Count > 0)
        {
            // QUOTING WHAT WAS WRITTEN, because the value is half the diagnosis: `false` is a
            // decision to revisit and `ture` is a typo, and only the developer's own text tells
            // them apart. Note what this does NOT advise: EqSigningIdentity turns hardening
            // on only where the property is EMPTY, so recommending it here would be the unreachable
            // advice the warning this replaced gave.
            var one = ineffective.Count == 1;
            Console.WriteLine(
                $"eqicon : warning EQ4003: {string.Join(", ", ineffective)} will be signed into this "
                + $"app, and only the hardened runtime consults {(one ? "that key" : "those keys")} — "
                + $"EqHardenedRuntime is '{hardened}' and only 'true' turns it on, so the "
                + $"system will ignore {(one ? "it" : "them")}. Set EqHardenedRuntime=true, or "
                + $"drop the {(one ? "declaration" : "declarations")}.");
        }
    }

    return 0;
}

// The links an Android app may ASK the system about, as the manifest fragment its build merges.
static int Queries(string[] args)
{
    string? Arg(string flag)
    {
        var index = Array.IndexOf(args, flag);
        return index >= 0 && args.Length > index + 1 ? args[index + 1].Trim() : null;
    }

    var appAssembly = Arg("--assembly");
    var manifest = Arg("--manifest");
    if (appAssembly is null || manifest is null)
    {
        Console.Error.WriteLine("Usage: eqicon queries --assembly <app.dll> --manifest <out.xml>");
        return 1;
    }

    if (!File.Exists(appAssembly)) return 0;      // nothing built yet; the build will come back
    AndroidQueries.Write(appAssembly, manifest);
    Console.WriteLine($"eqicon: wrote {WrittenPath.OnALine(manifest)}");
    return 0;
}

static int Lists(string[] args)
{
    string[] Given(string flag) => [.. args.Zip(args.Skip(1)).Where(pair => pair.First == flag).Select(pair => pair.Second.Trim())];

    if (Given("--compiled") is not [var compiled] || Given("--plist") is not [var plist])
    {
        Console.Error.WriteLine("Usage: eqicon lists --compiled <manifest.xml> --declared <in.plist> [--declared <in.plist>…] --plist <out.plist>");
        return 1;
    }

    if (ManifestLists.Write(compiled, Given("--declared"), plist)) Console.WriteLine($"eqicon: wrote {WrittenPath.OnALine(plist)}");
    return 0;
}

// `vectors` — the app's `Assets/**/*.svg`, as one C# class of drawing data. A browser cannot read
// a file and a phone should not carry its artwork twice, so the reading happens HERE and what the
// app compiles against is a typed member per file.
if (args.Length > 0 && args[0] == "vectors")
{
    string? Arg(string flag)
    {
        var index = Array.IndexOf(args, flag);
        return index >= 0 && args.Length > index + 1 ? args[index + 1].Trim() : null;
    }

    var assets = Arg("--assets");
    var output = Arg("--out");
    var ns = Arg("--namespace");
    if (assets is null || output is null || ns is null)
    {
        Console.Error.WriteLine("Usage: eqicon vectors --assets <dir> --out <file.g.cs> --namespace <ns>");
        return 1;
    }

    var count = VectorCatalog.Write(assets, output, ns, Console.Error);
    if (count > 0) Console.WriteLine($"eqicon: {count} drawing(s) → {WrittenPath.OnALine(output)}");
    return 0;
}

// `images` — the pictures under the web root, as one C# class with an ImageSource per file (#682): the address the server
// answers it at and the size its header states, which layout needs before the file arrives.
if (args.Length > 0 && args[0] == "images")
{
    string? Arg(string flag)
    {
        var index = Array.IndexOf(args, flag);
        return index >= 0 && args.Length > index + 1 ? args[index + 1].Trim() : null;
    }

    var webRoot = Arg("--web-root");
    var output = Arg("--out");
    var ns = Arg("--namespace");
    var basePath = Arg("--base");
    if (webRoot is null || output is null || ns is null || basePath is null)
    {
        Console.Error.WriteLine("Usage: eqicon images --web-root <dir> --base <path it is served under> --out <file.g.cs> --namespace <ns> "
            + "[--unpublished <a file with a path a line>]");
        return 1;
    }

    // The files the project took out of its content. An empty list is no file: MSBuild writes none.
    var unpublished = Arg("--unpublished") is { } left && File.Exists(left) ? File.ReadAllLines(left) : [];
    var count = ImageCatalog.Write(webRoot, output, ns, basePath, Console.Out, unpublished);
    if (count > 0) Console.WriteLine($"eqicon: {count} picture(s) → {output}");
    return 0;
}

// `fonts` — the app's font files, as one C# class with a FontFamily per family. The SDK embeds the
// files and hands over each one's path and resource name, two lines a file (FontCatalog.ReadList), and
// every other fact a family needs is read from the files here.
if (args.Length > 0 && args[0] == "fonts")
{
    string? Arg(string flag)
    {
        var index = Array.IndexOf(args, flag);
        return index >= 0 && args.Length > index + 1 ? args[index + 1].Trim() : null;
    }

    var list = Arg("--list");
    var fontAssembly = Arg("--assembly");
    var output = Arg("--out");
    var ns = Arg("--namespace");
    if (list is null || fontAssembly is null || output is null || ns is null)
    {
        Console.Error.WriteLine("Usage: eqicon fonts --list <a path and a resource name, a line each> --assembly <name> --out <file.g.cs> --namespace <ns>");
        return 1;
    }

    IReadOnlyList<FontCatalog.Source> files;
    try
    {
        files = FontCatalog.ReadList(list);
    }
    catch (Exception exception) when (exception is IOException or InvalidDataException)
    {
        Console.Error.WriteLine($"eqicon: {WrittenPath.OnALine(exception.Message)}.");
        return 1;
    }
    var (families, errors) = FontCatalog.Write(files, fontAssembly, output, ns, Console.Error);
    foreach (var error in errors) Console.WriteLine(error);
    if (errors.Count > 0) return 1;
    if (families > 0) Console.WriteLine($"eqicon: {families} font famil{(families == 1 ? "y" : "ies")} → {WrittenPath.OnALine(output)}");
    return 0;
}

// `bundle` — the macOS .app around a built head. A separate verb because it is a different job
// from deriving artwork, and the SDK calls it with what the project already knows.
if (args.Length > 0 && args[0] == "bundle")
{
    string? Arg(string flag)
    {
        var index = Array.IndexOf(args, flag);
        return index >= 0 && args.Length > index + 1 ? args[index + 1].Trim() : null;
    }

    var bundle = Arg("--app");
    var executable = Arg("--exec");
    // The id is the SDK's to choose (EqAppId.targets): one made here would be a second default.
    var id = Arg("--id");
    if (bundle is null || executable is null || string.IsNullOrEmpty(id))
    {
        Console.Error.WriteLine("Usage: eqicon bundle --app <Name.app> --exec <executable> --id <bundle id> "
            + "[--name <display>] [--version <x.y.z>] [--icns <file>] "
            + "[--payload <dir> [--exclude <dir>]]");
        return 1;
    }

    var declaredVersion = Arg("--version") ?? "1.0.0";
    MacAppBundle.Write(bundle, executable,
        Arg("--name") ?? executable,
        id,
        declaredVersion,
        Arg("--icns"),
        Arg("--capabilities"));

    // Said once, where it is actionable: Apple's version is one to three integers, and a .NET
    // prerelease version is not that. Trimming it silently would mean the app reports a version
    // nobody chose; the alternative — passing it through — is a bundle notarization refuses.
    if (MacAppBundle.AppleVersion(declaredVersion) is var apple && apple != declaredVersion)
    {
        Console.WriteLine($"eqicon: the bundle version is {apple} — Apple accepts one to three "
            + $"integers, so the rest of \"{declaredVersion}\" cannot travel in the plist.");
    }

    // The payload — what the app needs to RUN — when the caller says where it is. Optional so the
    // verb still writes a bundle SHELL for anything that fills it another way; the SDK always
    // passes it, because deciding what belongs inside is the half that cannot live in a glob.
    if (Arg("--payload") is { } payload)
    {
        var excluded = args
            .Select((value, index) => (value, index))
            .Where(entry => entry.value == "--exclude" && args.Length > entry.index + 1)
            .Select(entry => args[entry.index + 1])
            .ToArray();
        var copied = MacAppPayload.Populate(payload, bundle, excluded);
        Console.WriteLine($"eqicon: wrote {WrittenPath.OnALine(bundle)} ({copied} file(s))");
    }
    else
    {
        Console.WriteLine($"eqicon: wrote {WrittenPath.OnALine(bundle)}");
    }

    return 0;
}

var options = ParseArgs(args);
if (options is null)
{
    Console.Error.WriteLine("Usage: eqicon --source <file[;file]> [--using <using>]... [--out <dir>] [--web <dir> --app <name>] "
        + "[--android <res-dir>] [--macos <file.icns>] [--windows <file.ico>] [--size 1024] [--name AppIcon]");
    return 1;
}

var (sources, usings, outDir, webDir, androidDir, macIcns, windowsIco, appName, size, name) = options.Value;

// Nothing to do when every output is already newer than the icon — the SDK calls this on each
// build, and rasterizing a megapixel to produce identical bytes is a build nobody wants. EVERY
// output, not one of them: a check that watches a single file calls a half-written set finished.
// The manifest is read too: one an earlier version wrote is newer than the icon and may name the
// folder as the disk does not.
if (UpToDate(sources, Outputs(outDir, webDir, androidDir, macIcns, windowsIco, name))
    && (outDir is null || File.ReadAllText(ManifestPath(outDir, name)) == Manifest(outDir, name))) return 0;

// A PNG needs no rendering: the artwork already exists and the platform's ceremony is what we owe.
if (sources.FirstOrDefault(s => s.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) is { } artwork)
{
    if (!File.Exists(artwork))
    {
        Console.Error.WriteLine($"eqicon: {WrittenPath.OnALine(artwork)} does not exist.");
        return 1;
    }

    var (width, height) = PngSize(artwork);
    if (width != (int)size || height != (int)size)
    {
        Console.Error.WriteLine(
            $"eqicon: {WrittenPath.OnALine(Path.GetFileName(artwork))} is {width}x{height}; the catalog declares {size}x{size}. "
            + "Give the icon at that size — every smaller one is derived from it.");
        return 1;
    }

    // An iOS icon must be OPAQUE — one with an alpha channel installs as a blank tile, silently,
    // which is a whole afternoon to work out. Designers export with transparency all the time, so
    // the framework flattens it rather than sending the file back.
    var (_, _, pixels) = PngCodec.Decode(File.ReadAllBytes(artwork));
    var transparent = false;
    for (var i = 3; i < pixels.Length; i += 4)
    {
        if (pixels[i] == 255) continue;
        transparent = true;
        var alpha = pixels[i] / 255f;
        for (var channel = i - 3; channel < i; channel++)
            pixels[channel] = (byte)(pixels[channel] * alpha + 255 * (1 - alpha));
        pixels[i] = 255;
    }

    Emit(outDir, webDir, androidDir, macIcns, windowsIco, appName, name, width, pixels);
    Console.WriteLine(WrittenPath.OnALine($"eqicon: wrote {Where(outDir, webDir, androidDir, macIcns, windowsIco)} from {Path.GetFileName(artwork)}")
        + (transparent ? " (flattened onto white — iOS icons cannot be transparent)" : ""));
    return 0;
}

var trees = sources
    .Where(File.Exists)
    .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), path: path))
    .ToArray();
if (trees.Length == 0)
{
    Console.Error.WriteLine($"eqicon: no icon source found ({WrittenPath.OnALine(string.Join(";", sources))}).");
    return 1;
}

// The icon may only speak the VOCABULARY — that is the contract on IAppIcon — and the vocabulary
// ships beside this tool. Resolving from here rather than from the app's own reference list keeps
// the icon buildable before the app's project references have been built at all.
var references = IconCompilation.ReferencesIn(
    [AppContext.BaseDirectory, Path.GetDirectoryName(typeof(object).Assembly.Location)!]);

// The usings the APP compiles with (#1240), which the SDK hands over as its `Using` items, so the icon
// is written like any other file of the app: `Box(...)` is the factory there, and without them the
// same line named the vocabulary's type and failed here alone. One that names nothing the vocabulary
// has (the web host's ASP.NET namespaces) is dropped, since the icon could not use it anyway.
var compilation = IconCompilation.Create(trees, usings, references);

using var image = new MemoryStream();
var emitted = compilation.Emit(image);
if (!emitted.Success)
{
    foreach (var diagnostic in emitted.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error))
        Console.Error.WriteLine($"eqicon: {WrittenPath.OnALine(diagnostic.ToString())}");
    return 1;
}

image.Position = 0;
// The icon assembly is loaded into THIS process, so its vocabulary types have to be the ones
// already here — a second copy would make `is IAppIcon` false against an identical interface.
var assembly = AssemblyLoadContext.Default.LoadFromStream(image);
var iconType = assembly.GetTypes().FirstOrDefault(t =>
    !t.IsAbstract && t.IsClass && typeof(IAppIcon).IsAssignableFrom(t));
if (iconType is null)
{
    Console.Error.WriteLine("eqicon: no IAppIcon implementation in the icon source.");
    return 1;
}

var icon = (IAppIcon)Activator.CreateInstance(iconType)!;

// Real glyphs where the platform can give them. An icon with a letter in it is the common case, and
// a placeholder box would ship silently.
ITextMeasurer? measurer = null;
if (OperatingSystem.IsMacOS())
{
    try { measurer = new eQuantic.UI.Native.Shell.Apple.CoreTextService(); }
    catch (DllNotFoundException) { }
    catch (EntryPointNotFoundException) { }
}
else if (OperatingSystem.IsWindows())
{
    try { measurer = new eQuantic.UI.Native.Shell.Windows.Graphics.DirectWriteTextService(); }
    catch (DllNotFoundException) { }
    catch (InvalidOperationException) { }
}

// The icon is DESIGNED in dp, like every other tree, and rasterized at whatever density the
// platform asks for — the same relationship a phone screen has with its own scale factor. Without
// that the author would be picking type sizes against a 1024-unit canvas, which is nobody's idea
// of designing an icon.
var theme = PhotonTheme.Instance;
var rgba = Rasterize(icon.Build(new ComponentContext(theme), AppIconUse.Launcher), (int)size);
// A home screen composites the icon against whatever it is showing, so alpha is not ours to keep.
for (var i = 3; i < rgba.Length; i += 4) rgba[i] = 255;

// The small cut keeps its transparency: it stands on a tab, which shows through it. 256 is four
// times the largest size it is drawn at, so every size of it is a reduction. An icon with one
// artwork answers Small with the launcher's square, which is opaque already. Only the web set has a
// tab, so a native icon draws none.
const int smallSize = 256;
(int, byte[])? small = webDir is null
    ? null
    : (smallSize, Rasterize(icon.Build(new ComponentContext(theme), AppIconUse.Small), smallSize, transparent: true));

Emit(outDir, webDir, androidDir, macIcns, windowsIco, appName, name, (int)size, rgba, small);
Console.WriteLine(WrittenPath.OnALine($"eqicon: wrote {Where(outDir, webDir, androidDir, macIcns, windowsIco)} from {iconType.FullName}"));
return 0;

// A tree as the icon draws it: on a 64dp canvas, at `pixels` square, straight alpha, on the theme's
// background or, for a cut that keeps its transparency, on nothing.
byte[] Rasterize(VisualNode root, int pixels, bool transparent = false)
{
    const float canvas = 64f;
    // No person's system stands behind an icon, so it states all four itself (#499): light, as designed,
    // at the type's own size, and with its motion at rest, which is the one picture an icon is.
    var settings = new SystemSettings
    {
        Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = true, TypeScale = TypeScale.None,
    };
    var host = new PhotonHost(root, theme, settings, canvas, canvas, measurer)
    {
        TextRasterizer = measurer as ITextRasterizer,
        // Vectors in plain C#, on every machine (#1240): with no rasterizer a Drawing or an Icon is
        // the engine's placeholder box, and the platform ones exist on macOS and Windows only, while
        // every container image is built on Linux. One rasterizer everywhere also makes the icon the
        // same bytes on the machine that builds a release as on the one it was drawn on.
        IconRasterizer = new PortableIconRasterizer(),
        RenderScale = pixels / canvas,
        Backdrop = transparent ? Color.Transparent : null,
    };

    var builder = new DisplayListBuilder();
    host.RenderFrame(builder);
    using var backend = new ReferenceBackend();
    using var surface = backend.CreateSurface(pixels, pixels);
    backend.Render(builder.Build(), surface);

    var image = new byte[pixels * pixels * 4];
    surface.ReadPixelsSrgb(image);
    return image;
}

// Everything this invocation is responsible for producing.
static IEnumerable<string> Outputs(string? outDir, string? webDir, string? androidDir, string? macIcns,
    string? windowsIco, string name)
{
    if (outDir is not null) yield return Path.Combine(outDir, $"{name}.appiconset", $"{name}.png");
    if (outDir is not null) yield return Path.Combine(outDir, $"{name}.appiconset", "Contents.json");
    if (outDir is not null) yield return ManifestPath(outDir, name);
    if (androidDir is not null)
        foreach (var file in AndroidIcons.Files(androidDir)) yield return file;
    if (macIcns is not null) yield return macIcns;
    if (windowsIco is not null) yield return windowsIco;
    if (webDir is null) yield break;
    yield return Path.Combine(webDir, "icon-512.png");
    yield return Path.Combine(webDir, "icon-192.png");
    yield return Path.Combine(webDir, "apple-touch-icon.png");
    yield return Path.Combine(webDir, "favicon.ico");
    yield return Path.Combine(webDir, "site.webmanifest");
}

static bool UpToDate(string[] sources, IEnumerable<string> outputs)
{
    var newest = sources.Where(File.Exists).Select(File.GetLastWriteTimeUtc).DefaultIfEmpty().Max();
    return outputs.All(output => File.Exists(output) && File.GetLastWriteTimeUtc(output) >= newest);
}

// Writes whichever outputs this invocation asked for — a catalog, a web set, or both.
static void Emit(string? outDir, string? webDir, string? androidDir, string? macIcns, string? windowsIco,
    string appName, string name, int size, byte[] rgba, (int Size, byte[] Rgba)? small = null)
{
    if (outDir is not null)
        WriteCatalog(outDir, name, () =>
            File.WriteAllBytes(Path.Combine(outDir, $"{name}.appiconset", $"{name}.png"),
                PngCodec.Encode(size, size, rgba)));

    if (webDir is not null) WebIcons.Write(webDir, appName, size, rgba, small);
    if (androidDir is not null) AndroidIcons.Write(androidDir, size, rgba);
    if (macIcns is not null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(macIcns)!);
        MacIcons.Write(macIcns, size, rgba);
    }
    // The executable's own icon on Windows — what the taskbar, the Start menu and Explorer show.
    if (windowsIco is not null) WindowsIcons.Write(windowsIco, size, rgba);
}

static string Where(string? outDir, string? webDir, string? androidDir, string? macIcns, string? windowsIco) =>
    string.Join(" and ", new[] { outDir, webDir, androidDir, macIcns, windowsIco }.Where(d => d is not null));

// The catalog around the artwork: the manifest key, the Contents.json, the file itself.
static void WriteCatalog(string outDir, string name, Action writeArtwork)
{
    var set = Path.Combine(outDir, $"{name}.appiconset");
    Directory.CreateDirectory(set);
    writeArtwork();

    File.WriteAllText(Path.Combine(set, "Contents.json"), JsonWriter.Document(json => json
        .Array("images", images => images.Element(image => image
            .String("filename", $"{name}.png")
            .String("idiom", "universal")
            .String("platform", "ios")
            .String("size", "1024x1024")))
        .Object("info", info => info
            .String("author", "eQuantic.UI")
            .Number("version", 1))));

    File.WriteAllText(ManifestPath(outDir, name), Manifest(outDir, name));
}

static string ManifestPath(string outDir, string name) => Path.Combine(outDir, "..", $"{name}.plist");

// Apple reads the icon's LOCATION from the app manifest rather than from a build property, so
// the tool that writes the catalog writes that too. It compares that text with the path the disk
// gives, letter by letter, so the folder is named as the disk has it: on a Mac the fonts' own
// `obj/equantic` may have made it first, and it is the same folder.
static string Manifest(string outDir, string name)
{
    var folder = new DirectoryInfo(Path.Combine(outDir, "..")).Name;
    var spelled = Directory.GetDirectories(Path.Combine(outDir, "..", "..")).Select(found => Path.GetFileName(found)).ToList();
    if (!spelled.Contains(folder)) folder = spelled.First(name => name.Equals(folder, StringComparison.OrdinalIgnoreCase));
    return PropertyListWriter.Document(plist =>
        plist.String("XSAppIconAssets", $"obj/{folder}/Assets.xcassets/{name}.appiconset"));
}

// Width and height straight out of the PNG header — no decoder needed to check a size.
static (int Width, int Height) PngSize(string path)
{
    var header = new byte[24];
    using var stream = File.OpenRead(path);
    if (stream.Read(header) < 24) return (0, 0);
    return (BitConverter.ToInt32(header.AsSpan(16, 4).ToArray().Reverse().ToArray()),
        BitConverter.ToInt32(header.AsSpan(20, 4).ToArray().Reverse().ToArray()));
}

static (string[] Sources, string[] Usings, string? Out, string? Web, string? Android, string? Mac, string? Windows, string App, float Size, string Name)? ParseArgs(string[] args)
{
    string? Value(string flag)
    {
        var index = Array.IndexOf(args, flag);
        return index >= 0 && args.Length > index + 1 ? args[index + 1].Trim() : null;
    }

    var source = Value("--source");
    var output = Value("--out");
    var web = Value("--web");
    var android = Value("--android");
    var mac = Value("--macos");
    var windows = Value("--windows");
    if (source is null || (output is null && web is null && android is null && mac is null && windows is null)) return null;

    // Every `--using`, in order: the SDK hands one per `Using` item of the app.
    var usings = args.Select((arg, index) => (arg, index))
        .Where(pair => pair.arg == "--using" && pair.index + 1 < args.Length)
        .Select(pair => args[pair.index + 1].Trim())
        .Where(spelling => spelling.Length > 0)
        .ToArray();

    return (source.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        usings, output, web, android, mac, windows, Value("--app") ?? "App",
        float.TryParse(Value("--size"), out var size) ? size : 1024f,
        Value("--name") ?? "AppIcon");
}
