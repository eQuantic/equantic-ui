// The web and Photon draw Cura's azulejo alike (#1938): one golden, two targets.
//
// The scenes are written once, in samples/DefaultUIDashboard/Screens/Azulejo.cs. The native tests draw them through
// Photon's Reference backend into PNGs at a scale of 2 (AzulejoGoldenTests), and Photon is held to those PNGs as to
// every golden. This holds the BROWSER to the same PNGs: it serves the dashboard, opens /azulejo in a headless Chrome
// over the DevTools protocol at a device scale of 2, photographs each scene by its id, and compares.
//
//   fade-probe    a white box under every kind of mask, radial masks centred outside their box included. The page
//                 draws it over black, so the browser's red channel is the mask (the browsers blend sRGB-encoded
//                 values, so white at a over black is a), and the PNG, drawn on nothing, holds it as alpha. Compared at every pixel within 2/255: the browsers draw the
//                 geometry within 0.5 and the stop rules within 0.95 (measured), the Reference within 1.
//   azulejo-hero  the hero's field over Cura's cream, every channel. Within 4/255 at 99% of pixels, the bound the
//                 design recorded while Photon still blended in linear light (#1953): both targets blend the encoded
//                 values now, and Chrome is 0.07% of the pixels beyond 4 and 0.22% beyond 2. At any pixel within the
//                 edge bound below, measured on the antialiased edges of the tile's circles, where two rasterizers
//                 differ.
//   the slabs     azulejo-quote, azulejo-pre-registration and azulejo-get-started, each on the cream, every channel, as
//                 the hero: a faint white over a dark ground, which both targets blend in the same space (#1953). The
//                 goldens Photon drew while it blended in linear light were up to 55/255 from Chrome, 7% to 29% of the
//                 pixels beyond 4. At any pixel within the slab's edge bound, measured on the arc of a slab's rounded
//                 corner.
//
// A scene that does not match fails the run, naming the scene, its worst pixel and where the browser's picture and an
// amplified diff were written.
//
// The sheet's formula scenes (#989, 7.2) are held to their goldens the same way, on /sheet-goldens, in a face as wide on
// both targets as Photon's measurer measures (tests/Shared/ApproximateFace.cs), so what is placed by measured text, a list's
// panel, a hint, a line's end, lands on the same pixels:
//
//   sheet-formula-*   five scenes, the three references' also in the dark (the browser asks for it, as a person's does),
//                     each photographed by its id. The glyphs are masked: every text box, Photon's and the browser's, is
//                     left out of the comparison of pixels, since the Reference backend draws text as bars. The rest is
//                     compared as the hero is, with its own bounds. And the text boxes themselves are compared: the DOM
//                     rect of each run of text against the box Photon laid it in (Goldens/<scene>.text.txt, written
//                     beside the PNG), at the same bound, so a list that stands a few pixels off fails in both its pixels
//                     and its box, named.
//
// What the machine would decide for the browser is stated to it instead (Conditions, below): the pointer, which sets how
// dense the page is, and the rasterizer. The run asks Chrome whether it took both and fails naming the one it did not (#2412).
//
// Every wait on the browser and on the dashboard is bounded and named (#2402): Chrome opening DevTools, its socket, each
// command's answer (a navigation, a capture, a script), a page loading or settling. A wait that runs out fails the run
// naming it and the time it was given, and so does the run's own limit, which a run slow at every wait reaches before
// the CI step's. Each picture is written the moment it is taken, so a run cut short leaves what the browser had drawn.
//
// usage: dotnet run scripts/check-cross-target-goldens.cs [-- --out <dir>] [--url <base>]
//   --url    compare a dashboard already served there instead of starting one
//   --out    where every picture the browser draws goes, with the diff of each that fails (default obj/cross-target-goldens)
//   --self-check   only try the comparison on a picture it must refuse, and a wait on one that never ends, which every
//                  run does first; no browser
// Needs Google Chrome (EQ_CHROME names another one) and the dashboard built (dotnet build samples/DefaultUIDashboard).
#:property PublishAot=false
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

// The device scale both targets draw the scenes at.
const int DeviceScale = 2;
// fade-probe: the mask, at every pixel.
const int ProbeTolerance = 2;
// azulejo-hero: the blending spaces' 3 and the PNG's 1, at 99% of pixels...
const int HeroTolerance = 4;
const double HeroShare = 0.99;
// ...and at any pixel, the antialiased edges of the tile's circles, where two rasterizers differ: the worst measured on
// the first run was 7/255 in Chrome 157 and 5/255 in Firefox 159, on Apple silicon, so 8 leaves one step of rounding to
// the next browser (the design allowed up to 24).
const int HeroEdge = 8;
// ...and a slab's, the arc of its rounded corner, where Chrome's coverage and Photon's differ most near 45 degrees: the
// worst measured was 10/255 in Chrome 157, on the quote's top end corner, so 11 leaves one step of rounding.
const int SlabEdge = 11;
// The sheet's scenes (#989, 7.2), outside the text boxes, as measured on the first run (Chrome 157, Apple silicon, six
// comparisons: five scenes and the first one in the dark):
//   at 99% of pixels within SheetTolerance: the share beyond 4/255 was 0.00% to 0.08% of a scene, and 0.64% of the formula bar's
//     list, whose panel's shadow the two rasterizers blur alike but not identically;
//   at every pixel within SheetEdge, which is the outer corner of an outline (a selection, an editor, a reference's mark):
//     Photon rounds it by a pixel and the browser's border is square, so 158/255 (132/255 in the dark) is the worst, and
//     nothing else was beyond 32/255;
//   those corners are SheetBigShare of a scene's pixels at the most beyond SheetBig: 12 pixels of 777,488 (0.0015%), the
//     scene with three outlines, four corners each, and a share of 0.003% allows one outline more. A reference drawn in
//     another tone, or an outline a pixel off, is far past it;
//   and every text box within TextBoxBound dp of Photon's on each of its numbers: the worst measured was 0.012 dp (a
//     width the browser's layout keeps in sixty-fourths of a pixel), and a list or a hint that stands a pixel off is 0.5 dp at least.
const int SheetTolerance = 4;
const double SheetShare = 0.99;
const int SheetBig = 32;
const double SheetBigShare = 0.00003;
const int SheetEdge = 160;
const double TextBoxBound = 0.25;
// The scenes, each the id of its golden, and the one that is compared in the dark as well.
string[] SheetScenes = ["sheet-formula-three-references", "sheet-formula-pointed-range", "sheet-formula-hint",
    "sheet-formula-list", "sheet-formula-bar-list"];
const string SheetDarkScene = "sheet-formula-three-references";
const string SheetFace = "eQuantic Approximate Face";
// A viewport tall enough for the whole page, so no scroller moves a scene and every scene is on the surface the capture
// reads: a scene past its bottom is photographed as the page's ground, so that is a failure of its own.
const int ViewportWidth = 1600;
const int ViewportHeight = 4000;
// The shadow lists of the design languages (#2482), on /shadows, each held as the hero is, with their own edge bounds.
// Measured in Chrome 159 on an Apple silicon Mac, which draws with Skia's Graphite (a runner's Ganesh was not measured):
//   the scenes a shadow falls outside its box in: no pixel beyond 2/255 (definition 0, drawer 1, fluent 1, material 2),
//     the two targets blurring by the same Gaussian and Chrome by its own approximation of it;
//   the two that draw a hard ring INSIDE a rounded corner: polaris 10/255 to 21/255 (68 to 96 pixels of 69,120: the same
//     Chrome draws its hovered corners two ways from run to run) and the stamp 31/255 (152 of 57,600), all of them on
//     those arcs. Both targets draw the CSS radii; exact area coverage of the stamp's two arcs
//     is within 10/255 of Photon's pixels and within 29/255 of Chrome's, so the difference is Chrome's antialiasing.
const int ShadowEdge = 8;
const int RimEdge = 36;
(string Id, int Edge)[] ShadowScenes = [("shadow-definition", ShadowEdge), ("shadow-polaris", RimEdge),
    ("shadow-drawer", ShadowEdge), ("shadow-fluent", ShadowEdge), ("shadow-material", ShadowEdge),
    ("shadow-stamp", RimEdge)];
// The borders design languages state (#712), on /borders: a browser dashes a line as Photon does in Chrome, whose rule
// Photon draws, and the two antialias a rounded corner each their own way. The fields and the accents hold every pixel to
// the ring's bound. The dashes cannot: a dash or a dot a device pixel further along a curve is a whole pixel apart, as
// Chrome's arcs and Photon's are (worst 255/255, 0.90% of the scene beyond 4/255 on Linux, 2026-12-26), so that scene is
// held by its share of pixels alone, which caught Photon picking the dash rule by the wrong pixels (2.17%).
const int DashEdge = 255;
// A corner that tapers into a side of no width ends in a point, which the two antialias each their own way: 55/255 on 90
// of 168,960 pixels of the four different sides in Chrome on Apple silicon, and 61/255 on 3 pixels in Chrome on Linux
// (481 beyond 4/255, all but 31 of them 5 to 9/255, along the inner edge of the box with no top side). On Apple silicon
// the browser draws those corners as it draws a plain box's of the same border (0/255), so a cut adds nothing.
const int TaperEdge = 64;
// Each scene with the golden it is held to, its own but for the cut-out mirrored by a right-to-left direction (#3011):
// Photon lays out left to right until it mirrors its layout, so its picture of that page is the child at the end.
(string Id, string Golden, int Edge)[] BorderScenes = [("border-fluent-input", "border-fluent-input", RimEdge),
    ("border-material-field", "border-material-field", RimEdge), ("border-dashes", "border-dashes", DashEdge),
    ("border-accents", "border-accents", RimEdge), ("border-cutout", "border-cutout", RimEdge),
    ("border-cutout-end", "border-cutout-end", RimEdge), ("border-cutout-rtl", "border-cutout-end", RimEdge),
    ("border-cutout-bottom", "border-cutout-bottom", RimEdge), ("border-cutout-sides", "border-cutout-sides", TaperEdge)];
// The slabs, each held as the hero is, with its own edge bound.
string[] Slabs = ["azulejo-quote", "azulejo-pre-registration", "azulejo-get-started"];
// The run's own limit, which a run slow at every wait reaches before the CI step's 10 minutes (#2402): the step measured
// 17 to 29 seconds whole on the macOS runner it had until #2412, building this program included, and the longest single
// wait is the dashboard's first answer, 3 minutes.
var RunLimit = TimeSpan.FromMinutes(5);

// What the machine would otherwise decide, stated to Chrome, so the scenes are drawn alike on a Mac with a display and a
// GPU and on a CI runner with neither (#2412). Both were measured on the first Linux run, where six scenes of eleven failed:
//   the pointer      the page is as dense as its pointer asks (a mouse: compact), and a machine with no mouse reports none,
//                    so the lists were set at 13 where the goldens, and a Mac, set them at 11.5;
//   the rasterizer   Chrome rasterizes on the GPU where it has one and in software where it has none, and the software
//                    one covers the arc of a rounded corner up to 58/255 away from the goldens, five times a slab's bound.
//                    SwiftShader is Chrome's own GPU in software, so both machines take the GPU's path. Every scene is then
//                    within its bound on both, the slabs at 7/255 on the Mac, which draws with Skia's Graphite, and at 10/255
//                    on the runner, which draws with its Ganesh.
string[] Conditions =
[
    // A fine pointer that hovers: Blink's PointerType 4 and HoverType 2.
    "--blink-settings=primaryPointerType=4,availablePointerTypes=4,primaryHoverType=2,availableHoverTypes=2",
    "--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist", "--enable-gpu-rasterization",
];

string? url = null;
string? outDir = null;
var selfCheckOnly = false;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--url" when i + 1 < args.Length: url = args[++i].TrimEnd('/'); break;
        case "--out" when i + 1 < args.Length: outDir = Path.GetFullPath(args[++i]); break;
        case "--self-check": selfCheckOnly = true; break;
        default:
            Console.Error.WriteLine($"check-cross-target-goldens: unknown argument {args[i]}");
            return 2;
    }
}

var root = Environment.CurrentDirectory;
while (!File.Exists(Path.Combine(root, "eQuantic.UI.sln")))
    root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("run this from inside the repository");
outDir ??= Path.Combine(root, "obj", "cross-target-goldens");
var goldens = Path.Combine(root, "tests", "eQuantic.UI.Native.Engine.Tests", "Goldens");

var scratch = Directory.CreateTempSubdirectory("cross-target-").FullName;
var serverSaid = new ConcurrentQueue<string>();
Process? server = null;
Process? chrome = null;
Cdp? page = null;
var failures = new List<string>();

// The comparison is tried on the picture it must refuse before it judges the browser's, since an instrument that was
// only ever run on pictures it passes is right in every condition anyone tried and wrong in the one it exists for
// (docs/PROVING.md, 4). The same holds for the waits: one on work that never ends must fail, by name, at its bound.
CheckTheComparisonRefusesAScenePassedByMasking();
await CheckAWaitThatNeverEndsFailsNamed();
if (failures.Count > 0)
{
    foreach (var failure in failures) Console.WriteLine($"::error::{failure}");
    return 1;
}
if (selfCheckOnly)
{
    Console.WriteLine("The comparison refuses a scene whose every pixel is masked, and passes a picture identical to its golden. "
        + "A wait on work that never ends fails at its bound, and at the run's, naming the wait.");
    return 0;
}

var waits = new Waits(RunLimit);
try
{
    // A picture left by an earlier run would pass for one this run took.
    if (Directory.Exists(outDir))
        foreach (var stale in Directory.EnumerateFiles(outDir, "*.png")
            .Where(file => file.EndsWith(".browser.png", StringComparison.Ordinal) || file.EndsWith(".diff.png", StringComparison.Ordinal)))
            File.Delete(stale);

    if (url is null)
    {
        var port = FreePort();
        url = $"http://127.0.0.1:{port}";
        server = Serve(port);
    }
    await WaitForAnswer($"{url}/azulejo", TimeSpan.FromMinutes(3));
    Say($"the dashboard answers at {url}");

    (chrome, page, var devtools) = await OpenBrowser();
    // The viewport's size; its device scale is the one the browser was started with (0 leaves it).
    await page.Send("Emulation.setDeviceMetricsOverride", new { width = ViewportWidth, height = ViewportHeight, deviceScaleFactor = 0, mobile = false },
        "the viewport's size");
    await page.Send("Page.enable", null, "the page's events");
    await page.Send("Page.navigate", new { url = $"{url}/azulejo" }, "the navigation to /azulejo");
    var scenes = string.Join(" && ", new[] { "fade-probe", "azulejo-hero" }.Concat(Slabs)
        .Select(scene => $"!!document.getElementById('{scene}')"));
    await Until(async () => await page.Evaluate($"document.readyState === 'complete' && {scenes}", "whether /azulejo has loaded")
        is JsonValue loaded && loaded.GetValue<bool>(), TimeSpan.FromMinutes(1), "/azulejo to load with every scene");
    // Two frames after the load, so what the page drew is on the surface the capture reads.
    await page.Evaluate("new Promise(done => requestAnimationFrame(() => requestAnimationFrame(() => done(true))))",
        "two frames after /azulejo loaded", awaitPromise: true);
    // The page's density follows the pointer (see Conditions), so a browser that lost the setting fails here and not as
    // lists set in a larger face.
    if (await page.Evaluate("matchMedia('(pointer: fine)').matches", "whether it has a fine pointer")
        is not JsonValue fine || !fine.GetValue<bool>())
        throw new InvalidOperationException("Chrome reports no fine pointer, so the page is at a finger's density and the goldens "
            + "at a mouse's: --blink-settings no longer sets it");
    await RequireGpuPath(devtools);
    Say("/azulejo loaded");

    var probe = await Photograph(page, "fade-probe");
    Compare("fade-probe", probe, Golden("fade-probe"), alpha: true, edge: ProbeTolerance);
    var hero = await Photograph(page, "azulejo-hero");
    Compare("azulejo-hero", hero, Golden("azulejo-hero"), alpha: false, edge: HeroEdge);
    foreach (var slab in Slabs)
        Compare(slab, await Photograph(page, slab), Golden(slab), alpha: false, edge: SlabEdge);

    await CheckShadowScenes();
    await CheckBorderScenes();
    await CheckSheetScenes();
}
catch (Exception ex) when (ex is TimeoutException or InvalidOperationException or HttpRequestException)
{
    failures.Add(ex.Message + (serverSaid.IsEmpty ? "" : $" The server said: {string.Join(" | ", serverSaid.TakeLast(8))}"));
}
finally
{
    if (page is not null) await page.DisposeAsync();
    Stop(chrome);
    Stop(server);
    try { Directory.Delete(scratch, recursive: true); } catch (IOException) { }
}

if (failures.Count == 0) return 0;
foreach (var failure in failures) Console.WriteLine($"::error::{failure}");
return 1;

// ---- the shadows ------------------------------------------------------------------------------

async Task CheckShadowScenes()
{
    await page!.Send("Page.navigate", new { url = $"{url}/shadows" }, "the navigation to /shadows");
    var there = string.Join(" && ", ShadowScenes.Select(scene => $"!!document.getElementById('{scene.Id}')"));
    await Until(async () => await page.Evaluate($"document.readyState === 'complete' && {there}", "whether /shadows has loaded")
        is JsonValue loaded && loaded.GetValue<bool>(), TimeSpan.FromMinutes(1), "/shadows to load with every scene");
    await page.Evaluate("new Promise(done => requestAnimationFrame(() => requestAnimationFrame(() => done(true))))",
        "two frames after /shadows loaded", awaitPromise: true);
    Say("/shadows loaded");
    foreach (var (scene, edge) in ShadowScenes)
        Compare(scene, await Photograph(page, scene), Golden(scene), alpha: false, edge: edge);
}

// ---- the borders ------------------------------------------------------------------------------

async Task CheckBorderScenes()
{
    await page!.Send("Page.navigate", new { url = $"{url}/borders" }, "the navigation to /borders");
    var there = string.Join(" && ", BorderScenes.Select(scene => $"!!document.getElementById('{scene.Id}')"));
    await Until(async () => await page.Evaluate($"document.readyState === 'complete' && {there}", "whether /borders has loaded")
        is JsonValue loaded && loaded.GetValue<bool>(), TimeSpan.FromMinutes(1), "/borders to load with every scene");
    await page.Evaluate("new Promise(done => requestAnimationFrame(() => requestAnimationFrame(() => done(true))))",
        "two frames after /borders loaded", awaitPromise: true);
    Say("/borders loaded");
    foreach (var (scene, golden, edge) in BorderScenes)
        Compare(scene, await Photograph(page, scene), Golden(golden), alpha: false, edge: edge);
}

// ---- the comparison --------------------------------------------------------------------------

Image Golden(string scene)
{
    var path = Path.Combine(goldens, scene + ".png");
    if (!File.Exists(path))
        throw new InvalidOperationException($"{scene}: no golden at {path}. The golden tests write it (EQ_UPDATE_GOLDENS=1).");
    return Png.Decode(File.ReadAllBytes(path));
}

// The scene's element, photographed at its own rectangle. A scene placed on a fraction of a pixel would be compared
// half a pixel off, which says nothing about the mask, so that is a failure of its own. The picture is written as
// <name>.browser.png the moment it is taken, so a run that a later wait cuts short still leaves it.
async Task<Image> Photograph(Cdp cdp, string scene, string? name = null)
{
    name ??= scene;
    var box = (await cdp.Evaluate($"(() => {{ const r = document.getElementById('{scene}').getBoundingClientRect(); return [r.x, r.y, r.width, r.height]; }})()",
            $"the box of {scene}"))!
        .AsArray().Select(v => v!.GetValue<double>()).ToArray();
    if (box.Any(v => Math.Abs(v - Math.Round(v)) > 1e-6))
        throw new InvalidOperationException($"{scene}: the page placed it at ({string.Join(", ", box)}), not on whole pixels");
    if (box[0] < 0 || box[1] < 0 || box[0] + box[2] > ViewportWidth || box[1] + box[3] > ViewportHeight)
        throw new InvalidOperationException($"{scene}: the page placed it at ({string.Join(", ", box)}), past the "
            + $"{ViewportWidth}x{ViewportHeight} viewport the capture reads");
    var shot = await cdp.Send("Page.captureScreenshot", new
    {
        format = "png",
        fromSurface = true,
        clip = new { x = box[0], y = box[1], width = box[2], height = box[3], scale = 1 },
    }, $"the capture of {name}");
    var png = Convert.FromBase64String(shot["data"]!.GetValue<string>());
    Directory.CreateDirectory(outDir);
    var path = Path.Combine(outDir, name + ".browser.png");
    File.WriteAllBytes(path, png);
    Say($"photographed {name}: {path}");
    return Png.Decode(png);
}

// A line of the run's progress, timed from its start, so a log cut short says how far the run got.
void Say(string what) =>
    Console.WriteLine($"[{waits.Elapsed.TotalSeconds.ToString("F1", CultureInfo.InvariantCulture),6}s] {what}");

void Compare(string scene, Image web, Image golden, bool alpha, int edge, bool[]? ignored = null,
    int tolerance = HeroTolerance, double share = HeroShare, int big = 0, double bigShare = 0)
{
    if ((web.Width, web.Height) != (golden.Width, golden.Height))
    {
        failures.Add($"{scene}: the browser drew {web.Width}x{web.Height}, the golden is {golden.Width}x{golden.Height}");
        return;
    }

    var worst = 0;
    var worstAt = 0;
    var beyond = 0;
    var beyondBig = 0;
    var compared = 0;
    var diff = new byte[web.Rgba.Length];
    for (var i = 0; i < web.Rgba.Length; i += 4)
    {
        // A pixel inside a text box is the glyphs', which the Reference draws as bars: left out, and shown as blue.
        if (ignored?[i / 4] == true)
        {
            (diff[i], diff[i + 1], diff[i + 2], diff[i + 3]) = (0, 0, 96, 255);
            continue;
        }
        compared++;
        var d = 0;
        if (alpha)
            d = Math.Abs(web.Rgba[i] - golden.Rgba[i + 3]);
        else
            for (var c = 0; c < 3; c++) d = Math.Max(d, Math.Abs(web.Rgba[i + c] - golden.Rgba[i + c]));
        if (d > worst) (worst, worstAt) = (d, i / 4);
        if (d > (alpha ? ProbeTolerance : tolerance)) beyond++;
        if (big > 0 && d > big) beyondBig++;
        var shown = (byte)Math.Min(255, d * 8);
        (diff[i], diff[i + 1], diff[i + 2], diff[i + 3]) = (shown, shown, shown, 255);
    }

    // A scene with no pixel left to compare was not compared: its share beyond the tolerance is 0 / 0, which is NaN, and
    // every comparison with NaN is false, so it would pass for any picture the browser drew. It fails, by name.
    if (compared == 0)
    {
        failures.Add($"{scene}: every pixel of the {web.Width}x{web.Height} picture is masked, so nothing was compared and the "
            + "scene proves nothing; a mask that covers the whole scene is a defect of the scene or of the mask");
        return;
    }

    var shareBeyond = beyond / (double)compared;
    var (x, y) = (worstAt % web.Width, worstAt / web.Width);
    var said = alpha
        ? $"the mask {web.Rgba[worstAt * 4]} in the browser, {golden.Rgba[worstAt * 4 + 3]} in the golden"
        : $"rgb({web.Rgba[worstAt * 4]}, {web.Rgba[worstAt * 4 + 1]}, {web.Rgba[worstAt * 4 + 2]}) in the browser, "
          + $"rgb({golden.Rgba[worstAt * 4]}, {golden.Rgba[worstAt * 4 + 1]}, {golden.Rgba[worstAt * 4 + 2]}) in the golden";
    var measured = $"{scene}: worst {worst}/255 at ({x}, {y}), {said}; {beyond} of {compared} pixels ({shareBeyond:P2}) beyond "
        + $"{(alpha ? ProbeTolerance : tolerance)}/255"
        + (big > 0 ? $", {beyondBig} ({beyondBig / (double)compared:P3}) beyond {big}/255" : "");

    var fails = alpha ? worst > ProbeTolerance
        : shareBeyond > 1 - share || worst > edge || big > 0 && beyondBig / (double)compared > bigShare;
    if (!fails)
    {
        Console.WriteLine(measured);
        return;
    }

    Directory.CreateDirectory(outDir);
    var webPath = Path.Combine(outDir, scene + ".browser.png");
    var diffPath = Path.Combine(outDir, scene + ".diff.png");
    File.WriteAllBytes(webPath, Png.Encode(web.Width, web.Height, web.Rgba));
    File.WriteAllBytes(diffPath, Png.Encode(web.Width, web.Height, diff));
    var bound = alpha
        ? $"the mask within {ProbeTolerance}/255 at every pixel"
        : $"within {tolerance}/255 at {share:P0} of pixels"
          + (big > 0 ? $", {big}/255 at {1 - bigShare:P3}" : "") + $" and {edge}/255 at any";
    failures.Add($"{measured}, where it must be {bound}. The browser's picture: {webPath}; the diff (x8): {diffPath}");
}

// A scene whose every pixel is masked has nothing to compare, and the comparison must fail it and name it, where it
// passed it (its share beyond the tolerance was 0 / 0, which is NaN, and nothing is greater than NaN). The same
// picture with no mask is the one it must still pass.
void CheckTheComparisonRefusesAScenePassedByMasking()
{
    var picture = new Image(4, 4, new byte[4 * 4 * 4]);
    var masked = new bool[4 * 4];
    Array.Fill(masked, true);

    Compare("self-check: a scene masked whole", picture, picture, alpha: false, edge: HeroEdge, masked);
    var refused = failures.Count == 1 && failures[0].StartsWith("self-check: a scene masked whole:", StringComparison.Ordinal)
        && failures[0].Contains("masked", StringComparison.Ordinal);
    failures.Clear();

    Compare("self-check: a scene drawn as its golden", picture, picture, alpha: false, edge: HeroEdge);
    var passed = failures.Count == 0;
    failures.Clear();

    if (!refused) failures.Add("The comparison passed a scene with every pixel masked, so nothing was compared.");
    if (!passed) failures.Add("The comparison refused a picture identical to its golden.");
}

// A wait on work that never ends fails at its own bound, naming the wait and the time it was given, and at the run's
// limit when that comes first, naming the wait and the limit: one that held instead is the hang this run must never be
// (#2402). The bounds are a tenth of a second here, and the check itself is held to five seconds, so a wait that does
// hang fails this check rather than hanging it.
async Task CheckAWaitThatNeverEndsFailsNamed()
{
    // Work that ends neither by itself nor when its token is cancelled, as a browser that stopped answering.
    var never = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously).Task;
    var tenth = TimeSpan.FromMilliseconds(100);

    async Task<string> FailureOf(Waits bounds, TimeSpan limit)
    {
        var waited = Task.Run(async () =>
        {
            try { await bounds.For("a wait that never ends", limit, _ => never); return "it ended"; }
            catch (TimeoutException ex) { return ex.Message; }
        });
        return await Task.WhenAny(waited, Task.Delay(TimeSpan.FromSeconds(5))) == waited ? await waited : "it held 5s";
    }

    var own = await FailureOf(new Waits(TimeSpan.FromMinutes(1)), tenth);
    if (own != "Gave up waiting 0.1s for a wait that never ends")
        failures.Add($"A wait on work that never ends did not fail at its 0.1s naming it: {own}.");
    var run = await FailureOf(new Waits(tenth), TimeSpan.FromMinutes(1));
    if (run != "Gave up waiting for a wait that never ends: the run's 0.1s ran out")
        failures.Add($"A wait on work that never ends did not fail at the run's 0.1s naming it: {run}.");
}

// ---- the sheet's formula scenes -----------------------------------------------------------------

// Opens /sheet-goldens in the colour scheme asked for and waits until the page has settled: the face loaded, every scene
// there, and what the scenes draw unchanged for a second. The scenes put themselves in their state, and the sessions
// that answer a list and a hint do it a few frames after the page is built.
async Task OpenSheetGoldens(bool dark)
{
    var scheme = dark ? "dark" : "light";
    await page!.Send("Emulation.setEmulatedMedia", new { features = new[] { new { name = "prefers-color-scheme", value = scheme } } },
        $"the {scheme} colour scheme");
    await page.Send("Page.navigate", new { url = $"{url}/sheet-goldens" }, "the navigation to /sheet-goldens");
    var ids = string.Join(",", SheetScenes.Select(scene => $"'{scene}'"));
    var snapshot = $$"""
        (() => {
          const ids = [{{ids}}];
          const scenes = ids.map(id => document.getElementById(id));
          const face = [...document.fonts].find(f => f.family.replace(/"/g, '') === '{{SheetFace}}');
          return JSON.stringify({
            there: document.readyState === 'complete' && scenes.every(scene => scene !== null),
            face: face ? face.status : 'not declared',
            drawn: scenes.map(scene => scene ? scene.innerHTML.length + ':' + scene.querySelectorAll('*').length : '').join('|'),
          });
        })()
        """;
    string? before = null;
    await waits.For($"/sheet-goldens to settle in the {scheme}", TimeSpan.FromSeconds(60), async token =>
    {
        var stable = 0;
        while (stable < 5)
        {
            await Task.Delay(200, token);
            var now = (await page.Evaluate(snapshot, "the state of /sheet-goldens"))?.GetValue<string>() ?? "";
            var state = JsonNode.Parse(now)!;
            if (!state["there"]!.GetValue<bool>() || state["face"]!.GetValue<string>() != "loaded") { stable = 0; before = now; continue; }
            stable = now == before ? stable + 1 : 0;
            before = now;
        }
        return true;
    }, said: () => before ?? "nothing read yet");
    // Two frames more, so what the page drew is on the surface the capture reads.
    await page.Evaluate("new Promise(done => requestAnimationFrame(() => requestAnimationFrame(() => done(true))))",
        $"two frames after /sheet-goldens settled in the {scheme}", awaitPromise: true);
    Say($"/sheet-goldens settled in the {scheme}");
}

async Task CheckSheetScenes()
{
    await WaitForAnswer($"{url}/sheet-goldens", TimeSpan.FromMinutes(1));
    await OpenSheetGoldens(dark: false);
    foreach (var scene in SheetScenes) await CompareSheetScene(scene, scene, dark: false);
    await OpenSheetGoldens(dark: true);
    await CompareSheetScene(SheetDarkScene, SheetDarkScene + "-dark", dark: true);
}

// One scene against its golden: the pixels outside the text boxes, and then the text boxes.
async Task CompareSheetScene(string id, string golden, bool dark)
{
    var web = await Photograph(page!, id, golden);
    var picture = Golden(golden);
    var boxes = ReadTextBoxes(golden);
    var runs = await TextRunsOf(id);

    // Every text box of either target, in device pixels with a pixel round it, is left out of the comparison of pixels.
    var ignored = new bool[web.Width * web.Height];
    foreach (var (x, y, w, h) in boxes.Select(box => (box.X, box.Y, box.Width, box.Height))
        .Concat(runs.Where(run => run.Visible).Select(run => (run.X, run.Y, run.Width, run.Height))))
    {
        var (left, top) = (Math.Max(0, (int)Math.Floor(x * DeviceScale) - 1), Math.Max(0, (int)Math.Floor(y * DeviceScale) - 1));
        var (right, bottom) = (Math.Min(web.Width, (int)Math.Ceiling((x + w) * DeviceScale) + 1), Math.Min(web.Height, (int)Math.Ceiling((y + h) * DeviceScale) + 1));
        for (var row = top; row < bottom; row++)
            for (var col = left; col < right; col++) ignored[row * web.Width + col] = true;
    }
    Compare(golden, web, picture, alpha: false, edge: SheetEdge, ignored, SheetTolerance, SheetShare, SheetBig, SheetBigShare);
    CompareTextBoxes(golden, web, boxes, runs);
}

TextBox[] ReadTextBoxes(string golden)
{
    var path = Path.Combine(goldens, golden + ".text.txt");
    if (!File.Exists(path))
        throw new InvalidOperationException($"{golden}: no text boxes at {path}. SpreadsheetGoldenTests writes them (EQ_UPDATE_GOLDENS=1).");
    return File.ReadAllLines(path).Where(line => line.Length > 0 && line[0] != '#').Select(line =>
    {
        var tab = line.IndexOf('\t');
        var n = line[..tab].Split(' ').Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray();
        return new TextBox(n[0], n[1], n[2], n[3], UnescapedText(line[(tab + 1)..]));
    }).ToArray();
}

// SceneTextBoxes escapes a backslash first and a line feed after it, so the text is read back in ONE pass from the left:
// a backslash and the character after it are one escape, and a literal backslash then n (a path, `C:\new`) is not a line feed.
static string UnescapedText(string written)
{
    var text = new StringBuilder(written.Length);
    for (var i = 0; i < written.Length; i++)
    {
        if (written[i] != '\\' || i + 1 == written.Length)
        {
            text.Append(written[i]);
            continue;
        }
        i++;
        text.Append(written[i] == 'n' ? '\n' : written[i]);
    }
    return text.ToString();
}

// Each run of text the scene holds: the outermost <span> of a text node's, as the web lowers a Text, in dp from the scene's
// top start corner. Text inside the hidden door (the textarea) and the hidden descriptions is no run.
async Task<TextBox[]> TextRunsOf(string id)
{
    var runs = await page!.Evaluate($$"""
        (() => {
          const scene = document.getElementById('{{id}}');
          const origin = scene.getBoundingClientRect();
          const isRun = el => el.tagName === 'SPAN' && /\beq-type-/.test(el.className);
          const found = new Set();
          const walker = document.createTreeWalker(scene, NodeFilter.SHOW_TEXT);
          for (let node; (node = walker.nextNode());) {
            if (!node.data.trim() || node.parentElement.closest('textarea,[hidden]')) continue;
            let run = node.parentElement;
            for (let up = run; up && scene.contains(up); up = up.parentElement) if (isRun(up)) run = up;
            found.add(run);
          }
          return [...found].map(run => {
            const r = run.getBoundingClientRect();
            return [r.x - origin.x, r.y - origin.y, r.width, r.height, run.textContent, run.getClientRects().length > 0 && r.width > 0];
          });
        })()
        """, $"the text runs of {id}");
    return runs!.AsArray().Select(run => run!.AsArray()).Select(r => new TextBox(r[0]!.GetValue<double>(), r[1]!.GetValue<double>(),
        r[2]!.GetValue<double>(), r[3]!.GetValue<double>(), r[4]!.GetValue<string>(), r[5]!.GetValue<bool>())).ToArray();
}

// The DOM rect of each run against the box Photon laid it in: each of Photon's boxes takes the nearest run of the same
// text, and every number of the pair must be within TextBoxBound dp. A box no run answers, and a run inside the scene no box
// answers, fail by name.
void CompareTextBoxes(string scene, Image web, TextBox[] boxes, TextBox[] runs)
{
    var (sceneWidth, sceneHeight) = (web.Width / (double)DeviceScale, web.Height / (double)DeviceScale);
    var taken = new HashSet<int>();
    var worst = 0.0;
    var worstSaid = "";
    var faults = new List<string>();
    foreach (var box in boxes)
    {
        var best = -1;
        var near = double.MaxValue;
        for (var i = 0; i < runs.Length; i++)
        {
            if (taken.Contains(i) || runs[i].Text.Trim() != box.Text.Trim()) continue;
            var d = Math.Abs(runs[i].X - box.X) + Math.Abs(runs[i].Y - box.Y);
            if (d < near) (best, near) = (i, d);
        }
        if (best < 0)
        {
            faults.Add($"'{box.Text}' stands at ({box.X}, {box.Y}) {box.Width}x{box.Height} in Photon and the browser has no run of that text left");
            continue;
        }
        taken.Add(best);
        var run = runs[best];
        var off = new[] { run.X - box.X, run.Y - box.Y, run.Width - box.Width, run.Height - box.Height };
        var largest = off.Max(Math.Abs);
        if (largest > worst)
        {
            worst = largest;
            worstSaid = $"'{box.Text}': Photon ({box.X}, {box.Y}) {box.Width}x{box.Height}, the browser ({run.X:0.##}, {run.Y:0.##}) {run.Width:0.##}x{run.Height:0.##}";
        }
        if (largest > TextBoxBound)
            faults.Add($"'{box.Text}': Photon ({box.X}, {box.Y}) {box.Width}x{box.Height}, the browser ({run.X:0.##}, {run.Y:0.##}) {run.Width:0.##}x{run.Height:0.##}, off by "
                + $"({off[0]:0.##}, {off[1]:0.##}, {off[2]:0.##}, {off[3]:0.##})");
    }
    for (var i = 0; i < runs.Length; i++)
        if (!taken.Contains(i) && runs[i].Visible && runs[i].X < sceneWidth && runs[i].Y < sceneHeight && runs[i].X + runs[i].Width > 0 && runs[i].Y + runs[i].Height > 0)
            faults.Add($"the browser has a run '{runs[i].Text}' at ({runs[i].X:0.##}, {runs[i].Y:0.##}) {runs[i].Width:0.##}x{runs[i].Height:0.##} that Photon laid out no box for");

    var summary = $"{scene}: {boxes.Length} text boxes, worst {worst:0.###} dp ({worstSaid})";
    if (faults.Count == 0)
    {
        Console.WriteLine(summary);
        return;
    }
    failures.Add($"{scene}: text boxes beyond {TextBoxBound} dp of Photon's ({faults.Count}): " + string.Join("; ", faults.Take(8))
        + (faults.Count > 8 ? $"; and {faults.Count - 8} more" : "") + $". Worst: {summary}");
}

// ---- the server and the browser ---------------------------------------------------------------

Process Serve(int port)
{
    var start = new ProcessStartInfo("dotnet")
    {
        WorkingDirectory = root,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    foreach (var argument in new[] { "run", "--project", "samples/DefaultUIDashboard", "--no-build", "--no-launch-profile" })
        start.ArgumentList.Add(argument);
    // As it ships: no hot reload, whose stream would keep the page busy.
    start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
    start.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
    var process = Process.Start(start) ?? throw new InvalidOperationException("the dashboard did not start");
    process.OutputDataReceived += (_, e) => { if (e.Data is { } text) serverSaid.Enqueue(text); };
    process.ErrorDataReceived += (_, e) => { if (e.Data is { } text) serverSaid.Enqueue(text); };
    process.BeginOutputReadLine();
    process.BeginErrorReadLine();
    return process;
}

async Task WaitForAnswer(string address, TimeSpan limit)
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    await Until(async () =>
    {
        if (server is { HasExited: true })
            throw new InvalidOperationException($"the dashboard exited with code {server.ExitCode} before it answered");
        try { return (await http.GetAsync(address)).StatusCode == HttpStatusCode.OK; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { return false; }
    }, limit, $"{address} to answer");
}

async Task<(Process, Cdp, int)> OpenBrowser()
{
    var executable = Environment.GetEnvironmentVariable("EQ_CHROME")
        ?? (OperatingSystem.IsMacOS() ? "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" : "google-chrome");
    var profile = Path.Combine(scratch, "chrome");
    var start = new ProcessStartInfo(executable) { RedirectStandardError = true, RedirectStandardOutput = true };
    // sRGB as the output's colour space, whatever display the machine has: the PNG is sRGB.
    foreach (var argument in new[] { "--headless=new", "--remote-debugging-port=0", $"--user-data-dir={profile}",
        "--no-first-run", "--no-default-browser-check", "--hide-scrollbars", "--force-color-profile=srgb",
        // The device scale is the browser's own, so a border of half a pixel is one device pixel as on a screen of that
        // density: the emulated scale of DevTools lays the page out at 1 and rounds such a border up to a whole one.
        $"--force-device-scale-factor={DeviceScale}",
        $"--window-size={ViewportWidth},{ViewportHeight}" }.Concat(Conditions).Append("about:blank"))
        start.ArgumentList.Add(argument);
    var process = Process.Start(start) ?? throw new InvalidOperationException($"{executable} did not start");
    // Until it is handed back, the browser is this method's to stop: a failure on the way (DevTools never listening,
    // no page target yet, a refused socket) left it running, holding the scratch folder, since the caller's finally
    // only stops what it was handed.
    try
    {
        process.ErrorDataReceived += (_, _) => { };
        process.OutputDataReceived += (_, _) => { };
        process.BeginErrorReadLine();
        process.BeginOutputReadLine();
        // Chrome writes the port it took to its profile once DevTools listens.
        var portFile = Path.Combine(profile, "DevToolsActivePort");
        await Until(() => process.HasExited
                ? throw new InvalidOperationException($"Chrome exited with code {process.ExitCode} before it opened DevTools")
                : Task.FromResult(File.Exists(portFile) && File.ReadAllLines(portFile).Length > 0),
            TimeSpan.FromSeconds(30), "Chrome to open DevTools");
        var devtools = int.Parse(File.ReadAllLines(portFile)[0], CultureInfo.InvariantCulture);
        Say($"Chrome opened DevTools on port {devtools}");
        // The page to drive, once DevTools lists it: each ask is bounded too, since a listening port is not an answer.
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        string? socket = null;
        await Until(async () =>
        {
            try
            {
                var targets = JsonNode.Parse(await http.GetStringAsync($"http://127.0.0.1:{devtools}/json/list"))!.AsArray();
                socket = targets.FirstOrDefault(t => t!["type"]!.GetValue<string>() == "page")?["webSocketDebuggerUrl"]?.GetValue<string>();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { }
            return socket is not null;
        }, TimeSpan.FromSeconds(30), "Chrome to list a page to drive");
        return (process, await Cdp.Connect(new Uri(socket!), waits), devtools);
    }
    catch
    {
        Stop(process);
        throw;
    }
}

// Asks Chrome itself how it rasterizes, and fails naming it when it is not on the GPU's path, where the bounds were measured:
// a flag Chrome stopped reading, or a machine it refuses the GPU path on, would otherwise be read as a scene that moved.
// Asked once a page has been drawn, when the process that draws it is up.
async Task RequireGpuPath(int devtools)
{
    using var http = new HttpClient();
    var version = await waits.For("Chrome to name its browser's socket", TimeSpan.FromSeconds(30),
        token => http.GetStringAsync($"http://127.0.0.1:{devtools}/json/version", token));
    var browser = JsonNode.Parse(version)!["webSocketDebuggerUrl"]!;
    await using var cdp = await Cdp.Connect(new Uri(browser.GetValue<string>()), waits);
    var gpu = (await cdp.Send("SystemInfo.getInfo", null, "which rasterizer it draws with"))["gpu"]!;
    string State(string feature) => gpu["featureStatus"]?[feature]?.GetValue<string>() ?? "not said";
    var drawsWith = $"rasterization {State("rasterization")}, compositing {State("gpu_compositing")}, Graphite {State("skia_graphite")}, "
        + $"on {gpu["auxAttributes"]?["glRenderer"]?.GetValue<string>() ?? "no renderer"}";
    // Both: with the compositor in software the page is drawn in software too, whatever the first one says.
    if (!State("rasterization").StartsWith("enabled", StringComparison.Ordinal)
        || !State("gpu_compositing").StartsWith("enabled", StringComparison.Ordinal))
        throw new InvalidOperationException($"Chrome draws with {drawsWith}: the bounds are measured on its GPU path, and in "
            + "software it covers the arc of a rounded corner up to 58/255 away from the goldens");
    Say($"Chrome draws with {drawsWith}");
}

// Asks again every tenth of a second until the condition holds, as one of the run's waits: bounded, and named when it runs out.
Task Until(Func<Task<bool>> condition, TimeSpan limit, string what) => waits.For(what, limit, async token =>
{
    while (!await condition()) await Task.Delay(100, token);
    return true;
});

static int FreePort()
{
    var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    var free = ((IPEndPoint)listener.LocalEndpoint).Port;
    listener.Stop();
    return free;
}

static void Stop(Process? process)
{
    if (process is null) return;
    try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
    catch (InvalidOperationException) { }
    process.WaitForExit(10_000);
    process.Dispose();
}

/// <summary>A run of text's box, in dp from its scene's top start corner, with the text.</summary>
sealed record TextBox(double X, double Y, double Width, double Height, string Text, bool Visible = true);

/// <summary>A picture: its size and its pixels as 8-bit RGBA, row after row.</summary>
sealed record Image(int Width, int Height, byte[] Rgba);

/// <summary>
/// The PNGs this check reads and writes: 8-bit truecolour, with or without alpha, as the Reference backend's goldens
/// (RGBA) and Chrome's captures (RGB) are, any of the five scanline filters, and RGBA written unfiltered.
/// </summary>
static class Png
{
    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static Image Decode(byte[] png)
    {
        if (png.Length < 8 || !png.AsSpan(0, 8).SequenceEqual(Signature)) throw new InvalidDataException("not a PNG");
        int width = 0, height = 0, channels = 0;
        using var compressed = new MemoryStream();
        for (var at = 8; at + 8 <= png.Length;)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(at));
            var type = Encoding.ASCII.GetString(png, at + 4, 4);
            var data = png.AsSpan(at + 8, length);
            if (type == "IHDR")
            {
                width = BinaryPrimitives.ReadInt32BigEndian(data);
                height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                channels = data[9] switch { 2 => 3, 6 => 4, _ => 0 };
                if (data[8] != 8 || channels == 0 || data[12] != 0)
                    throw new InvalidDataException($"a PNG of depth {data[8]}, colour type {data[9]}, interlace {data[12]}: only 8-bit RGB or RGBA");
            }
            else if (type == "IDAT") compressed.Write(data);
            else if (type == "IEND") break;
            at += 12 + length;
        }

        using var inflated = new MemoryStream();
        compressed.Position = 0;
        using (var zlib = new ZLibStream(compressed, CompressionMode.Decompress)) zlib.CopyTo(inflated);
        var raw = inflated.ToArray();
        var stride = width * channels;
        var rows = new byte[stride * height];
        for (var y = 0; y < height; y++)
        {
            var filter = raw[y * (stride + 1)];
            var line = raw.AsSpan(y * (stride + 1) + 1, stride);
            for (var x = 0; x < stride; x++)
            {
                int left = x >= channels ? rows[y * stride + x - channels] : 0;
                int up = y > 0 ? rows[(y - 1) * stride + x] : 0;
                int corner = x >= channels && y > 0 ? rows[(y - 1) * stride + x - channels] : 0;
                rows[y * stride + x] = (byte)(line[x] + filter switch
                {
                    0 => 0,
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, corner),
                    _ => throw new InvalidDataException($"scanline filter {filter}"),
                });
            }
        }
        if (channels == 4) return new Image(width, height, rows);
        var rgba = new byte[width * height * 4];
        for (var p = 0; p < width * height; p++)
            (rgba[p * 4], rgba[p * 4 + 1], rgba[p * 4 + 2], rgba[p * 4 + 3]) = (rows[p * 3], rows[p * 3 + 1], rows[p * 3 + 2], 255);
        return new Image(width, height, rgba);
    }

    public static byte[] Encode(int width, int height, byte[] rgba)
    {
        using var output = new MemoryStream();
        output.Write(Signature);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        (header[8], header[9]) = (8, 6);
        Chunk(output, "IHDR", header);
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
            for (var y = 0; y < height; y++)
            {
                zlib.WriteByte(0);
                zlib.Write(rgba, y * width * 4, width * 4);
            }
        Chunk(output, "IDAT", compressed.ToArray());
        Chunk(output, "IEND", []);
        return output.ToArray();
    }

    private static int Paeth(int a, int b, int c)
    {
        var p = a + b - c;
        var (pa, pb, pc) = (Math.Abs(p - a), Math.Abs(p - b), Math.Abs(p - c));
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    private static void Chunk(Stream output, string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        output.Write(length);
        var typed = Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
        output.Write(typed);
        var crc = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32(typed));
        output.Write(crc);
    }

    private static uint Crc32(byte[] bytes)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in bytes)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
        }
        return ~crc;
    }
}

/// <summary>
/// Every wait the run makes on the browser and on the dashboard, each bounded and named (#2402). A wait that runs out
/// fails saying which it was and how long it was given, and the run's own limit bounds them all together, so a run slow
/// at every wait, each just inside its own bound, still ends, naming the wait it was in. The CI step's limit bounds what
/// the run cannot, building this program included.
/// </summary>
sealed class Waits(TimeSpan runLimit)
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    /// <summary>How long the run has taken so far.</summary>
    public TimeSpan Elapsed => _clock.Elapsed;

    /// <summary>
    /// The work's result, or a <see cref="TimeoutException"/> naming <paramref name="what"/> once its bound runs out:
    /// <paramref name="limit"/>, or what is left of the run's limit when that is less. The work is handed a token that
    /// is cancelled then, and the wait ends at the bound whether or not the work heeds it. <paramref name="said"/>, when
    /// given, adds what the work last saw.
    /// </summary>
    public async Task<T> For<T>(string what, TimeSpan limit, Func<CancellationToken, Task<T>> work, Func<string>? said = null)
    {
        var left = runLimit - _clock.Elapsed;
        var ranOut = left < limit
            ? $"Gave up waiting for {what}: the run's {Seconds(runLimit)} ran out"
            : $"Gave up waiting {Seconds(limit)} for {what}";
        if (left <= TimeSpan.Zero) throw new TimeoutException(ranOut);
        using var bound = new CancellationTokenSource(left < limit ? left : limit);
        try
        {
            return await work(bound.Token).WaitAsync(bound.Token);
        }
        catch (OperationCanceledException) when (bound.IsCancellationRequested)
        {
            throw new TimeoutException(said is null ? ranOut : $"{ranOut} (last: {said()})");
        }
    }

    private static string Seconds(TimeSpan time) => time.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture) + "s";
}

/// <summary>
/// Enough of the DevTools Protocol to drive one page: a command and its answer, each a wait of the run's, bounded and named
/// (<see cref="Waits"/>). A socket that closes fails every command still waiting, by name, rather than leaving it to its
/// bound. <c>measure-edit-to-view.cs</c> carries the client this one came from: a file-based program on the SDK
/// <c>global.json</c> allows reads one file.
/// </summary>
sealed class Cdp : IAsyncDisposable
{
    // How long Chrome has to accept the socket, and to answer a command: the whole run takes 17 to 29 seconds on the
    // macOS runner, so an answer a minute late is one that is not coming.
    private static readonly TimeSpan Connecting = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Answer = TimeSpan.FromSeconds(60);

    private readonly ClientWebSocket _socket = new();
    private readonly ConcurrentDictionary<int, (TaskCompletionSource<JsonNode> Answer, string What)> _pending = new();
    private readonly CancellationTokenSource _closing = new();
    private readonly Waits _waits;
    private Task? _reading;
    private int _next;

    private Cdp(Waits waits) => _waits = waits;

    public static async Task<Cdp> Connect(Uri endpoint, Waits waits)
    {
        var cdp = new Cdp(waits);
        try
        {
            await waits.For("Chrome's DevTools socket to connect", Connecting, async token =>
            {
                await cdp._socket.ConnectAsync(endpoint, token);
                return true;
            });
        }
        catch (Exception ex)
        {
            cdp._socket.Abort();
            cdp._socket.Dispose();
            if (ex is WebSocketException refused)
                throw new InvalidOperationException($"Chrome's DevTools socket did not connect: {refused.Message}");
            throw;
        }
        cdp._reading = cdp.Read();
        return cdp;
    }

    /// <summary>The answer to a command, <paramref name="what"/> saying what it asks for, in the failure when none comes.</summary>
    public async Task<JsonNode> Send(string method, object? parameters, string what)
    {
        var id = Interlocked.Increment(ref _next);
        var asked = $"{what} ({method})";
        var answer = new TaskCompletionSource<JsonNode>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[id] = (answer, asked);
        try
        {
            if (_reading is { IsCompleted: true })
                throw new InvalidOperationException($"Chrome's DevTools socket had closed before the run asked for {asked}");
            var message = JsonSerializer.SerializeToUtf8Bytes(new { id, method, @params = parameters ?? new { } });
            var result = await _waits.For($"Chrome to answer {asked}", Answer, async token =>
            {
                await _socket.SendAsync(message, WebSocketMessageType.Text, true, token);
                return await answer.Task;
            });
            if (result["error"] is { } error) throw new InvalidOperationException($"{method}: {error.ToJsonString()}");
            return result["result"]!;
        }
        catch (WebSocketException ex)
        {
            throw new InvalidOperationException($"Chrome's DevTools socket failed when the run asked for {asked}: {ex.Message}");
        }
        finally
        {
            _pending.TryRemove(id, out _);
        }
    }

    /// <summary>The value an expression evaluates to in the page's current document, its promise awaited when asked.</summary>
    public async Task<JsonNode?> Evaluate(string expression, string what, bool awaitPromise = false) =>
        (await Send("Runtime.evaluate", new { expression, returnByValue = true, awaitPromise }, what))["result"]?["value"];

    private async Task Read()
    {
        var buffer = new byte[1 << 16];
        var message = new MemoryStream();
        try
        {
            while (_socket.State == WebSocketState.Open)
            {
                var received = await _socket.ReceiveAsync(buffer, _closing.Token);
                if (received.MessageType == WebSocketMessageType.Close) break;
                message.Write(buffer, 0, received.Count);
                if (!received.EndOfMessage) continue;
                var node = JsonNode.Parse(message.ToArray());
                message.SetLength(0);
                if (node?["id"] is JsonValue id && _pending.TryGetValue(id.GetValue<int>(), out var pending)) pending.Answer.TrySetResult(node);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException)
        {
            // The page went away with the browser.
        }
        finally
        {
            // Nothing answers a command once the socket is gone: each one still waiting fails now, naming what it asked for.
            foreach (var (answer, asked) in _pending.Values)
                answer.TrySetException(new InvalidOperationException($"Chrome's DevTools socket closed before it answered {asked}"));
        }
    }

    public async ValueTask DisposeAsync()
    {
        _closing.Cancel();
        // Aborting ends a receive at once, whatever the browser is doing; the reader then stops on its own.
        _socket.Abort();
        if (_reading is not null)
        {
            try { await _reading.WaitAsync(TimeSpan.FromSeconds(5)); }
            catch (Exception ex) when (ex is TimeoutException or JsonException)
            {
                // The run is ending, and what failed it was already reported.
            }
        }
        _socket.Dispose();
    }
}
