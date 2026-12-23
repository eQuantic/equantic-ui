// The time an edit takes from the save to the screen, on the dashboard sample and on the Photon
// desktop sample (#900).
//
// The roadmap's bar for production-ready is an edit on screen in under a second. This measures it
// the way a developer meets it: the sample runs under `dotnet watch`, a component's `.cs` file is
// changed on disk, and the clock stops when the change is DRAWN, by a browser on the web and by the
// window on the desktop. The edit is repeated: the first one after the app starts is the cold one,
// the others are warm. Each part of the path is timed on its own, from what the parts report:
//
//   web      wait    the save to the server starting its rebuild (it says so on its console)
//            msbuild the rebuild, less the eqc process inside it
//            eqc     eqc's process, less bun (eqc writes both to EQC_TIMINGS)
//            bun     the bundle, timed by eqc
//            replay  the document the rebuild reloaded, from its start to the frame that draws the text
//            early   apart from the sum: the first frame that showed the text, from dotnet watch's own
//                    refresh of the page with the server patched and the old modules still running
//   desktop  delta   the save to the runtime applying the edit (dotnet watch compiles and applies it)
//            frame   the edit applied, to the frame that draws it (Photon says so on its console)
//
// A budget file, when given, holds each target two ways, and the run fails over either (#1909):
//
//   work  the most any warm save did of what it names: on the web, the files eqc compiled, the
//         TypeScript modules it wrote, and the files and kilobytes bun wrote. eqc counts them
//         (EQC_TIMINGS), so a loaded machine cannot move them, and a save that compiles, writes or
//         bundles more than one screen's worth is a regression whatever the clock says.
//   time  the FASTEST warm save of the parts it names, in milliseconds: a loaded runner slows some
//         saves and never makes one faster, so the fastest is what a save costs when nothing else
//         runs. A target that meets the bar is held to the bar; one that does not is held to a
//         CEILING, which only ever comes down, until it is the bar.
//
// The warm saves asked for take about ten seconds, and a runner can be slow for longer than that (#2710): one group's
// three took 2472, 2004 and 1872ms, where the same tree had taken 507ms that morning. So while no warm save has come
// under a time the budget names, another is made, up to twelve more over about two minutes, and the run fails only when
// none of them did. A machine that was slow for a while passes, and a save that became slow is slow every time.
//
// The medians are reported beside them on every run, and so is the bar. A warm save that loaded the
// project cold, instead of keeping the compilation the save before it loaded, fails whatever its
// numbers: that is the regression a save that recompiles everything is.
//
// A save the screen does not show is waited for up to five minutes, and given up a minute after the
// server told the page of its rebuild without the screen showing it (#2403). It is then made once more, on the page loaded afresh, with a warning
// that says how far it got: a runner can lose one event of a save's path, and a run that stopped there
// measured one edit of four and failed on the numbers it never counted. A second save of a run that has
// to be made again fails the run, and so does one that is not shown the second time. A dotnet watch that
// failed or exited ends the run at once, saying what it said: no save after it can be drawn.
//
// A save is of the dashboard's declarative screen unless `--screen sheet` names the spreadsheet's, the one screen whose
// build reaches the formula package's modules (#2207), so what the package costs a save of the page that uses it is
// measured the way a save of any other is.
//
// usage: dotnet run scripts/measure-edit-to-view.cs -- web|desktop [--runs <n>] [--report <file>] [--budget <file>] [--screen sheet]
//        dotnet run scripts/measure-edit-to-view.cs -- --self-test
//   web needs Google Chrome (EQ_CHROME names another one), desktop a session that can open a window. The self-test needs
//   neither: it holds the rule on how many saves are made against the numbers CI printed.
#:property PublishAot=false
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

const double BarMs = 1000;
// How far over the bar a ceiling may sit to hold the runner's spread: the warm median of the same tree
// moved from 479 to 1053ms between three runs on main (#900).
const double Spread = 1.5;
// How many saves are made past the ones asked for while none is under a time the budget names (#2710).
const int MoreSaves = 12;

if (args is ["--self-test"]) return await SelfTest();
var target = args.FirstOrDefault();
if (target is not ("web" or "desktop"))
{
    Console.Error.WriteLine("usage: measure-edit-to-view.cs web|desktop [--runs <n>] [--report <file>] [--budget <file>] [--screen sheet], or --self-test");
    return 2;
}
var runs = 6;
string? reportPath = null, budgetPath = null;
var sheetScreen = false;
for (var i = 1; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--runs" when i + 1 < args.Length: runs = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
        case "--report" when i + 1 < args.Length: reportPath = Path.GetFullPath(args[++i]); break;
        case "--budget" when i + 1 < args.Length: budgetPath = Path.GetFullPath(args[++i]); break;
        case "--screen" when i + 1 < args.Length && args[i + 1] == "sheet" && target == "web": sheetScreen = true; i++; break;
        default:
            Console.Error.WriteLine($"measure-edit-to-view: unknown argument {args[i]}");
            return 2;
    }
}
if (runs < 2)
{
    Console.Error.WriteLine("measure-edit-to-view: two runs at least, the cold one and a warm one");
    return 2;
}

var budget = budgetPath is null ? null : JsonNode.Parse(File.ReadAllText(budgetPath))?[target] as JsonObject;

var root = Environment.CurrentDirectory;
while (!File.Exists(Path.Combine(root, "eQuantic.UI.sln")))
    root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("run this from inside the repository");

// What each sample edits: a literal its screen draws, in a file a developer would edit.
var (project, source, literal, route) = target == "web"
    ? sheetScreen
        ? ("samples/DefaultUIDashboard", "Screens/SheetScreen.cs", "\"Click a cell and type, F2 edits in place, Alt+Enter breaks a line, F5 or Ctrl+G goes to a cell — ⌘C/⌘V speak TSV with Excel, ⌘Z undoes.\"", "/sheet")
        : ("samples/DefaultUIDashboard", "Screens/DeclarativeScreen.cs", "\"Declarative all the way down — factories, no new.\"", "/declarative")
    : ("samples/PhotonDesktop", "Studio/StudioShell.cs", "\"eQuantic.UI · Photon tokens\"", (string?)null);
var file = Path.Combine(root, project, source);
// Put back byte for byte at the end, whatever the file's encoding and line endings were.
var originalBytes = File.ReadAllBytes(file);
var original = File.ReadAllText(file);
if (!original.Contains(literal, StringComparison.Ordinal))
{
    Console.Error.WriteLine($"measure-edit-to-view: {source} no longer holds {literal}, so there is nothing to edit");
    return 2;
}

var scratch = Directory.CreateTempSubdirectory("edit-to-view-").FullName;
var timings = Path.Combine(scratch, "eqc-timings.jsonl");
var lines = new ConcurrentQueue<(double At, string Text)>();
var port = target == "web" ? FreePort() : 0;
var measured = new List<Dictionary<string, double>>();
var failures = new List<string>();
Process? watch = null;
// When the dotnet watch running now started: what an earlier one said is not this one's failure.
var watchStarted = 0d;
Process? chrome = null;
Cdp? page = null;

try
{
    watch = StartWatch();
    if (target == "web")
    {
        await WaitForAnswer($"http://127.0.0.1:{port}{route}", TimeSpan.FromMinutes(10));
        (chrome, page) = await OpenBrowser();
        await page.Send("Page.enable");
        await page.Send("Page.addScriptToEvaluateOnNewDocument", new { source = Observer });
        await LoadThePage();
    }
    else
    {
        // dotnet watch waits for changes once it has launched the app, and the window has drawn its first
        // frame a few seconds after that.
        await Until(() => Task.FromResult(lines.Any(l => l.Text.Contains("dotnet watch", StringComparison.Ordinal)
            && l.Text.Contains("Waiting for changes", StringComparison.Ordinal))), TimeSpan.FromMinutes(10), "the app did not start");
        await Task.Delay(TimeSpan.FromSeconds(5));
    }

    await MakeTheSaves(runs, budget?["time"] as JsonObject, measured, async run =>
    {
        var marker = $"Edit to view {run}";
        Dictionary<string, double> parts;
        try
        {
            parts = await Save(marker);
        }
        catch (TimeoutException notShown) when (WatchFailed() is null)
        {
            // A save the screen did not show is made once more, on the page loaded afresh where there is one
            // (#2403). A runner can lose one event of a save's path, the file's change or the stream's frame,
            // and a run that stopped there measured one edit of four and failed the queue's group on numbers it
            // never counted. The warning says how far the save got, so a lost event is still read, and a second
            // save of the run that has to be made again fails it below: twice is a path that loses saves.
            Console.WriteLine($"::warning::{notShown.Message} So it is saved once more{(page is not null ? ", on the page loaded afresh" : "")}.");
            if (page is not null) await LoadThePage();
            parts = await Save($"{marker}, again");
            parts["retried"] = 1;
        }
        Console.WriteLine($"{target} run {run}{(run == 1 ? " (cold)" : run > runs ? " (one more)" : "")}: {Describe(parts)}");
        return parts;
    }, Task.Delay);
}
catch (Exception ex) when (ex is TimeoutException or InvalidOperationException or HttpRequestException or WebSocketException)
{
    failures.Add(ex.Message);
}
finally
{
    if (page is not null) await page.DisposeAsync();
    Stop(chrome);
    Stop(watch);
    File.WriteAllBytes(file, originalBytes);
    try { Directory.Delete(scratch, recursive: true); }
    catch (IOException) { /* a temporary folder a browser still held */ }
}

// The report: the cold run apart, the warm ones as a distribution.
var warm = measured.Where(r => r["cold"] == 0).ToList();
var partNames = target == "web"
    ? new[] { "total", "wait", "msbuild", "eqc", "bun", "replay", "early", "flips", "documents", "compiled", "walked", "modules", "bundled", "bundledKb", "load" }
    : new[] { "total", "delta", "frame", "load" };
var summary = new JsonObject();
foreach (var name in partNames)
{
    var values = warm.Where(r => r.ContainsKey(name)).Select(r => r[name]).Order().ToArray();
    if (values.Length == 0) continue;
    summary[name] = new JsonObject
    {
        ["min"] = Math.Round(values[0]),
        ["median"] = Math.Round(Median(values)),
        ["max"] = Math.Round(values[^1]),
    };
}
var report = new JsonObject
{
    ["target"] = target,
    ["barMs"] = BarMs,
    ["machine"] = $"{Environment.OSVersion}, {Environment.ProcessorCount} cores",
    ["cold"] = measured.FirstOrDefault(r => r["cold"] == 1) is { } cold ? Round(cold) : null,
    ["warm"] = summary,
    ["runs"] = new JsonArray(measured.Select(r => (JsonNode)Round(r)).ToArray()),
    ["failures"] = new JsonArray(failures.Select(f => (JsonNode)f).ToArray()),
};
if (reportPath is not null)
{
    File.WriteAllText(reportPath, report.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    File.WriteAllLines(Path.ChangeExtension(reportPath, ".log"), lines.Select(l => $"{l.At:F0} {l.Text}"));
}
WriteSummary();

if (measured.Count < runs) failures.Add($"{measured.Count} of {runs} edits were measured");
// One save made again is a runner that lost an event of its path; more in one run is a path that loses saves,
// whatever each one then measured (#2403).
if (measured.Count(r => r.ContainsKey("retried")) is > 1 and var retried)
    failures.Add($"{target}: {retried} of {measured.Count} saves were shown only when made again, where one is a runner that lost an event "
        + "and more is a path that loses saves (the warnings above say how far each got)");
// A warm save keeps the compilation the save before it loaded. One that loaded the project cold did the
// whole app's work, and fails whatever its numbers (#1909).
foreach (var index in warm.Select((r, i) => (r, i)).Where(p => p.r.TryGetValue("kept", out var kept) && kept == 0).Select(p => p.i))
    failures.Add($"{target} warm save {index + 2}: eqc loaded the project cold, where a save keeps the compilation the save before it loaded");
if (budget is not null)
{
    // A budget holds a target two ways and no other: a key this does not read would hold nothing and say
    // nothing, which is how a budget written before #1909 (`"total": 1500` beside them) would pass any run.
    foreach (var (key, _) in budget.Where(pair => pair.Key is not ("work" or "time")))
        failures.Add($"the budget's {target} names {key}, which is neither its work nor its time, so it would hold nothing");
    // The work, the most any warm save did: counted by eqc, so no runner's load moves it.
    if (budget["work"] is JsonObject work)
    {
        foreach (var (name, limit) in work)
        {
            if (summary[name]?["max"] is not JsonValue most) failures.Add($"the budget names {name}, which was not counted");
            else if (most.GetValue<double>() > limit!.GetValue<double>())
                failures.Add($"{target} {name}: a warm save did {most.GetValue<double>():0.#}, over the budget of {limit.GetValue<double>():0.#}: "
                    + "a save of one screen does that screen's work and no more");
        }
    }
    // The time, the fastest warm save: a loaded runner slows some saves and never makes one faster.
    if (budget["time"] is JsonObject time)
    {
        // How many it took is said, passed or failed: a machine that needs more on every run is worth a look.
        if (measured.Count > runs)
            Console.WriteLine($"::notice::{target}: no warm save of the {runs - 1} asked for was under the budget's time, so {measured.Count - runs} more "
                + $"{(measured.Count - runs == 1 ? "was" : "were")} made (#2710): {string.Join(", ", warm.Select(r => $"{r["total"]:F0}ms"))}");
        foreach (var (name, limit) in time)
        {
            if (summary[name]?["min"] is not JsonValue fastest) { failures.Add($"the budget names {name}, which was not measured"); continue; }
            var ms = fastest.GetValue<double>();
            var ceiling = limit!.GetValue<double>();
            var median = summary[name]!["median"]!.GetValue<double>();
            if (ms > ceiling)
                failures.Add($"{target} {name}: the fastest of {warm.Count} warm saves took {ms:F0}ms, over the budget of {ceiling:F0}ms (the median {median:F0}ms)");
            // A ceiling above the bar only ever comes down: a change that made this part faster says by how
            // much, so the number it earned is written into the budget in the same pull request. Once the
            // ceiling is within the runner's spread of the bar, it holds that spread and nothing more, so the
            // run says whether the fastest save met the bar instead (#900).
            else if (ceiling > BarMs * Spread && ms < ceiling / 2)
                Console.WriteLine($"::notice::{target} {name}: the fastest warm save took {ms:F0}ms, under half its ceiling of {ceiling:F0}ms: lower the ceiling in the budget");
            else if (ceiling > BarMs && ceiling <= BarMs * Spread)
                Console.WriteLine($"::notice::{target} {name}: the fastest warm save took {ms:F0}ms, "
                    + (ms <= BarMs ? "under" : "over")
                    + $" the bar of {BarMs:F0}ms, inside its ceiling of {ceiling:F0}ms, which holds the runner's spread (the median {median:F0}ms)");
        }
    }
}
foreach (var failure in failures) Console.WriteLine($"::error::{failure}");
return failures.Count == 0 ? 0 : 1;

// ---- the web ---------------------------------------------------------------------------------

// What a document that drew over was told and served, and what the server said of it: the frames the
// page's streams received after the save, what the reload carried, whether the server rendered the
// document, and the server's line on its answer. A failure used to name none of them (#1373).
string WhyItDrewOver(JsonNode state, JsonNode reloaded, double saved)
{
    var frames = (state["frames"]?.AsArray() ?? [])
        .Where(f => f!["at"]!.GetValue<double>() > saved && f["name"]!.GetValue<string>() == "rebuilt")
        .Select(f => f!["data"]!.GetValue<string>());
    var said = lines.Where(l => l.At > saved && l.Text.Contains("[eQuantic.HotReload] the page", StringComparison.Ordinal))
        .Select(l => l.Text.Trim());
    return $"The boot said: {reloaded["drew"]?.GetValue<string>() ?? "nothing, in 30s after the edit was on screen"}; the streams heard rebuilt: [{string.Join(", ", frames)}]; the reload carried hydrate: "
        + $"{reloaded["told"]?.ToJsonString() ?? "nothing"}; the server rendered it: {reloaded["ssr"]?.ToJsonString() ?? "unknown"}; "
        + $"the server said: {(said.Any() ? string.Join(" | ", said) : "nothing")}.";
}

// Where a save's path got, from the server's lines, which HotReloadAnnouncementTests pins: the rebuild that took
// the save, and the line that ended that rebuild, telling the page or saying it failed.
(double? Seen, double? Ended, bool Failed) Reached(double saved)
{
    if (LineAfter(saved, "[eQuantic.HotReload] a source changed, rebuilding") is not { } seen) return (null, null, false);
    foreach (var (at, text) in lines.Where(l => l.At >= seen))
    {
        if (text.Contains("[eQuantic.HotReload] the page hydrates", StringComparison.Ordinal)
            || text.Contains("[eQuantic.HotReload] the page mounts", StringComparison.Ordinal))
            return (seen, at, false);
        if (text.Contains("[eQuantic.HotReload] eqc rebuild failed", StringComparison.Ordinal)
            || text.Contains("[eQuantic.HotReload] rebuild error", StringComparison.Ordinal))
            return (seen, at, true);
    }
    return (seen, null, false);
}

// How far a save the browser did not show got, each step of its path named, and the step it stopped at (#2403):
// no rebuild took it, the rebuild was still running (a slow runner), the page did not hear the rebuild it was
// told of, it heard it and did not reload, or it reloaded and shows other text. The failure named none of
// them, so a slow runner and a page that never draws read the same, and a group of the queue was built again
// on a line that could not say which.
async Task<string> WhatTheSaveReached(double saved, JsonNode? state)
{
    var (seen, ended, failed) = Reached(saved);
    // A stream that keeps failing to reconnect says so on every try: the same frame in a row is said once, with
    // how many times it came.
    var heard = new List<(string Frame, int Times)>();
    foreach (var frame in (state?["frames"]?.AsArray() ?? [])
        .Where(f => f!["at"]!.GetValue<double>() > saved)
        .Select(f => $"{f!["name"]!.GetValue<string>()} {f["data"]?.GetValue<string>()}".Trim()))
    {
        if (heard.Count > 0 && heard[^1].Frame == frame) heard[^1] = (frame, heard[^1].Times + 1);
        else heard.Add((frame, 1));
    }
    var documents = (state?["documents"]?.AsArray() ?? []).Where(d => d!["origin"]!.GetValue<double>() > saved).ToList();
    var reloaded = documents.Count(d => d!["rebuild"]!.GetValue<bool>());
    string shows;
    try
    {
        // What the browser shows now: which edit's text, or the text before any, read the way the observer reads it.
        // The literal is the C# one, a JSON string as long as it holds no escape JSON lacks.
        var before = JsonSerializer.Serialize(JsonSerializer.Deserialize<string>(literal));
        shows = (await page!.Evaluate(
            "(() => { const t = document.body ? document.body.textContent : ''; const m = t.match(/Edit to view \\d+(, again)?/);"
            + $" return (m ? '\"' + m[0] + '\"' : t.includes({before}) ? 'the text before any edit' : 'none of the edits')"
            + " + ' in a document ' + document.readyState; })()"))?.GetValue<string>() ?? "nothing it could say";
    }
    catch (Exception ex) when (ex is InvalidOperationException or TimeoutException or WebSocketException or JsonException)
    {
        shows = $"nothing it could say ({ex.Message})";
    }
    var verdict = WatchFailed() is { } gone ? gone
        : seen is null ? "no rebuild took the save"
        : ended is null ? "the rebuild was still running, so the runner is slow"
        : failed ? "the rebuild failed"
        : !heard.Any(h => h.Frame.StartsWith("rebuilt", StringComparison.Ordinal)) ? "the page did not hear the rebuild it was told of"
        : reloaded == 0 ? "the page heard the rebuild and did not reload"
        : "the page reloaded and does not show the edit";
    var said = lines.Where(l => l.At > saved && (l.Text.Contains("dotnet watch", StringComparison.Ordinal)
            || l.Text.Contains("[eQuantic.HotReload]", StringComparison.Ordinal)))
        .Select(l => l.Text.Trim()).TakeLast(10).ToList();
    var load = LoadAverage() is { } average ? average.ToString("F1", CultureInfo.InvariantCulture) : "unknown";
    return $"It stopped where {verdict}: the server {(seen is { } s ? $"took the save {s - saved:F0}ms after it" : "never said a rebuild took it")}"
        + (ended is { } e ? $", and {(failed ? "said the rebuild failed" : "told the page")} {e - saved:F0}ms after it" : "")
        + $"; the page's streams heard [{string.Join(", ", heard.Select(h => h.Times > 1 ? $"{h.Frame} x{h.Times}" : h.Frame))}]; {documents.Count} documents started since the save, "
        + $"{reloaded} of them the rebuild's; the browser shows {shows}; dotnet watch and the server said: "
        + $"{(said.Count > 0 ? string.Join(" | ", said) : "nothing")}; the load is {load}.";
}

async Task<Dictionary<string, double>> MeasureWeb(string marker, double saved)
{
    // The edit is on screen once the browser runs the code that draws it: a document the server's
    // rebuild reloaded, drawing the text. A draw before that would come from a reload of something
    // else (dotnet watch's own refresh did that, with the patched server's markup and the old modules,
    // until #1275), and it is reported apart, as "early".
    JsonNode? state = null;
    JsonNode? settled = null;
    // The save is waited for up to five minutes, which a cold rebuild on a loaded runner has needed half of; no
    // longer than a minute once the server has told the page of the rebuild or said it failed; and not at all once
    // dotnet watch has failed (#2403). A save no rebuild has taken yet is waited for like any other: one that
    // arrives during a rebuild is taken by the next, whose start the server says only when that one ends, so on a
    // slow runner no line names it for as long as the rebuild before it runs.
    var waited = Stopwatch.StartNew();
    while (true)
    {
        state = await page!.Evaluate("sessionStorage.getItem('eq-edit-to-view')") is JsonValue text
            ? JsonNode.Parse(text.GetValue<string>()) : state;
        if (state is not null)
        {
            var rebuilds = state["documents"]!.AsArray()
                .Where(d => d!["rebuild"]!.GetValue<bool>() && d["origin"]!.GetValue<double>() > saved)
                .Select(d => d!["origin"]!.GetValue<double>()).ToHashSet();
            settled = state["draws"]!.AsArray().LastOrDefault(d => d!["marker"]!.GetValue<string>() == marker
                && rebuilds.Contains(d["document"]!.GetValue<double>()));
            if (settled is not null) break;
        }
        var reached = Reached(saved);
        if (waited.Elapsed > TimeSpan.FromMinutes(5)
            || WatchFailed() is not null
            || (reached.Ended is { } ended && Now() - ended > 60_000))
            throw new TimeoutException($"the browser did not draw \"{marker}\" in a document the rebuild reloaded"
                + (waited.Elapsed.TotalSeconds >= 1 ? $" in {waited.Elapsed.TotalSeconds:F0}s" : "")
                + $". {await WhatTheSaveReached(saved, state)}");
        await Task.Delay(25);
    }
    var drawnAt = settled!["at"]!.GetValue<double>();
    var document = settled["document"]!.GetValue<double>();

    // The boot says whether it hydrates only once the page's module has arrived, and the server's
    // markup already holds the edit, so the marker settles at parse, before the boot has decided: the
    // verdict is read once the boot gives one. Read off the snapshot the marker settled in, it judged
    // a page whose boot had not decided yet, and every signal of the server said it hydrated (#1373).
    var verdict = TimeSpan.FromSeconds(30);
    try
    {
        await Until(async () =>
        {
            state = await page!.Evaluate("sessionStorage.getItem('eq-edit-to-view')") is JsonValue text
                ? JsonNode.Parse(text.GetValue<string>()) : state;
            var mine = state!["documents"]!.AsArray().FirstOrDefault(d => d!["origin"]!.GetValue<double>() == document);
            return mine?["hydrated"] is not null || mine?["drew"] is not null;
        }, verdict, "the boot gave no verdict");
    }
    catch (TimeoutException)
    {
        // Judged below: a boot that neither hydrated nor said why it drew over in this long drew over.
    }

    var parts = new Dictionary<string, double> { ["total"] = drawnAt - saved };
    var draws = state!["draws"]!.AsArray().Where(d => d!["marker"]!.GetValue<string>() == marker).ToList();
    parts["early"] = draws.Min(d => d!["at"]!.GetValue<double>()) - saved;
    // How many times the text went away again before it stayed, and how many documents the edit took.
    parts["flips"] = state["timeline"]!.AsArray().Count(t => t!["marker"]!.GetValue<string>() == marker
        && !t["present"]!.GetValue<bool>());
    parts["documents"] = state["documents"]!.AsArray().Count(d => d!["origin"]!.GetValue<double>() > saved);

    // ONE reload per save, the rebuild's, into markup that holds the edit, which the page hydrates
    // without a warning (#1275). Each of those is a behaviour, not a number to budget, so a run that
    // breaks one fails whatever its time.
    var reloaded = state["documents"]!.AsArray().First(d => d!["origin"]!.GetValue<double>() == document)!;
    if (parts["documents"] != 1)
        failures.Add($"\"{marker}\": the save reloaded the page {parts["documents"]:F0} times, where once is the rebuild's");
    if (reloaded["hydrated"]?.GetValue<bool>() != true)
        failures.Add($"\"{marker}\": the rebuild's document drew over the server's markup instead of hydrating it. {WhyItDrewOver(state, reloaded, saved)}");
    if (reloaded["warned"]?.GetValue<bool>() == true)
        failures.Add($"\"{marker}\": the rebuild's document warned while it hydrated, so the server's markup and the modules disagree");

    // Every boundary below is read off a clock that was there: eqc's own, and the browser's, whose new
    // document starts the moment the runtime asks for the reload (before the old one is even hidden,
    // which is why the old one's leaving is no boundary). Only the rebuild's start is a line dotnet
    // watch passes on late, and it cancels out of the sum.
    var started = LineAfter(saved, "[eQuantic.HotReload] a source changed, rebuilding");
    var eqc = File.Exists(timings)
        ? File.ReadAllLines(timings).Select(l => JsonNode.Parse(l)!)
            .LastOrDefault(t => t["started"]!.GetValue<double>() > saved && t["ended"]!.GetValue<double>() < drawnAt)
        : null;
    if (started is { } from && eqc is not null)
    {
        var eqcStarted = eqc["started"]!.GetValue<double>();
        var eqcEnded = eqc["ended"]!.GetValue<double>();
        var bunMs = eqc["bunMs"]!.GetValue<double>();
        parts["wait"] = from - saved;
        // MSBuild before eqc and after it, up to the page starting the reload the rebuild asked for: the
        // stream's message and the state's capture ride in the second half, both measured in milliseconds.
        parts["msbuild"] = (eqcStarted - from) + (document - eqcEnded);
        parts["eqc"] = eqcEnded - eqcStarted - bunMs;
        parts["bun"] = bunMs;
        // The work the save did, as eqc counted it (#1909). An eqc that counts nothing (an older one) says
        // nothing here, and a budget that names a count fails as unmeasured.
        if (eqc["kept"] is JsonValue kept) parts["kept"] = kept.GetValue<bool>() ? 1 : 0;
        foreach (var (count, name) in new[] { ("compiled", "compiled"), ("modules", "modules"), ("bundled", "bundled"), ("walked", "walked") })
            if (eqc[count] is JsonValue value) parts[name] = value.GetValue<double>();
        if (eqc["bundledBytes"] is JsonValue bytes) parts["bundledKb"] = Math.Round(bytes.GetValue<double>() / 1024, 1);
    }
    parts["replay"] = drawnAt - document;
    return parts;
}

// The page loaded into the browser, a new document of it: at the start, and before a save is made again (#2403).
async Task LoadThePage()
{
    var before = (await page!.Evaluate("performance.timeOrigin"))?.GetValue<double>() ?? 0;
    await page.Send("Page.navigate", new { url = $"http://127.0.0.1:{port}{route}" });
    // The document the navigation started, loaded: the one before it held the same config, and its context
    // goes away under an evaluation, which then answers nothing.
    var loaded = $"performance.timeOrigin > {before.ToString("R", CultureInfo.InvariantCulture)} && document.readyState === 'complete' && !!window.__EQ_CONFIG";
    await Until(async () =>
    {
        try { return await page.Evaluate(loaded) is JsonValue v && v.GetValue<bool>(); }
        catch (InvalidOperationException) { return false; }
    }, TimeSpan.FromMinutes(2), "the page did not load");
    // The page opens its stream to the server once it has started; a save before that is a save
    // nobody is told about.
    await Task.Delay(TimeSpan.FromSeconds(2));
}

async Task<(Process, Cdp)> OpenBrowser()
{
    var executable = Environment.GetEnvironmentVariable("EQ_CHROME")
        ?? (OperatingSystem.IsMacOS() ? "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" : "google-chrome");
    var profile = Path.Combine(scratch, "chrome");
    var start = new ProcessStartInfo(executable) { RedirectStandardError = true, RedirectStandardOutput = true };
    foreach (var argument in new[] { "--headless=new", "--remote-debugging-port=0", $"--user-data-dir={profile}",
        "--no-first-run", "--no-default-browser-check", "--window-size=1440,900", "about:blank" })
        start.ArgumentList.Add(argument);
    var process = Process.Start(start) ?? throw new InvalidOperationException($"{executable} did not start");
    process.ErrorDataReceived += (_, _) => { };
    process.OutputDataReceived += (_, _) => { };
    process.BeginErrorReadLine();
    process.BeginOutputReadLine();
    // Chrome writes the port it took to its profile once DevTools listens.
    var portFile = Path.Combine(profile, "DevToolsActivePort");
    await Until(() => Task.FromResult(File.Exists(portFile) && File.ReadAllLines(portFile).Length > 0),
        TimeSpan.FromSeconds(30), "Chrome did not open DevTools");
    var devtools = int.Parse(File.ReadAllLines(portFile)[0], CultureInfo.InvariantCulture);
    using var http = new HttpClient();
    var targets = JsonNode.Parse(await Cdp.Within("Chrome did not list its pages",
        token => http.GetStringAsync($"http://127.0.0.1:{devtools}/json/list", token)))!.AsArray();
    var socket = targets.First(t => t!["type"]!.GetValue<string>() == "page")!["webSocketDebuggerUrl"]!.GetValue<string>();
    return (process, await Cdp.Connect(new Uri(socket)));
}

// ---- the desktop -----------------------------------------------------------------------------

// How far an edit the window did not draw got: what dotnet watch said after the save, and what the app
// said of it, the edit arriving and the windows it woke. A failure named none of them, so an edit that
// never reached the app could not be told apart from one a window never drew (#1473).
string WhyItWasNotDrawn(double saved)
{
    var watchSaid = lines.Where(l => l.At > saved && l.Text.Contains("dotnet watch", StringComparison.Ordinal))
        .Select(l => l.Text.Trim()).TakeLast(12).ToList();
    var appSaid = lines.Where(l => l.At > saved && l.Text.Contains("[eQuantic.HotReload]", StringComparison.Ordinal))
        .Select(l => l.Text.Trim()).TakeLast(6).ToList();
    var running = watch switch
    {
        null => "not started",
        { HasExited: false } => "running",
        _ => $"gone (exit code {watch.ExitCode})",
    };
    return $"dotnet watch said: {(watchSaid.Count > 0 ? string.Join(" | ", watchSaid) : "nothing")}; "
        + $"the app said: {(appSaid.Count > 0 ? string.Join(" | ", appSaid) : "nothing, so no edit reached it")}; "
        + $"dotnet watch is {running}.";
}

async Task<Dictionary<string, double>> MeasureDesktop(double saved)
{
    var drew = new Regex(@"\[eQuantic\.HotReload\] drew the edit (\d+)ms after it was applied");
    (double At, string? Text) line = default;
    try
    {
        await Until(() =>
        {
            line = lines.FirstOrDefault(l => l.At > saved && drew.IsMatch(l.Text));
            return Task.FromResult(line.Text is not null);
        }, TimeSpan.FromMinutes(5), "the window did not draw the edit");
    }
    catch (TimeoutException timedOut)
    {
        throw new TimeoutException($"{timedOut.Message}. {WhyItWasNotDrawn(saved)}");
    }
    var frame = double.Parse(drew.Match(line.Text!).Groups[1].Value, CultureInfo.InvariantCulture);
    return new Dictionary<string, double>
    {
        ["total"] = line.At - saved,
        ["delta"] = line.At - frame - saved,
        ["frame"] = frame,
    };
}

// ---- the parts both share --------------------------------------------------------------------

// The saves a run makes: the ones asked for, the first of them cold, then one more at a time while no warm save has come
// under a time the budget names, up to MoreSaves (#2710). The pause grows, so the later ones are made well after the first.
static async Task MakeTheSaves(int asked, JsonObject? time, List<Dictionary<string, double>> measured,
    Func<int, Task<Dictionary<string, double>>> save, Func<TimeSpan, Task> pause)
{
    for (var run = 1; run <= asked || (run <= asked + MoreSaves && NoneIsUnder(time, measured.Skip(1))); run++)
    {
        if (run > 1) await pause(TimeSpan.FromSeconds(run <= asked ? 2 : Math.Min(2 * (run - asked), 14)));
        var parts = await save(run);
        parts["cold"] = run == 1 ? 1 : 0;
        measured.Add(parts);
    }
}

// Whether a time the budget names is one no warm save came under. A part nobody measured is not: more saves would not
// measure it either, and the budget fails on it by name.
static bool NoneIsUnder(JsonObject? time, IEnumerable<Dictionary<string, double>> warm) =>
    time?.Any(part => warm.Where(r => r.ContainsKey(part.Key)).Select(r => r[part.Key]).ToList() is { Count: > 0 } values
        && Math.Round(values.Min()) > part.Value!.GetValue<double>()) ?? false;

// The rule on how many saves are made, against the totals CI printed for the same work on 2026-12-22 (#2710) and against
// the saves a regression would make. No app is started and nothing is waited for.
static async Task<int> SelfTest()
{
    // Read as the budget file is.
    var ceiling = JsonNode.Parse("""{ "total": 1500 }""")!.AsObject();
    var failed = 0;
    async Task Case(string name, JsonObject? time, double[] warm, double after, int saves, bool under)
    {
        var measured = new List<Dictionary<string, double>>();
        var pauses = new List<double>();
        await MakeTheSaves(warm.Length + 1, time, measured,
            run => Task.FromResult(new Dictionary<string, double> { ["total"] = run == 1 ? 55_000 : run - 2 < warm.Length ? warm[run - 2] : after }),
            by => { pauses.Add(by.TotalSeconds); return Task.CompletedTask; });
        // One pause between two saves, none shorter than the one before it, and the ones before the saves nobody asked for
        // span two minutes when all of them are made: a runner slow for a while is given that while.
        var more = pauses.Skip(warm.Length).ToList();
        var ok = measured.Count == saves && NoneIsUnder(time, measured.Skip(1)) != under
            && pauses.Count == saves - 1 && pauses.SequenceEqual(pauses.Order())
            && more.Sum() < 180 && (more.Count < MoreSaves || more.Sum() >= 120);
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}: {measured.Count} saves, {(NoneIsUnder(time, measured.Skip(1)) ? "none" : "one")} under, {pauses.Sum():F0}s of pauses");
        if (!ok) failed++;
    }

    await Case("a fast runner (51004531792) makes the saves asked for", ceiling, [745, 507, 509], 500, saves: 4, under: true);
    await Case("a slower one under the ceiling (51025129380) does too", ceiling, [1152, 1284, 1399], 1400, saves: 4, under: true);
    await Case("one slow save among fast ones asks for no more", ceiling, [1898, 2488, 1074], 500, saves: 4, under: true);
    await Case("nor does a fast one before slow ones", ceiling, [507, 1898, 2488], 2488, saves: 4, under: true);
    await Case("a runner slow for a while (51047312003) passes on the first save under", ceiling, [2472, 2004, 1872], 1100, saves: 5, under: true);
    await Case("a save that became slow fails after every one of them", ceiling, [1510, 1507, 1509], 1505, saves: 4 + MoreSaves, under: false);
    await Case("and on a slow runner too", ceiling, [3472, 3004, 2872], 2500, saves: 4 + MoreSaves, under: false);
    await Case("a run with no budget makes the saves asked for", null, [2472, 2004, 1872], 1872, saves: 4, under: true);
    await Case("a part nobody measured asks for no more", JsonNode.Parse("""{ "paint": 10 }""")!.AsObject(), [2472, 2004, 1872], 1872, saves: 4, under: true);
    Console.WriteLine(failed == 0 ? "The edit-to-view rule's self-test passed all 9 cases." : $"::error::{failed} of the edit-to-view rule's cases failed");
    return failed == 0 ? 0 : 1;
}

// dotnet watch gone, in its own words: it said an unexpected error ended it, or its process exited. A save made then
// is drawn by nothing, so it is neither waited for nor made again, and the failure says what ended it (#2403): the
// first one measured "the rebuild was still running" for 300 seconds over a dotnet watch that had crashed.
string? WatchFailed()
{
    const string Crash = "An unexpected error occurred";
    if (lines.FirstOrDefault(l => l.At >= watchStarted && l.Text.Contains("dotnet watch", StringComparison.Ordinal)
        && l.Text.Contains(Crash, StringComparison.Ordinal)).Text is { } said)
        return $"dotnet watch failed, saying \"{said[said.IndexOf(Crash, StringComparison.Ordinal)..].Trim()}\"";
    return watch is { HasExited: true } ? $"dotnet watch exited, with code {watch.ExitCode}" : null;
}

// One save, the file changed to show the marker, timed to the screen that shows it.
async Task<Dictionary<string, double>> Save(string marker)
{
    if (page is not null) await page.Evaluate($"sessionStorage.setItem('eq-edit-to-view:marker', {JsonSerializer.Serialize(marker)})");
    // The machine's load as the edit is saved: a median taken at a load average of 80 says little
    // about one at 5, so each run carries the load it ran under.
    var load = LoadAverage();
    var saved = Now();
    File.WriteAllText(file, original.Replace(literal, JsonSerializer.Serialize(marker), StringComparison.Ordinal));
    var parts = target == "web" ? await MeasureWeb(marker, saved) : await MeasureDesktop(saved);
    if (load is { } average) parts["load"] = average;
    return parts;
}

Process StartWatch()
{
    var start = new ProcessStartInfo("dotnet")
    {
        WorkingDirectory = root,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    foreach (var argument in new[] { "watch", "--project", project, "--non-interactive", "run", "--no-launch-profile" })
        start.ArgumentList.Add(argument);
    start.Environment["EQC_TIMINGS"] = timings;
    start.Environment["DOTNET_WATCH_SUPPRESS_LAUNCH_BROWSER"] = "1";
    start.Environment["DOTNET_WATCH_SUPPRESS_EMOJIS"] = "1";
    if (target == "web")
    {
        // As a developer runs it: Development, on a port of its own.
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
    }
    watchStarted = Now();
    var process = Process.Start(start) ?? throw new InvalidOperationException("dotnet watch did not start");
    process.OutputDataReceived += (_, e) => { if (e.Data is { } text) lines.Enqueue((Now(), text)); };
    process.ErrorDataReceived += (_, e) => { if (e.Data is { } text) lines.Enqueue((Now(), text)); };
    process.BeginOutputReadLine();
    process.BeginErrorReadLine();
    return process;
}

double? LineAfter(double after, string text) =>
    lines.Where(l => l.At >= after && l.Text.Contains(text, StringComparison.Ordinal)).Select(l => (double?)l.At).FirstOrDefault();

async Task WaitForAnswer(string url, TimeSpan limit)
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    // A dotnet watch that exits before the app answers is started once more: on a runner at a load of 200
    // its first start has ended before the app answered with nothing in the tree to blame (#1909). The
    // first exit is said, with what dotnet watch said last, its exit code and the load, and a second one
    // fails the run with the same, so a start that cannot succeed is never taken for a slow edit.
    var restarted = false;
    await Until(async () =>
    {
        if (watch!.HasExited)
        {
            var why = WhyWatchExited();
            if (restarted) throw new InvalidOperationException($"dotnet watch exited twice before the app answered. {why}");
            Console.WriteLine($"::warning::dotnet watch exited before the app answered, so it is started once more. {why}");
            restarted = true;
            watch.Dispose();
            watch = StartWatch();
            return false;
        }
        try { return (await http.GetAsync(url)).StatusCode == HttpStatusCode.OK; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { return false; }
    }, limit, $"{url} did not answer");
}

// What a dotnet watch that exited said last, its exit code, and the machine's load as it went.
string WhyWatchExited()
{
    var said = lines.Select(l => l.Text.Trim()).Where(t => t.Length > 0).TakeLast(12).ToList();
    var load = LoadAverage() is { } average ? average.ToString("F1", CultureInfo.InvariantCulture) : "unknown";
    return $"Exit code {watch!.ExitCode}, at a load of {load}; it said: {(said.Count > 0 ? string.Join(" | ", said) : "nothing")}.";
}

static async Task Until(Func<Task<bool>> condition, TimeSpan limit, string failure)
{
    var clock = Stopwatch.StartNew();
    while (!await condition())
    {
        if (clock.Elapsed > limit) throw new TimeoutException($"{failure} in {limit.TotalSeconds:F0}s");
        await Task.Delay(25);
    }
}

static double Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

// The one-minute load average, where the system says it: /proc/loadavg on Linux, vm.loadavg on macOS
// (`{ 26.79 34.42 47.38 }`). Null on a system that says neither.
static double? LoadAverage()
{
    try
    {
        string? text = null;
        if (File.Exists("/proc/loadavg")) text = File.ReadAllText("/proc/loadavg");
        else if (OperatingSystem.IsMacOS())
        {
            using var sysctl = Process.Start(new ProcessStartInfo("sysctl", ["-n", "vm.loadavg"]) { RedirectStandardOutput = true });
            text = sysctl?.StandardOutput.ReadToEnd();
            sysctl?.WaitForExit();
        }
        var first = text?.Split([' ', '{', '}'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return double.TryParse(first, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var load) ? load : null;
    }
    catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception)
    {
        return null;
    }
}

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

static double Median(double[] sorted) =>
    sorted.Length % 2 == 1 ? sorted[sorted.Length / 2] : (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2;

static JsonObject Round(Dictionary<string, double> parts) =>
    new(parts.Where(p => p.Key != "cold").Select(p => KeyValuePair.Create(p.Key, (JsonNode?)Math.Round(p.Value))));

// The counts (#1909) are said as counts, the kilobytes as kilobytes and the rest as milliseconds.
static string Describe(Dictionary<string, double> parts) =>
    string.Join(", ", parts.Where(p => p.Key != "cold")
        .Select(p => p.Key is "flips" or "documents" or "kept" or "walked" or "compiled" or "modules" or "bundled" or "retried" ? $"{p.Key} {p.Value:F0}"
            : p.Key is "bundledKb" ? $"bundled {p.Value:0.#}KB"
            : p.Key is "load" ? $"load {p.Value:F1}" : $"{p.Key} {p.Value:F0}ms"));

void WriteSummary()
{
    var text = new StringBuilder();
    text.Append("### Edit to view: ").Append(target).Append(", the fastest warm save against a bar of ").Append(BarMs).Append("ms, and the work each save did\n\n");
    text.Append("| part | min | median | max | cold |\n|---|---:|---:|---:|---:|\n");
    var coldRun = measured.FirstOrDefault(r => r["cold"] == 1);
    foreach (var name in partNames)
    {
        if (summary[name] is not JsonObject part) continue;
        var coldValue = coldRun is not null && coldRun.TryGetValue(name, out var c) ? $"{c:F0}" : "";
        text.Append($"| {name} | {part["min"]} | {part["median"]} | {part["max"]} | {coldValue} |\n");
    }
    Console.WriteLine();
    Console.Write(text);
    if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } stepSummary)
        File.AppendAllText(stepSummary, text + "\n");
}

// What each new document records: when it started, and when it drew the edit's text. In
// sessionStorage, which a reload keeps, so the documents a reload replaces leave their answers behind.
// The text is looked for in what is ADDED, never by reading the whole page, which would force a layout
// on every mutation and slow down exactly what is being timed.
partial class Program
{
    const string Observer = """
        (() => {
          const key = 'eq-edit-to-view';
          const read = () => JSON.parse(sessionStorage.getItem(key) || '{"documents":[],"draws":[],"timeline":[],"frames":[]}');
          const write = (state) => sessionStorage.setItem(key, JSON.stringify(state));
          const origin = performance.timeOrigin;
          const state = read();
          // The runtime leaves __eq_hmr__ behind just before it reloads for a rebuild, and boot reads it
          // after this runs: a document started by anything else (dotnet watch's own refresh) finds none.
          const hmr = sessionStorage.getItem('__eq_hmr__');
          // What the reload carried for the boot: whether the stream said the server holds the edit (#1373).
          let told = null;
          try { told = hmr === null ? null : JSON.parse(hmr).hydrate === true; } catch { told = null; }
          state.documents.push({ origin, rebuild: hmr !== null, told });
          write(state);
          // Every frame this document's stream receives, with what it said: a document that drew over is
          // explained by the frame that reloaded it (#1373).
          const listen = EventSource.prototype.addEventListener;
          const hear = (name, data) => {
            const heard = read();
            (heard.frames = heard.frames || []).push({ document: origin, name, data, at: performance.timeOrigin + performance.now() });
            write(heard);
          };
          EventSource.prototype.addEventListener = function (type, listener, options) {
            if (type === 'rebuilt' || type === 'server') listen.call(this, type, (event) => hear(type, event.data));
            // And the stream's own drops and returns, with its state after (2 is closed, for good): a save
            // the page never heard of is told apart from one it heard and did not reload for (#2403).
            if (type === 'rebuilt') {
              listen.call(this, 'error', () => hear('error', String(this.readyState)));
              listen.call(this, 'open', () => hear('open', String(this.readyState)));
            }
            return listen.call(this, type, listener, options);
          };
          // Whether the server rendered this document, which the boot hydrates only when it did.
          document.addEventListener('DOMContentLoaded', () => {
            const config = window.__EQ_CONFIG;
            if (config) { const noted = read(); const mine = noted.documents.find((d) => d.origin === origin); if (mine) { mine.ssr = config.ssr === true; write(noted); } }
          });
          // What the boot says in Development as it starts on the server's markup: that it hydrates it,
          // and any warning hydrating it raised. Heard here, before the boot runs, and passed on.
          const note = (field, value = true) => {
            const noted = read();
            const mine = noted.documents.find((d) => d.origin === origin);
            if (mine) { mine[field] = value; write(noted); }
          };
          const log = console.log.bind(console);
          const warn = console.warn.bind(console);
          console.log = (...args) => {
            if (typeof args[0] === 'string' && args[0].startsWith('Hydrating:')) note('hydrated');
            // The boot's own reason for drawing over, in Development (#1373).
            if (typeof args[0] === 'string' && args[0].startsWith('Drawing over:')) note('drew', args[0]);
            log(...args);
          };
          console.warn = (...args) => {
            if (args.some((a) => typeof a === 'string' && a.includes('Hydration warnings'))) note('warned');
            warn(...args);
          };
          let present = false;
          new MutationObserver(() => {
            const marker = sessionStorage.getItem(key + ':marker');
            if (!marker || !document.body) return;
            // textContent forces no layout, unlike innerText, so looking costs the page nothing it draws.
            const now = document.body.textContent.includes(marker);
            if (now === present) return;
            present = now;
            const changed = read();
            changed.timeline.push({ marker, document: origin, at: performance.timeOrigin + performance.now(), present: now });
            write(changed);
            if (!now) return;
            requestAnimationFrame(() => requestAnimationFrame((time) => {
              const drawn = read();
              drawn.draws.push({ marker, document: origin, at: performance.timeOrigin + time });
              write(drawn);
            }));
          }).observe(document, { childList: true, subtree: true, characterData: true });
        })();
        """;
}

/// <summary>
/// Enough of the DevTools Protocol to drive one page: a command and its answer, each wait bounded and named (#2412). The
/// goldens check carries its own (<c>check-cross-target-goldens.cs</c>), since a file-based program reads one file.
/// </summary>
sealed class Cdp : IAsyncDisposable
{
    // How long Chrome has for any one of them: to list its pages, to accept the socket, to take a command and answer it.
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    private readonly ClientWebSocket _socket = new();
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonNode>> _pending = new();
    private readonly CancellationTokenSource _closing = new();
    private Task? _reading;
    private int _next;

    public static async Task<Cdp> Connect(Uri endpoint)
    {
        var cdp = new Cdp();
        await Within("Chrome did not accept the DevTools socket", async token =>
        {
            await cdp._socket.ConnectAsync(endpoint, token);
            return true;
        });
        cdp._reading = cdp.Read();
        return cdp;
    }

    public async Task<JsonNode> Send(string method, object? parameters = null)
    {
        var id = Interlocked.Increment(ref _next);
        var answer = new TaskCompletionSource<JsonNode>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[id] = answer;
        var message = JsonSerializer.SerializeToUtf8Bytes(new { id, method, @params = parameters ?? new { } });
        var result = await Within($"Chrome did not answer {method}", async token =>
        {
            await _socket.SendAsync(message, WebSocketMessageType.Text, true, token);
            return await answer.Task;
        });
        if (result["error"] is { } error) throw new InvalidOperationException($"{method}: {error.ToJsonString()}");
        return result["result"]!;
    }

    /// <summary>The work's result, or a <see cref="TimeoutException"/> that says what did not happen in time.</summary>
    public static async Task<T> Within<T>(string failure, Func<CancellationToken, Task<T>> work)
    {
        using var bound = new CancellationTokenSource(Limit);
        try
        {
            // The wait ends at the bound whether or not the work heeds the token.
            return await work(bound.Token).WaitAsync(bound.Token);
        }
        catch (OperationCanceledException) when (bound.IsCancellationRequested)
        {
            throw new TimeoutException($"{failure} in {Limit.TotalSeconds:F0}s");
        }
    }

    /// <summary>The value an expression evaluates to in the page's current document.</summary>
    public async Task<JsonNode?> Evaluate(string expression) =>
        (await Send("Runtime.evaluate", new { expression, returnByValue = true }))["result"]?["value"];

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
                if (node?["id"] is JsonValue id && _pending.TryRemove(id.GetValue<int>(), out var answer)) answer.SetResult(node);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException)
        {
            // The page went away with the browser.
        }
    }

    public async ValueTask DisposeAsync()
    {
        _closing.Cancel();
        if (_reading is not null) await _reading;
        _socket.Dispose();
    }
}
