// The Native AOT image of a Photon app starts, draws and exits clean (#2204).
//
// A publish that ends is not an app that runs: the trimmer and the native compiler decide what the image holds,
// and what they dropped shows only when the code that needed it runs. A shell nothing references in code, a
// service the container builds by reflection, a COM wrapper: the first of them was an app that published green
// and died at launch saying no shell was referenced. So the image is RUN, and what it says is READ.
//
// The window loop prints one line after its last frame, and only a loop that ran that far writes it:
//
//   [photon] frames presented: 120 through the Reference backend (no Vulkan driver), 50 ms per frame
//
// The app is asked for `--Eq:Photon:MaxFrames N` frames, so it presents them and exits by itself. The check fails
// on every way of not having drawn:
//
//   - there is no executable, or it is not a native image (a managed assembly is not what was published);
//   - it did not exit by itself within the time, or exited with a code other than 0;
//   - it printed no frames line, or fewer frames than were asked for;
//   - a node's error boundary caught something (CONTAINED: the frame drew, with a red box where a component was),
//     or a font was not found, or the accessibility tree is empty or absent: the window drew and the app did not;
//   - it printed an unhandled exception.
//
// An exit code of 0 is never the proof by itself. The frames line is, and it names the backend the runner drew
// through (Vulkan where a driver exposes one, the Reference backend where none does), which is written into the
// job's summary so a pass says what it drew with.
//
// usage:
//   dotnet run scripts/check-aot-image.cs -- <executable> [--frames N] [--timeout seconds]
//   dotnet run scripts/check-aot-image.cs -- --self-test
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

if (args is ["--self-test"]) return SelfTest();

string? executable = null;
var frames = 120;
var timeout = 120;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--frames" when i + 1 < args.Length && int.TryParse(args[i + 1], out var n): frames = n; i++; break;
        case "--timeout" when i + 1 < args.Length && int.TryParse(args[i + 1], out var t): timeout = t; i++; break;
        default: executable = args[i]; break;
    }
}

if (executable is null)
{
    Console.WriteLine("::error::usage: check-aot-image.cs <executable> [--frames N] [--timeout seconds] | --self-test");
    return 2;
}
if (!File.Exists(executable))
{
    Console.WriteLine($"::error::there is no executable at {executable}: the publish never produced the image, so there is nothing to start");
    return 1;
}
var companions = ManagedCompanions(executable);
if (companions.Count > 0)
{
    Console.WriteLine($"::error::{executable} has {string.Join(", ", companions)} beside it: it is an apphost for a managed assembly, not a native image. The publish was not Native AOT, and a pass here would prove the wrong thing");
    return 1;
}

var info = new ProcessStartInfo(executable)
{
    RedirectStandardOutput = true,
    RedirectStandardError = true,
    UseShellExecute = false,
    WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(executable))!,
};
info.ArgumentList.Add("--Eq:Photon:MaxFrames");
info.ArgumentList.Add(frames.ToString());

var output = new StringBuilder();
using var process = new Process { StartInfo = info };
var sync = new object();
process.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (sync) output.AppendLine(e.Data); };
process.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (sync) output.AppendLine(e.Data); };

var clock = Stopwatch.StartNew();
try
{
    process.Start();
}
catch (Exception error)
{
    Console.WriteLine($"::error::the image did not start: {error.Message}");
    return 1;
}
process.BeginOutputReadLine();
process.BeginErrorReadLine();

var finished = process.WaitForExit(TimeSpan.FromSeconds(timeout));
if (!finished)
{
    process.Kill(entireProcessTree: true);
    process.WaitForExit();
}
else
{
    // The asynchronous readers drain after the exit, and the frames line is the last thing written.
    process.WaitForExit();
}

string text;
lock (sync) text = output.ToString();
Console.WriteLine("---- what the image printed ----");
Console.Write(text);
Console.WriteLine("---- end ----");

var verdict = Judge(text, finished, finished ? process.ExitCode : -1, frames, timeout);
foreach (var failure in verdict.Failures) Console.WriteLine($"::error::{failure}");
if (verdict.Failures.Count > 0) return 1;

var line = $"The native image started, presented {verdict.Presented} frames through {verdict.Backend}, built {verdict.Accessible} accessibility elements and exited 0 in {clock.Elapsed.TotalSeconds:F0} s.";
Console.WriteLine(line);
var summary = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
if (!string.IsNullOrEmpty(summary))
    File.AppendAllText(summary, $"### Native AOT image\n\n{line}\n");
return 0;

// ---------------------------------------------------------------------------------------------------------------

// A managed publish's executable is only the apphost, a native stub that starts the app's assembly, and it has
// that assembly (and the runtime's description of it) beside it. A Native AOT image has neither: it IS the app.
static List<string> ManagedCompanions(string path)
{
    var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
    var name = Path.GetFileNameWithoutExtension(path);
    return [.. new[] { $"{name}.dll", $"{name}.runtimeconfig.json", $"{name}.deps.json" }.Where(file => File.Exists(Path.Combine(directory, file)))];
}

// What the run says, read as the failures it shows: none is a pass.
static (List<string> Failures, int Presented, string Backend, int Accessible) Judge(string text, bool exited, int exitCode, int asked, int timeout)
{
    var failures = new List<string>();
    if (!exited)
        failures.Add($"the image did not exit by itself within {timeout} s, so it never reached the {asked} frames it was asked for");
    else if (exitCode != 0)
        failures.Add($"the image exited with {exitCode}, not 0");

    var presented = 0;
    var backend = "an unnamed backend";
    var frame = Regex.Matches(text, @"\[photon\] frames presented: (?<n>\d+)(?: through (?<backend>[^,\r\n]+?))?(?:,|\s+—|\r|\n|$)");
    if (frame.Count == 0)
    {
        failures.Add("the image printed no \"[photon] frames presented\" line, which only a window loop that ran to its end writes: it never drew");
    }
    else
    {
        var last = frame[^1];
        presented = int.Parse(last.Groups["n"].Value);
        if (last.Groups["backend"].Success) backend = last.Groups["backend"].Value.Trim();
        if (presented < asked)
            failures.Add($"the image presented {presented} frames of the {asked} it was asked for");
    }

    // What the frames line carries when the render caught something, and what the shell says about the tree.
    var summary = frame.Count > 0 ? text[frame[^1].Index..].Split('\n')[0] : "";
    if (summary.Contains("CONTAINED", StringComparison.Ordinal))
        failures.Add($"a component's error boundary caught something while the frames drew: {summary.Trim()}");
    if (summary.Contains("FACE NOT FOUND", StringComparison.Ordinal))
        failures.Add($"a font face the app asks for was not found: {summary.Trim()}");
    if (Regex.IsMatch(text, @"Unhandled exception|Fatal error|FailFast|Stack overflow", RegexOptions.IgnoreCase))
        failures.Add("the image printed an unhandled exception");

    var accessible = 0;
    var tree = Regex.Match(text, @"\[photon\] accessibility elements: (?<n>\d+)");
    if (tree.Success) accessible = int.Parse(tree.Groups["n"].Value);
    if (accessible == 0)
        failures.Add("the image reported no accessibility elements: its UI Automation tree is empty or never built");

    return (failures, presented, backend, accessible);
}

// ---------------------------------------------------------------------------------------------------------------

int SelfTest()
{
    var failures = 0;
    var cases = 0;
    void Expect(bool holds, string what)
    {
        cases++;
        if (holds) return;
        failures++;
        Console.WriteLine($"FAIL: {what}");
    }

    const string Drew =
        "[photon] presenting through the Reference backend (no Vulkan driver)\n"
        + "[photon] accessibility elements: 124\n"
        + "[photon] frames presented: 120 through the Reference backend (no Vulkan driver), 50 ms per frame\n";

    var good = Judge(Drew, true, 0, 120, 120);
    Expect(good.Failures.Count == 0 && good.Presented == 120 && good.Accessible == 124
        && good.Backend == "the Reference backend (no Vulkan driver)", "an image that drew, exited 0 and built its tree passes, and names its backend");

    var vulkan = Judge("[photon] accessibility elements: 9\n[photon] frames presented: 130 through Vulkan, 4 ms per frame\n", true, 0, 120, 120);
    Expect(vulkan.Failures.Count == 0 && vulkan.Backend == "Vulkan", "more frames than were asked for, through Vulkan, passes");

    Expect(Judge(Drew, true, 3, 120, 120).Failures.Count == 1, "a nonzero exit fails, with the frames line there");
    Expect(Judge(Drew, false, -1, 120, 120).Failures.Any(f => f.Contains("did not exit")), "an image that never exited fails");
    Expect(Judge("", true, 0, 120, 120).Failures.Any(f => f.Contains("never drew")), "a process that printed nothing never drew, whatever its exit code");
    Expect(Judge("[photon] accessibility elements: 124\n", true, 0, 120, 120).Failures.Any(f => f.Contains("never drew")), "a tree with no frames line never drew");
    Expect(Judge(Drew.Replace("presented: 120", "presented: 7"), true, 0, 120, 120).Failures.Any(f => f.Contains("7 frames of the 120")), "fewer frames than asked fails");
    Expect(Judge(Drew.Replace("per frame\n", "per frame — CONTAINED: StudioShell\n"), true, 0, 120, 120).Failures.Any(f => f.Contains("error boundary")),
        "a frame summary with a contained error fails: the window drew and the app did not");
    Expect(Judge(Drew.Replace("per frame\n", "per frame — FACE NOT FOUND: Inter\n"), true, 0, 120, 120).Failures.Any(f => f.Contains("font face")), "a missing face fails");
    Expect(Judge(Drew.Replace("accessibility elements: 124", "accessibility elements: 0"), true, 0, 120, 120).Failures.Any(f => f.Contains("accessibility")), "an empty tree fails");
    Expect(Judge(Drew.Replace("[photon] accessibility elements: 124\n", ""), true, 0, 120, 120).Failures.Any(f => f.Contains("accessibility")), "a tree never reported fails");
    Expect(Judge("Unhandled exception. System.InvalidOperationException\n" + Drew, true, 0, 120, 120).Failures.Any(f => f.Contains("unhandled")), "an unhandled exception fails even after frames");

    // The executable of a managed publish has its assembly beside it, and an image has nothing.
    var folder = Directory.CreateTempSubdirectory("check-aot-image-").FullName;
    try
    {
        var exe = Path.Combine(folder, "App.exe");
        File.WriteAllText(exe, "");
        Expect(ManagedCompanions(exe).Count == 0, "an executable alone is a native image");
        File.WriteAllText(Path.Combine(folder, "App.dll"), "");
        File.WriteAllText(Path.Combine(folder, "App.runtimeconfig.json"), "");
        Expect(ManagedCompanions(exe).SequenceEqual(["App.dll", "App.runtimeconfig.json"]), "an apphost with its assembly beside it is a managed publish, and a pass would prove the wrong thing");
    }
    finally
    {
        Directory.Delete(folder, true);
    }

    if (failures != 0)
    {
        Console.WriteLine($"check-aot-image self-test: {failures} of {cases} cases failed");
        return 1;
    }
    Console.WriteLine($"check-aot-image self-test: {cases} cases pass");
    return 0;
}
