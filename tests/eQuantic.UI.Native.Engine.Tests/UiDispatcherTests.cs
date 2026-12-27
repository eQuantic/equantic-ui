using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Photon's side of the threading contract: work posted from anywhere runs at the top of a frame,
/// on the thread that draws, and an idle window wakes up to run it.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class UiDispatcherTests : IDisposable
{
    private sealed class Screen : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("x", TypeRole.BodyM);
    }

    private static PhotonHost Mount()
    {
        var host = new PhotonHost(new Screen(), PhotonTheme.Instance, TestSettings.Light, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    // The dispatcher is a PROCESS seam (one UI thread per process), so a test that binds it has to
    // put back what it found: the tests after it run in the same process. They run one at a time
    // (AssemblyInfo.cs turns parallelization off for this assembly), never beside this one.
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public void Dispose() => UiDispatcher.Current = _outer;

    [Fact]
    public void PostedWork_RunsOnTheRenderThread_AtTheTopOfTheNextFrame()
    {
        var host = Mount();
        int? ranOn = null;
        var renderThread = Environment.CurrentManagedThreadId;

        var worker = new Thread(() => PhotonDispatcher.Shared.Post(() => ranOn = Environment.CurrentManagedThreadId));
        worker.Start();
        worker.Join();

        ranOn.Should().BeNull("posting queues; it never runs the work on the poster's thread");

        host.RenderFrame(new DisplayListBuilder(), 16);

        ranOn.Should().Be(renderThread, "the frame drained it where the tree is built");
    }

    /// <summary>
    /// An idle window wakes for work posted to it, without reading the work as its own tree changing (#1239), and
    /// the frame it wakes for runs the work. The queue is the PROCESS's: an earlier test's async work finishing late
    /// can post into it at any moment, and on a macOS runner of the preview.74 tag it was not empty after this test's
    /// frame (#2016). So the case asks the host what IT owes, and reads its own work, and never requires the queue to
    /// be empty, as <c>HotReloadTests</c> does.
    /// </summary>
    [Fact]
    public void PostingWakesAnIdleWindow_WithoutTellingItsTreeItChanged()
    {
        var host = Mount();
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.NeedsRender.Should().BeFalse("a settled screen owes no frame");
        host.IsFrameDue(16).Should().BeFalse("nor has one scheduled");
        AsksForAFrameOnlyForQueuedWork(host, 16);

        var ran = false;
        var worker = new Thread(() => PhotonDispatcher.Shared.Post(() => ran = true));
        worker.Start();
        worker.Join();

        host.WantsFrame(16).Should().BeTrue(
            "otherwise a scanner's results appear whenever something else next needs a frame");
        // #1239: the work is the process's. It told every live host its own tree had changed, so a host that
        // owed nothing read as owing a frame, and skipped scheduling what it did owe.
        host.NeedsRender.Should().BeFalse("nothing of this host's tree changed");
        ran.Should().BeFalse("posting queues the work, and only a frame runs it");

        // The wait is the frame itself: it drains the queue at its top, before it returns, on this thread.
        host.RenderFrame(new DisplayListBuilder(), 32);
        ran.Should().BeTrue("the frame ran the work it woke for");
        host.NeedsRender.Should().BeFalse("and the host owes nothing after it");
        host.IsFrameDue(32).Should().BeFalse("nor has a frame scheduled");
        AsksForAFrameOnlyForQueuedWork(host, 32);
    }

    /// <summary>
    /// A host that owes nothing asks for a frame only while work waits in the process's queue. The host is asked
    /// first and the queue after: only a frame empties the queue, this test's own frames are the only ones running
    /// (the assembly runs one test at a time), so work the host saw is still queued when the queue is read, and an
    /// earlier test's work arriving late only adds to it. A host that asked for frames with nothing queued fails here
    /// whatever the other tests left behind.
    /// </summary>
    private static void AsksForAFrameOnlyForQueuedWork(PhotonHost host, float nowMs)
    {
        var wants = host.WantsFrame(nowMs);
        var queued = PhotonDispatcher.Shared.HasWork;
        (!wants || queued).Should().BeTrue($"a host that owes nothing asks for a frame at {nowMs} ms only for work waiting in the queue");
    }

    /// <summary>
    /// What wakes an idle window goes quiet once a frame has run the work: a dispatcher of the test's own, which no
    /// other test posts to, has work from the post to the drain and none after it. Without it every shell would draw
    /// forever after the first post.
    /// </summary>
    [Fact]
    public void ADispatcher_HasWorkFromThePostToTheDrain()
    {
        var dispatcher = new PhotonDispatcher();
        dispatcher.HasWork.Should().BeFalse("nothing was posted");

        var ran = 0;
        dispatcher.Post(() => ran++);
        dispatcher.HasWork.Should().BeTrue("the work waits for a frame");
        ran.Should().Be(0, "posting runs nothing");

        dispatcher.Drain();
        ran.Should().Be(1, "the drain ran the work");
        dispatcher.HasWork.Should().BeFalse("and took it, so an idle window stops asking for frames");

        dispatcher.Drain();
        ran.Should().Be(1, "work runs once");
    }

    [Fact]
    public void TheRenderThreadIsTheUiThread_AndOthersAreNot()
    {
        Mount();

        PhotonDispatcher.Shared.IsOnUiThread.Should().BeTrue();

        var offThread = true;
        var worker = new Thread(() => offThread = PhotonDispatcher.Shared.IsOnUiThread);
        worker.Start();
        worker.Join();
        offThread.Should().BeFalse();
    }

    [Fact]
    public void WorkPostedByWork_BelongsToTheNextFrame()
    {
        // A component that reschedules itself must not be able to hold one frame open forever.
        var host = Mount();
        var runs = 0;
        void Reschedule()
        {
            runs++;
            if (runs < 3) PhotonDispatcher.Shared.Post(Reschedule);
        }

        PhotonDispatcher.Shared.Post(Reschedule);

        host.RenderFrame(new DisplayListBuilder(), 16);
        runs.Should().Be(1, "this frame drains what was queued when it started, and no more");

        host.RenderFrame(new DisplayListBuilder(), 32);
        runs.Should().Be(2);
    }
}

/// <summary>
/// The two things a PROCESS-STATIC queue must not do: hold dead hosts alive, and pay for its own
/// size every frame.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class PhotonDispatcherLifetimeTests
{
    private sealed class Screen : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("x", TypeRole.BodyM);
    }

    [Fact]
    public void AHostThatIsGone_IsCollectable_AndPostingStillWorks()
    {
        // Being reachable from a static must not be a lifetime: an app that opens and closes windows would
        // otherwise keep every one of them, with its whole tree, until the process ends.
        static WeakReference MountAndForget()
        {
            var host = new PhotonHost(new Screen(), PhotonTheme.Instance, TestSettings.Light, 100, 100);
            host.RenderFrame(new DisplayListBuilder());
            return new WeakReference(host);
        }

        var reference = MountAndForget();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        reference.IsAlive.Should().BeFalse("the dispatcher holds no host, and PhotonHotReload holds them weakly");

        // And posting after the collection reaches nothing that is gone.
        PhotonDispatcher.Shared.Post(() => { });
        PhotonDispatcher.Shared.Drain();
    }

    [Fact]
    public void DrainDoesNotWalkTheQueueToMeasureIt()
    {
        // The guarantee is behavioural, so it is tested behaviourally: everything queued when the
        // frame started runs, nothing queued during it does, and neither depends on a count.
        var host = new PhotonHost(new Screen(), PhotonTheme.Instance, TestSettings.Light, 100, 100);
        host.RenderFrame(new DisplayListBuilder());

        var ran = new List<int>();
        for (var i = 0; i < 5; i++)
        {
            var index = i;
            PhotonDispatcher.Shared.Post(() =>
            {
                ran.Add(index);
                if (index == 0) PhotonDispatcher.Shared.Post(() => ran.Add(99));
            });
        }

        host.RenderFrame(new DisplayListBuilder(), 16);

        ran.Should().Equal(0, 1, 2, 3, 4);

        host.RenderFrame(new DisplayListBuilder(), 32);
        ran.Should().Equal(0, 1, 2, 3, 4, 99);
    }
}

[Collection(ProcessDispatcherCollection.Name)]
public class PhotonDispatcherFaultTests
{
    private sealed class Screen : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("x", TypeRole.BodyM);
    }

    [Fact]
    public void AFaultingItem_SurfacesItsFault_AndDoesNotStarveTheNextFrame()
    {
        var host = new PhotonHost(new Screen(), PhotonTheme.Instance, TestSettings.Light, 100, 100);
        host.RenderFrame(new DisplayListBuilder());
        var ran = new List<string>();

        PhotonDispatcher.Shared.Post(() => throw new InvalidOperationException("boom"));
        PhotonDispatcher.Shared.Post(() => ran.Add("after the fault"));

        var act = () => host.RenderFrame(new DisplayListBuilder(), 16);
        act.Should().Throw<InvalidOperationException>().WithMessage("boom");

        // The item behind the fault was not lost and nothing is wedged: the next frame runs it.
        host.RenderFrame(new DisplayListBuilder(), 32);
        ran.Should().Equal("after the fault");

        PhotonDispatcher.Shared.Post(() => ran.Add("later"));
        host.RenderFrame(new DisplayListBuilder(), 48);
        ran.Should().Equal("after the fault", "later");
    }
}
