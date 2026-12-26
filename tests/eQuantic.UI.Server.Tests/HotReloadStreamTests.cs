using System.Diagnostics;
using System.Text;
using eQuantic.UI.Server.HotReload;
using Microsoft.AspNetCore.Http;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What the rebuild stream tells a page, which is every reason the page has to reload (#1275). Each
/// save reloaded it twice: dotnet watch refreshed it as soon as the server took the edit, with the
/// modules from before it, and the rebuild reloaded it again seconds later. The stream now says
/// which run of the server the page talks to, when the modules are new and whether the server's
/// markup holds the edit too, and why a rebuild failed.
/// </summary>
public class HotReloadStreamTests
{
    /// <summary>The limit of an edit that a test brings itself. The wait ends when the edit comes, so no test reaches it: a
    /// runner whose threads are all taken resumed one after ten seconds, and the rebuild had given the edit up (#2927).</summary>
    private static readonly TimeSpan NeverReached = TimeSpan.FromMinutes(30);

    /// <summary>How long a test looks for what it knows is coming, which only a test that fails waits out.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(2);

    /// <summary>A stand-in compile that ends as <paramref name="compiled"/> says, with <paramref name="errors"/>.</summary>
    private static StandInCompiler Exits(bool compiled, params string[] errors) =>
        new(_ => new CompileOutcome(compiled, errors));

    private static HotReloadService Service(IModuleCompiler compiler, ServerEdits edits) =>
        new(Path.GetTempPath(), compiler, TimeSpan.FromSeconds(30), edits);

    /// <summary>What a page reads off the stream: every frame written to it, as it was written.</summary>
    private sealed class Page : Stream
    {
        private readonly StringBuilder _read = new();

        public string Heard
        {
            get
            {
                lock (_read) return _read.ToString();
            }
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            lock (_read) _read.Append(Encoding.UTF8.GetString(buffer, offset, count));
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            Write(buffer, offset, count);
            return Task.CompletedTask;
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            lock (_read) _read.Append(Encoding.UTF8.GetString(buffer.Span));
            return ValueTask.CompletedTask;
        }

        public override void Flush() { }
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }

    /// <summary>A page listening to <paramref name="service"/>, once its first frame has arrived.</summary>
    private static async Task<(Page Page, Task Listening, CancellationTokenSource Leave)> ListenAsync(HotReloadService service)
    {
        var page = new Page();
        var leave = new CancellationTokenSource();
        var context = new DefaultHttpContext { RequestAborted = leave.Token };
        context.Response.Body = page;
        var listening = service.HandleClient(context);
        var clock = Stopwatch.StartNew();
        while (page.Heard.Length == 0 && clock.Elapsed < Patience) await Task.Delay(10);
        return (page, listening, leave);
    }

    private static async Task<string> UntilAsync(Page page, string frame)
    {
        var clock = Stopwatch.StartNew();
        while (!page.Heard.Contains(frame, StringComparison.Ordinal) && clock.Elapsed < Patience)
            await Task.Delay(10);
        return page.Heard;
    }

    /// <summary>
    /// Every connection opens by naming the run of the server it reached, so a page that reconnects to
    /// another run reloads. dotnet watch's script did that after a restart, and it stays out of the page
    /// now. Two runs never share a name, and one run gives every page the same.
    /// </summary>
    [Fact]
    public async Task EveryConnection_OpensByNamingTheRunOfTheServer()
    {
        using var first = Service(Exits(true), new ServerEdits(false, TimeSpan.Zero));
        using var second = Service(Exits(true), new ServerEdits(false, TimeSpan.Zero));

        var (a, aListening, aLeave) = await ListenAsync(first);
        var (b, bListening, bLeave) = await ListenAsync(first);
        var (c, cListening, cLeave) = await ListenAsync(second);
        aLeave.Cancel();
        bLeave.Cancel();
        cLeave.Cancel();
        await Task.WhenAll(aListening, bListening, cListening);

        a.Heard.Should().MatchRegex("^retry: 1000\nevent: server\ndata: [0-9a-f]{32}\n\n$",
            "a page waits a second between attempts to reach the next run, and is told this one's name first");
        b.Heard.Should().Be(a.Heard, "one run names itself the same to every page");
        c.Heard.Should().NotBe(a.Heard, "a page that reconnects to another run must be able to tell");
    }

    /// <summary>
    /// The edit of a save reaches the server while the modules rebuild, and the reload waits for it:
    /// the page it reloads into is served by a server holding the edit, so it hydrates. The edit lands
    /// here after the save and before the rebuild starts, which is the ordinary order, since the wait
    /// after a save is shorter than dotnet watch takes to apply it, or about it.
    /// </summary>
    [Fact]
    public async Task ARebuild_WhoseSaveReachedTheServer_SaysThePageHydrates()
    {
        var edits = new ServerEdits(arriveOnSave: true, NeverReached);
        using var service = new HotReloadService(
            Directory.CreateTempSubdirectory("eq-stream-").FullName, Exits(true), TimeSpan.FromSeconds(30), edits);
        service.Start();
        var (page, listening, leave) = await ListenAsync(service);

        service.SourceChanged();
        edits.Take();
        var read = await UntilAsync(page, "event: rebuilt");
        leave.Cancel();
        await listening;

        read.Should().EndWith("event: rebuilt\ndata: hydrate\n\n");
    }

    /// <summary>
    /// dotnet watch applies a save's edit in a few tens of milliseconds, which can be before the server's
    /// own watcher hears of the save. The page drew over markup that held the edit then: the server
    /// counted the edits when it heard the save, so the edit it had already taken was not one it was
    /// waiting for (#1275, one save in four on the dashboard sample). What decides is when the file was
    /// written, which the edit always follows.
    /// </summary>
    [Fact]
    public async Task AnEditAppliedBeforeTheServerHearsOfItsSave_StillHydrates()
    {
        var root = Directory.CreateTempSubdirectory("eq-stream-").FullName;
        var edits = new ServerEdits(arriveOnSave: true, NeverReached);
        using var service = new HotReloadService(root, Exits(true), TimeSpan.FromSeconds(30), edits);
        service.Start();
        var (page, listening, leave) = await ListenAsync(service);

        var saved = Path.Combine(root, "Screen.cs");
        await File.WriteAllTextAsync(saved, "class Screen { }");
        await Task.Delay(50);
        edits.Take();
        service.SourceChanged(saved);
        var read = await UntilAsync(page, "event: rebuilt");
        leave.Cancel();
        await listening;

        read.Should().EndWith("event: rebuilt\ndata: hydrate\n\n", "the edit was applied after the file was written");
    }

    /// <summary>
    /// An event of a save whose path is gone by the time the server reads it (a temp file an editor
    /// renamed onto the source) dates nothing: the save's other events carry its write time. Dated at
    /// when it arrived, which is after the edit, it made the rebuild wait for an edit that had already
    /// come, and the page drew over (#1373, found by the secondary review of #1378).
    /// </summary>
    [Theory]
    [InlineData(false)]
    // The temp file's event first, as an editor's atomic save queues it: the real write time that
    // follows still dates the save (found by the secondary review of #1378, round 2).
    [InlineData(true)]
    public async Task AnEventOfAPathAlreadyGone_DoesNotDateTheSaveAfterItsEdit(bool goneFirst)
    {
        var root = Directory.CreateTempSubdirectory("eq-stream-").FullName;
        var edits = new ServerEdits(arriveOnSave: true, TimeSpan.FromSeconds(1));
        using var service = new HotReloadService(root, Exits(true), TimeSpan.FromSeconds(30), edits);
        var (page, listening, leave) = await ListenAsync(service);

        var saved = Path.Combine(root, "Screen.cs");
        await File.WriteAllTextAsync(saved, "class Screen { }");
        await Task.Delay(50);
        edits.Take();
        await Task.Delay(50);
        var gone = Path.Combine(root, "Screen.cs.tmp.cs");
        if (goneFirst) service.SourceChanged(gone);
        service.SourceChanged(saved);
        if (!goneFirst) service.SourceChanged(gone);
        service.Rebuild();
        // Waited for, as the stream's loop writes it after Rebuild returns (#1818).
        await UntilAsync(page, "event: rebuilt");
        leave.Cancel();
        await listening;

        page.Heard.Should().EndWith("event: rebuilt\ndata: hydrate\n\n", "the save was written before its edit came");
    }

    /// <summary>
    /// An event of a path already gone that comes after the save's rebuild took it opens no burst of its
    /// own: dated by its arrival, after the edit, it was rebuilt alone and told the page the first rebuild
    /// had reloaded to mount (found by the secondary review of #1378, round 3).
    /// </summary>
    [Fact]
    public async Task AnEventOfAPathAlreadyGone_AfterTheSavesRebuild_AnnouncesNothing()
    {
        var root = Directory.CreateTempSubdirectory("eq-stream-").FullName;
        var edits = new ServerEdits(arriveOnSave: true, TimeSpan.FromSeconds(1));
        using var service = new HotReloadService(root, Exits(true), TimeSpan.FromSeconds(30), edits);
        var (page, listening, leave) = await ListenAsync(service);

        var saved = Path.Combine(root, "Screen.cs");
        await File.WriteAllTextAsync(saved, "class Screen { }");
        await Task.Delay(50);
        edits.Take();
        service.SourceChanged(saved);
        service.Rebuild();
        service.SourceChanged(Path.Combine(root, "Screen.cs.tmp.cs"));
        service.Rebuild();
        await Task.Delay(TimeSpan.FromSeconds(2));
        leave.Cancel();
        await listening;

        page.Heard.Split("event: rebuilt").Length.Should().Be(2, "one save, one announcement");
        page.Heard.Should().EndWith("event: rebuilt\ndata: hydrate\n\n");
    }

    /// <summary>
    /// A save is announced once. The events of one save can straddle the start of its rebuild, so the
    /// debounce asked for a rebuild again after the first had taken the save: that one had no save to read
    /// a write time from, waited for an edit after it was asked, found none and said the page mounts, and
    /// the page the first had reloaded into hydrating markup reloaded again and drew over it (#1373).
    /// </summary>
    [Fact]
    public async Task ASecondCallForTheSaveTheLastRebuildAnswered_AnnouncesNothing()
    {
        var root = Directory.CreateTempSubdirectory("eq-stream-").FullName;
        var edits = new ServerEdits(arriveOnSave: true, TimeSpan.FromSeconds(1));
        using var service = new HotReloadService(root, Exits(true), TimeSpan.FromSeconds(30), edits);
        var (page, listening, leave) = await ListenAsync(service);

        var saved = Path.Combine(root, "Screen.cs");
        await File.WriteAllTextAsync(saved, "class Screen { }");
        await Task.Delay(50);
        edits.Take();
        service.SourceChanged(saved);
        service.Rebuild();
        // The same save's second call, after its rebuild took it: nothing was saved since.
        service.Rebuild();
        // Past the time an edit may take, when the second call would have said the page mounts.
        await Task.Delay(TimeSpan.FromSeconds(2));
        leave.Cancel();
        await listening;

        page.Heard.Split("event: rebuilt").Length.Should().Be(2, "one save, one announcement");
        page.Heard.Should().EndWith("event: rebuilt\ndata: hydrate\n\n");
    }

    /// <summary>An edit applied before the file was written belongs to an earlier save, and is not this one's.</summary>
    [Fact]
    public async Task AnEditAppliedBeforeTheFileWasWritten_IsNotItsSaves()
    {
        var root = Directory.CreateTempSubdirectory("eq-stream-").FullName;
        var edits = new ServerEdits(arriveOnSave: true, TimeSpan.FromMilliseconds(400));
        using var service = new HotReloadService(root, Exits(true), TimeSpan.FromSeconds(30), edits);
        service.Start();
        var (page, listening, leave) = await ListenAsync(service);

        edits.Take();
        await Task.Delay(50);
        var saved = Path.Combine(root, "Screen.cs");
        await File.WriteAllTextAsync(saved, "class Screen { }");
        service.SourceChanged(saved);
        var read = await UntilAsync(page, "event: rebuilt");
        leave.Cancel();
        await listening;

        read.Should().EndWith("event: rebuilt\ndata: mount\n\n", "no edit came after this save");
    }

    /// <summary>
    /// When every save brings the server its edit, the rebuild waits for it, and announces itself once
    /// it lands, not before: a page reloaded before would hydrate markup from before the edit.
    /// </summary>
    [Fact]
    public async Task ARebuild_ThatEndsBeforeTheEditLands_WaitsForIt()
    {
        var edits = new ServerEdits(arriveOnSave: true, NeverReached);
        var compiled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var service = Service(new StandInCompiler(_ =>
        {
            compiled.SetResult();
            return CompileOutcome.Done;
        }), edits);
        var (page, listening, leave) = await ListenAsync(service);

        service.SourceChanged();
        var rebuild = Task.Run(service.Rebuild);
        await compiled.Task.WaitAsync(Patience);
        await Task.Delay(500);
        var before = page.Heard;
        edits.Take();
        await rebuild.WaitAsync(Patience);
        // The frame is written by the stream's own loop, after Rebuild returns: waited for, never
        // assumed written. A cancel right after Rebuild outran it on a slow runner.
        await UntilAsync(page, "event: rebuilt");
        leave.Cancel();
        await listening;

        before.Should().NotContain("event: rebuilt", "the edit had not reached the server yet");
        page.Heard.Should().EndWith("event: rebuilt\ndata: hydrate\n\n");
    }

    /// <summary>
    /// A save that brings no edit (one that changes nothing .NET compiles) still reloads the page,
    /// once the edit is no longer coming, and the page draws over the server's markup.
    /// </summary>
    [Fact]
    public async Task ARebuild_WhoseEditNeverCame_SaysThePageMounts_OnceItIsNoLongerComing()
    {
        var limit = TimeSpan.FromMilliseconds(400);
        using var service = Service(Exits(true), new ServerEdits(arriveOnSave: true, limit));
        var (page, listening, leave) = await ListenAsync(service);

        var clock = Stopwatch.StartNew();
        service.SourceChanged();
        service.Rebuild();
        var took = clock.Elapsed;
        // The frame is written by the stream's own loop: waited for, never assumed written.
        await UntilAsync(page, "event: rebuilt");
        leave.Cancel();
        await listening;

        page.Heard.Should().EndWith("event: rebuilt\ndata: mount\n\n");
        took.Should().BeGreaterThanOrEqualTo(limit - TimeSpan.FromMilliseconds(50),
            "an edit may arrive until the limit after the save");
    }

    /// <summary>
    /// A server no save reaches (a run outside dotnet watch) renders markup from before the edit, and
    /// the page is told at once to draw over it, as it did before the stream said anything else.
    /// </summary>
    [Fact]
    public async Task ARebuild_OfAServerNoSaveReaches_SaysThePageMounts_AtOnce()
    {
        using var service = Service(Exits(true), new ServerEdits(arriveOnSave: false, TimeSpan.FromMinutes(1)));
        var (page, listening, leave) = await ListenAsync(service);

        var clock = Stopwatch.StartNew();
        service.SourceChanged();
        service.Rebuild();
        var took = clock.Elapsed;
        // The frame is written by the stream's own loop: waited for, never assumed written.
        await UntilAsync(page, "event: rebuilt");
        leave.Cancel();
        await listening;

        page.Heard.Should().EndWith("event: rebuilt\ndata: mount\n\n");
        took.Should().BeLessThan(TimeSpan.FromSeconds(30), "nothing is waited for when no edit is coming");
    }

    /// <summary>
    /// A rebuild that fails says why to the page, which shows it: dotnet watch's script showed the
    /// compiler's errors over the page, and it stays out of the page now.
    /// </summary>
    [Fact]
    public async Task AFailedRebuild_SendsItsErrors_AndNoReload()
    {
        const string error = "Screens/A.cs(3,7): error CS1002: ; expected";
        using var service = Service(Exits(false, error), new ServerEdits(arriveOnSave: false, TimeSpan.Zero));
        var (page, listening, leave) = await ListenAsync(service);

        service.SourceChanged();
        service.Rebuild();
        var read = await UntilAsync(page, "event: failed");
        leave.Cancel();
        await listening;

        read.Should().EndWith("event: failed\ndata: [\"Screens/A.cs(3,7): error CS1002: ; expected\"]\n\n");
        read.Should().NotContain("event: rebuilt");
    }

    /// <summary>
    /// The app's own static files reload the page, which dotnet watch's refresh script did before it was
    /// kept out of the page, and the page hydrates, since nothing a file holds is in the markup. eqc's
    /// output is the rebuild's to announce, never a file change of its own.
    /// </summary>
    [Fact]
    public async Task AStaticFileOfTheApp_ReloadsThePage_AndEqcsOutputDoesNot()
    {
        var root = Directory.CreateTempSubdirectory("eq-assets-").FullName;
        Directory.CreateDirectory(Path.Combine(root, "wwwroot", "_equantic"));
        using var service = new HotReloadService(root, Exits(true), TimeSpan.FromSeconds(30), new ServerEdits(false, TimeSpan.Zero));
        service.Start();
        var (page, listening, leave) = await ListenAsync(service);

        await File.WriteAllTextAsync(Path.Combine(root, "wwwroot", "_equantic", "Page.js"), "export {};");
        await Task.Delay(1500);
        var afterModule = page.Heard;
        await File.WriteAllTextAsync(Path.Combine(root, "wwwroot", "logo.svg"), "<svg/>");
        var read = await UntilAsync(page, "event: rebuilt");
        leave.Cancel();
        await listening;

        afterModule.Should().NotContain("event: rebuilt", "a module eqc wrote is announced by the rebuild that wrote it");
        read.Should().EndWith("event: rebuilt\ndata: hydrate\n\n");
    }

    /// <summary>
    /// An app that stops is not held by a rebuild waiting for an edit that will never arrive: dotnet
    /// watch stops an app it restarts, and the wait gave way only at its limit.
    /// </summary>
    [Fact]
    public void Stopping_EndsTheWaitForAnEdit()
    {
        var edits = new ServerEdits(arriveOnSave: true, NeverReached);
        using var stopping = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        var clock = Stopwatch.StartNew();
        var arrived = edits.ArrivedSince(DateTime.UtcNow, stopping.Token);

        arrived.Should().BeFalse();
        clock.Elapsed.Should().BeLessThan(Patience, "the wait ends when the app stops, not at its limit");
    }

    /// <summary>MSBuild's error lines, each once, and the end of the output when it wrote none.</summary>
    [Fact]
    public void TheErrorsOfAFailedRebuild_AreMSBuildsErrorLines_OrTheEndOfWhatItSaid()
    {
        var error = "/app/Screens/A.cs(3,7): error CS1002: ; expected [/app/App.csproj]";
        HotReloadService.ErrorsOf($"Build started\n{error}\n  warning CS0168: x\n{error}\n")
            .Should().Equal(error);

        var said = Enumerable.Range(1, HotReloadService.ErrorsShown + 5).Select(n => $"line {n}").ToArray();
        HotReloadService.ErrorsOf(string.Join('\n', said))
            .Should().Equal(said.TakeLast(HotReloadService.ErrorsShown));
    }
}
