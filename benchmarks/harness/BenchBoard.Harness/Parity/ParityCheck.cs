using System.Security.Cryptography;
using System.Text;
using BenchBoard.Data;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Measurement;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Parity;

/// <summary>
/// The check that runs before anything is measured: the same gestures, driven by the same ids, must leave the
/// three apps with the same DOM at every step. A difference is a benchmark bug, and it fails the run, because
/// a timing of two apps that do different things compares nothing.
/// </summary>
public sealed class ParityCheck(BenchBrowser browser, PageScripts scripts, int proxyPort, ParityScript script)
{
    public async Task<(ParityResult Result, IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<string>>> Lines)> RunAsync(
        IReadOnlyList<Framework> frameworks)
    {
        var pageErrors = new List<string>();
        var results = new Dictionary<string, IReadOnlyList<ParityStepResult>>();
        var lines = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>>();
        foreach (var framework in frameworks)
        {
            var steps = new List<ParityStepResult>();
            var full = new List<IReadOnlyList<string>>();
            foreach (var segment in script.Segments)
            {
                await Drive(framework, segment, steps, full, pageErrors);
            }

            results[framework.Id] = steps;
            lines[framework.Id] = full;
        }

        var differences = new ParityComparison(results, lines).Differences();
        differences.AddRange(Oracle(frameworks, lines));
        differences.AddRange(pageErrors);
        return (new ParityResult(results, differences), lines);
    }

    private async Task Drive(Framework framework, ParitySegment segment, List<ParityStepResult> steps, List<IReadOnlyList<string>> full, List<string> pageErrors)
    {
        await using var context = await browser.NewContextAsync();
        await using var measured = await MeasuredPage.OpenAsync(context, NetworkProfile.Unthrottled, scripts, segment.Route, probeIntervalMs: 600);
        await measured.NavigateAsync(framework.Url(proxyPort, segment.Route.Path));
        try
        {
            await measured.WaitForFirstClickAsync(TimeSpan.FromSeconds(60));
        }
        catch (TimeoutException)
        {
            throw new InvalidOperationException($"{framework.Id} {segment.Route.Path}: the first working click never worked within 60 seconds.");
        }

        var page = new BenchBoardPage(measured.Page, scripts);
        foreach (var step in segment.Steps)
        {
            await step.Gesture(page);
            var read = await page.ReadSettledAsync();
            var name = $"{segment.Name}: {step.Name}";
            steps.Add(new ParityStepResult(name, Digest(read), read.Count, read.Take(30).ToArray()));
            full.Add(read);
        }

        foreach (var error in measured.PageErrors) pageErrors.Add($"{framework.Id} {segment.Route.Path}: the page threw '{error.Split('\n')[0]}'");
    }

    private static string Digest(IReadOnlyList<string> lines) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))));

    /// <summary>
    /// What no framework's agreement with another can show: that they agree on the right thing. The list's
    /// first item is the generator's, and a valid entry's reference is the one the shared record computes.
    /// </summary>
    private static IEnumerable<string> Oracle(IReadOnlyList<Framework> frameworks, IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<string>>> lines)
    {
        var first = new DataGenerator().Items(100)[0];
        var expectedName = $"item-1-name={first.Name}";
        var reference = Receipt.Of(new FormEntry("Ada Lovelace", "ada@example.com", "36", "London", "United Kingdom",
            "Analytical Engines", "A message that is long enough", true)).Reference;
        var expectedConfirmation = $"confirmation=Thanks Ada Lovelace, your reference is {reference}";
        foreach (var framework in frameworks)
        {
            var all = lines[framework.Id].SelectMany(step => step).ToHashSet();
            if (!all.Contains(expectedName)) yield return $"{framework.Id}: the list never showed '{expectedName}', which the generator's seed gives";
            if (!all.Contains(expectedConfirmation)) yield return $"{framework.Id}: the form never showed '{expectedConfirmation}'";
        }
    }
}
