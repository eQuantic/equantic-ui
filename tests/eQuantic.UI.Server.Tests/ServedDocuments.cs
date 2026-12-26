using System.IO.Compression;
using System.Net;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The size of a document the dashboard sample serves, from this checkout or from the commit a change is measured from
/// (#2878). A change's delta is what it moved a page by, so the page is measured on both sides: taken against the records,
/// what <c>main</c> had moved under the budget's margin with no delta went into every open change's own, and was counted
/// once for each of them.
/// </summary>
internal static class ServedDocuments
{
    private const string Sample = "samples/DefaultUIDashboard";

    /// <summary>The configuration this suite is built in, and so the sample beside it: the commit's is built the same way.</summary>
#if DEBUG
    private const string Configuration = "Debug";
#else
    private const string Configuration = "Release";
#endif

    /// <summary>
    /// The bytes of <paramref name="route"/>'s document, or null where the site has no such page. Asked for in English, which
    /// the sample supports, and of <c>localhost</c>, since a document writes its own address: neither the machine's culture nor
    /// the port a site listens on decides its size.
    /// </summary>
    public static async Task<long?> SizeOf(HttpClient client, string route)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.AcceptLanguage.ParseAdd("en");
        request.Headers.Host = "localhost";
        using var response = await client.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadAsByteArrayAsync()).LongLength;
    }

    /// <summary>
    /// What <paramref name="commit"/>'s own sample serves for each of <paramref name="routes"/>, built from that commit's files
    /// in a folder of its own and run as it ships. A route it does not declare is not in the answer.
    /// </summary>
    public static async Task<IReadOnlyDictionary<string, long>> SizesAt(string root, string commit, IEnumerable<string> routes)
    {
        var work = ChangeGrowth.TemporaryFolder("eq-documents-base-");
        try
        {
            Extract(root, commit, work);
            var sample = Path.Combine(work, Sample);
            var (built, said, error) = ChildProcess.Dotnet(["build", sample, "-c", Configuration, "-nologo", "-v:q"], TimeSpan.FromMinutes(15));
            built.Should().Be(0, $"{commit}'s dashboard builds: {said}{error}");
            return await Serve(Path.Combine(sample, "bin", Configuration, "net10.0", "DefaultUIDashboard.dll"), sample, routes);
        }
        finally
        {
            Directory.Delete(work, recursive: true);
        }
    }

    /// <summary>The commit's files under <paramref name="work"/>, without the buns of the other machines, 200 MB no build of
    /// this one reads.</summary>
    private static void Extract(string root, string commit, string work)
    {
        var own = Path.GetRelativePath(root, EmbeddedBun.Archive(root)!).Replace('\\', '/');
        var (listed, files, listError) = ChildProcess.Git(["-C", root, "ls-tree", "-r", "--name-only", commit, "--", "src"], TimeSpan.FromMinutes(1));
        listed.Should().Be(0, $"git lists {commit}'s sources: {listError}");
        var others = files.Split('\n').Where(file => file.Contains("/tools/bun/", StringComparison.Ordinal) && file != own);
        var archive = Path.Combine(work, "sources.zip");
        var (archived, _, archiveError) = ChildProcess.Git(
            ["-C", root, "archive", "--format=zip", "-o", archive, commit, "--", ".", .. others.Select(file => $":(exclude){file}")],
            TimeSpan.FromMinutes(5));
        archived.Should().Be(0, $"git archives {commit}: {archiveError}");
        ZipFile.ExtractToDirectory(archive, work);
        File.Delete(archive);
    }

    /// <summary>Runs the built sample from its own folder, in Production as <see cref="DashboardSite"/> hosts this checkout's,
    /// on a port the system picks, and asks it for each route.</summary>
    private static async Task<IReadOnlyDictionary<string, long>> Serve(string program, string folder, IEnumerable<string> routes)
    {
        using var site = ChildProcess.Started("dotnet", [program, "--urls", "http://127.0.0.1:0"], folder,
            [new("ASPNETCORE_ENVIRONMENT", "Production"), new("DOTNET_ENVIRONMENT", "Production")]);
        try
        {
            var listening = new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously);
            var said = new System.Collections.Concurrent.ConcurrentQueue<string>();
            void Hear(string? line)
            {
                if (line is null) return;
                said.Enqueue(line);
                const string Address = "Now listening on: ";
                if (line.IndexOf(Address, StringComparison.Ordinal) is var at and >= 0) listening.TrySetResult(new Uri(line[(at + Address.Length)..].Trim()));
            }
            site.OutputDataReceived += (_, line) => Hear(line.Data);
            site.ErrorDataReceived += (_, line) => Hear(line.Data);
            site.BeginOutputReadLine();
            site.BeginErrorReadLine();
            var first = await Task.WhenAny(listening.Task, site.WaitForExitAsync(), Task.Delay(TimeSpan.FromMinutes(2)));
            first.Should().BeSameAs(listening.Task, "the commit's dashboard listens: " + string.Join('\n', said));

            using var client = new HttpClient { BaseAddress = await listening.Task };
            var sizes = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var route in routes)
                if (await SizeOf(client, route) is { } bytes) sizes[route] = bytes;
            return sizes;
        }
        finally
        {
            if (!site.HasExited) site.Kill(entireProcessTree: true);
            await site.WaitForExitAsync();
        }
    }
}
