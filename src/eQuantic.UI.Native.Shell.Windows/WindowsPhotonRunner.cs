using System.Reflection;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Native.Shell.Windows.Graphics;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Windows.Win32;

[assembly: PhotonRunner(typeof(eQuantic.UI.Native.Shell.Windows.WindowsPhotonRunner))]
// Which operating system this shell exists for. The host reads it: a Mac that carries this
// assembly beside its own shell — the test project, a publish for more than one desktop — must
// find ONE runner, and the Windows capabilities must not shadow the Mac's by registering first.
// Stated in source because the SDK only writes the attribute for a platform-specific target
// framework, and this shell builds for plain net10.0 on every host.
[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// Runs a built app in a window. The desktop is where a phone app is ITERATED on — same engine,
/// same trees, at the geometry the design was drawn for — so the options carry a size here that a
/// device would simply report for itself.
/// </summary>
public sealed class WindowsPhotonRunner : IPhotonRunner
{
    public void Run(PhotonApplication app)
    {
        // A WinExe has no console of its own, and `dotnet run` from a terminal still deserves the
        // "[photon] frames presented" line. Attaching to the parent's console is what every Windows
        // tool with a window does; a plain console app already has one and the call is a no-op.
        AttachParentConsole();

        // BEFORE any window: the awareness a process declares cannot change once one exists, and a
        // window created unaware is stretched by the system afterwards — blurry text on every
        // monitor that is not 96 dpi, which is every laptop sold this decade.
        SetProcessDpiAwarenessContext(DpiAwarenessPerMonitorV2);
        Com.EnsureInitialized();

        var options = app.Options;

        // The platform's locale, copied onto .NET BEFORE anything renders (screenshots included).
        var cultureController = app.Services.GetService(typeof(PhotonCultureController)) as PhotonCultureController;
        var (uiCulture, formatCulture) = WindowsLocale.Resolve();
        cultureController?.Apply(uiCulture, formatCulture);

        if (options.ScreenshotPath is { } screenshot)
        {
            RenderScreenshot(app, screenshot);
            return;
        }

        // The URL this process was launched with, if any — and if another instance of this app is
        // already showing a window, the URL is THEIRS: forwarded, and this process ends without
        // opening a second window over the one the person is looking at. Otherwise the relay learns
        // what this start came with, so a link that arrives later is never taken for it (#874).
        var className = WindowsDeepLinks.WindowClassName(app);
        var relay = WindowsDeepLinks.Install(app);
        if (!WindowsDeepLinks.Start(relay, WindowsDeepLinks.LaunchUrl(app),
                url => WindowsDeepLinks.ForwardToRunningInstance(className, url)))
            return;

        var window = new PhotonWindow(className, options.Title, options.Width, options.Height,
            options.Chrome, options.Resizable, options.MinWidth, options.MinHeight, options.SmoothScroll)
        {
            OnCopyData = text => relay.Offer(text),
            // The same relay the container hands a component as IAppLifecycle (#1566).
            Lifecycle = WindowsAppLifecycle.Relay,
        };
        // The concrete controller only — an app that registered its own IThemeController has
        // taken over the switch, and this attach quietly steps aside.
        var themeController = app.Services.GetService(typeof(IThemeController)) as PhotonThemeController;
        // The window's error boundary (#1452), armed with the app's report and read for the summary.
        var boundary = new eQuantic.UI.Primitives.ComponentBoundary();
        app.ArmBoundary(boundary);
        // A null mode FOLLOWS the system's light/dark setting; a value pins it.
        window.Run(app.Root(), app.Theme, options.Mode, options.MaxFrames, themeController, cultureController,
            boundary: boundary);
        ReportFrames($"frames presented: {window.FramesPresented} through {window.PresenterName}, "
            + $"{window.AveragePresentMs:F0} ms per frame", app, boundary);
    }

    /// <summary>
    /// The frame summary, plus what the render CONTAINED. A boundary is meant to turn a crash into
    /// a small red box, and every automated signal — frames presented, exit code, the accessibility
    /// count — sides with the box. So the names go on the line everyone reads, and StrictRender
    /// decides whether the exit code says so too.
    /// </summary>
    private static void ReportFrames(string summary, PhotonApplication app,
        eQuantic.UI.Primitives.ComponentBoundary boundary)
    {
        var contained = boundary.Contained;
        var missing = eQuantic.UI.Primitives.FaceResolution.Unresolved;
        if (contained.Count > 0) summary += $" — CONTAINED: {string.Join(", ", contained)}";
        // A face the machine does not have is the other thing only the pixels used to say, and it
        // says it quietly: every text engine substitutes rather than refusing.
        if (missing.Count > 0) summary += $" — FACE NOT FOUND: {string.Join(", ", missing)}";
        Console.WriteLine($"[photon] {summary}");
        // ASSIGNED, not merely set to 1: the exit code is process-global while the tally is per run,
        // so a host that runs a failing strict app and then a healthy one would have carried the
        // first verdict out of the process. Strict means THIS run's gate, so this run says both
        // answers — and when strict is off the code is never touched, which is what lets an app set
        // its own.
        if (app.Options.StrictRender) Environment.ExitCode = contained.Count > 0 ? 1 : 0;
    }

    /// <summary>
    /// Headless: the SAME tree, laid out with the SAME DirectWrite metrics, rasterized by the
    /// reference backend to a PNG — what a CI screenshot step or a fidelity pass against a design
    /// handoff looks at. Motion is given time to settle so entrances don't smear the frame.
    /// </summary>
    internal static void RenderScreenshot(PhotonApplication app, string path)
    {
        var options = app.Options;
        using var textService = new DirectWriteTextService();
        using var iconRasterizer = new Direct2DIconRasterizer();
        using var imageLoader = new WicImageLoader();
        // The picture is drawn at what the person told Windows, as the window is (#499), with the mode the app fixed
        // laid over the system's.
        using var system = new WindowsSettings();
        var read = system.Read();
        var settings = options.Mode is { } fixedMode ? read with { Mode = fixedMode } : read;
        var mode = settings.Mode;
        // The theme controller learns the mode here too, exactly as PhotonWindow.Run does when
        // attaching it. Without this the app's OWN theme switch falls back to its default while the
        // frame renders in the resolved mode — a screenshot whose controls misreport the state it
        // is a picture of. It went unnoticed while the fallback happened to BE the rendered mode;
        // the day the shells started following the system, the Studio's Light/Dark segmented
        // control sat on "Light" over a dark frame. Nothing re-renders from a sink here, so the
        // seeding is the whole of it.
        (app.Services.GetService(typeof(IThemeController)) as PhotonThemeController)?.Attach(mode, _ => { });

        // What the window also tells its host and a picture does not: a clipboard and how the wheel eases, since nobody
        // presses or turns anything here and a build's run reads nobody's clipboard; the scale of a screen, since the
        // picture is one pixel to a dp; and that its frames are recycled, which saves a live app memory and draws nothing.
        var insets = WindowInsets.Of(options.Chrome);
        var host = new PhotonHost(app.Root(), app.Theme,
            settings, options.Width, options.Height, textService)
        {
            TextRasterizer = textService,
            ImageLoader = imageLoader,
            IconRasterizer = iconRasterizer,
            Density = Density.Compact,
            SafeAreaInsets = insets.SafeArea,
            WindowControlsInsets = insets.Controls,
        };
        app.ArmBoundary(host.Boundary);
        // A culture the app applies while it starts is what the later frames draw, as in the window.
        (app.Services.GetService(typeof(PhotonCultureController)) as PhotonCultureController)?.Attach(host.Invalidate);

        var width = (int)options.Width;
        var height = (int)options.Height;
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(width, height);
        var builder = new DisplayListBuilder();
        for (var frame = 0; frame < 4; frame++)
        {
            builder = new DisplayListBuilder();
            host.RenderFrame(builder, frame * 800f);
        }
        backend.Render(builder.Build(), surface);

        var pixels = new byte[width * height * 4];
        surface.ReadPixelsSrgb(pixels);
        File.WriteAllBytes(path, PngCodec.Encode(width, height, pixels));
        // The headless path needs this MORE than the windowed one, not less: a CI screenshot step
        // is exactly where nobody is looking at the picture.
        ReportFrames($"screenshot: {path}", app, host.Boundary);
    }

    private static void AttachParentConsole()
    {
        if (!AttachConsole(ATTACH_PARENT_PROCESS)) return;
        try
        {
            Console.SetOut(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true });
            Console.SetError(new StreamWriter(Console.OpenStandardError()) { AutoFlush = true });
        }
        catch (IOException)
        {
            // No usable handles came with the console; the app runs without a log line, as before.
        }
    }
}
