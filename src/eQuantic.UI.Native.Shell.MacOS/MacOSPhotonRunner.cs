using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;

[assembly: PhotonRunner(typeof(eQuantic.UI.Native.Shell.MacOS.MacOSPhotonRunner))]
// Which operating system this shell exists for, read by the host: a machine that carries this
// assembly beside another desktop's shell — a publish for more than one desktop — finds ONE
// runner. Stated in source because the SDK writes the attribute only for platform-specific target
// frameworks, and this shell builds for plain net10.0; the phone shells get theirs from their TFMs.
[assembly: System.Runtime.Versioning.SupportedOSPlatform("macos")]

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// Runs a built app in a window. The desktop is where a phone app is ITERATED on — same engine,
/// same trees, at the geometry the design was drawn for — so the options carry a size here that a
/// device would simply report for itself.
/// </summary>
public sealed class MacOSPhotonRunner : IPhotonRunner
{
    public void Run(PhotonApplication app)
    {
        // AppKit is a MAIN-THREAD framework: an NSWindow built anywhere else takes the whole
        // process down with an ObjC exception nobody can catch. Saying so in .NET terms, before
        // touching AppKit, is the difference between a fixable mistake and a crash log.
        if (!Shell.Apple.ObjC.SendBool(Shell.Apple.ObjC.objc_getClass("NSThread"),
                Shell.Apple.ObjC.Sel("isMainThread")))
        {
            throw new InvalidOperationException(
                "A Photon window must be created on the MAIN thread — AppKit requires it. Call "
                + "Run() from Main (the SDK's generated entry point already does), or dispatch to "
                + "the main queue first. For a headless render use --Eq:Photon:ScreenshotPath, which "
                + "needs no window at all.");
        }

        // BEFORE anything else, and before the run loop exists: a cold launch delivers its URL as
        // an AppleEvent within milliseconds of the process starting, so the handler has to be
        // listening already. Installing it when a component first asks for IDeepLinks is installing
        // it after the only delivery that mattered. Idempotent — the container hands out this same
        // instance.
        AppKit.LoadFrameworks();
        Shell.Apple.AppleDeepLinks.Install();

        var options = app.Options;

        // The platform's locale, copied onto .NET BEFORE anything renders (screenshots included):
        // a Finder-launched process has no LANG/LC_*, so without this read the app formats
        // invariant on a pt-BR machine. NSLocale carries the D13 pair natively.
        var cultureController = app.Services.GetService(typeof(PhotonCultureController)) as PhotonCultureController;
        var (uiCulture, formatCulture) = AppleLocale.Resolve();
        cultureController?.Apply(uiCulture, formatCulture);

        if (options.ScreenshotPath is { } screenshot)
        {
            RenderScreenshot(app, screenshot);
            return;
        }
        var window = new PhotonWindow(options.Title, options.Width, options.Height,
            options.Chrome, options.Resizable, options.MinWidth, options.MinHeight,
            options.SmoothScroll)
        {
            // The same relay the container hands a component as IAppLifecycle (#1566).
            Lifecycle = MacOSAppLifecycle.Relay,
        };
        // The concrete controller only — an app that registered its own IThemeController has
        // taken over the switch, and this attach quietly steps aside.
        var themeController = app.Services.GetService(typeof(IThemeController)) as PhotonThemeController;
        // Null MEANS follow the system, which is what the option has always documented: handed to the window as it
        // is, so the window can tell a mode the app fixed from the system's, and follows the system's while it is
        // open (#1382).
        // The window's error boundary (#1452), armed with the app's report and read for the summary.
        var boundary = new eQuantic.UI.Primitives.ComponentBoundary();
        app.ArmBoundary(boundary);
        window.Run(app.Root(), app.Theme, options.Mode, options.MaxFrames,
            themeController, cultureController, boundary);
        ReportFrames($"frames presented: {window.FramesPresented}", app, boundary);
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
    /// Headless: the SAME tree, laid out with the SAME CoreText metrics, rasterized by the
    /// reference backend to a PNG — what a CI screenshot step or a fidelity pass against a
    /// design handoff looks at. Motion is given time to settle so entrances don't smear the frame.
    /// </summary>
    internal static void RenderScreenshot(PhotonApplication app, string path)
    {
        AppKit.LoadFrameworks();
        var options = app.Options;
        var textService = new Shell.Apple.CoreTextService();
        var system = MacSystemSettings.Read();
        var mode = options.Mode ?? system.Mode;
        // The theme controller learns the mode here too, exactly as PhotonWindow.Run does when
        // attaching it. Without this the app's OWN theme switch falls back to its default while the
        // frame renders in the resolved mode — a screenshot whose controls misreport the state it
        // is a picture of. It went unnoticed while the fallback happened to BE the rendered mode;
        // the day the shells started following the system, the Studio's Light/Dark segmented
        // control sat on "Light" over a dark frame. Nothing re-renders from a sink here, so the
        // seeding is the whole of it.
        (app.Services.GetService(typeof(IThemeController)) as PhotonThemeController)?.Attach(mode, _ => { });

        // The picture is of what this Mac would show (#499): the window's read of the four, with the mode
        // the frame draws in laid over it, so a Mac at Increase Contrast or Reduce Motion is drawn so.
        // What the window also tells its host and a picture does not: a clipboard and how the wheel eases, since nobody
        // presses or turns anything here and a build's run reads nobody's clipboard; the scale of a screen, since the
        // picture is one pixel to a dp; and that its frames are recycled, which saves a live app memory and draws nothing.
        var insets = WindowInsets.Of(options.Chrome);
        var host = new Components.PhotonHost(app.Root(), app.Theme,
            system with { Mode = mode }, options.Width, options.Height, textService)
        {
            TextRasterizer = textService,
            ImageLoader = new Shell.Apple.CoreGraphicsImageLoader(),
            IconRasterizer = new Shell.Apple.CoreGraphicsIconRasterizer(),
            Density = Density.Compact,
            SafeAreaInsets = insets.SafeArea,
            WindowControlsInsets = insets.Controls,
        };
        app.ArmBoundary(host.Boundary);
        // A culture the app applies while it starts is what the later frames draw, as in the window.
        (app.Services.GetService(typeof(PhotonCultureController)) as PhotonCultureController)?.Attach(host.Invalidate);

        var width = (int)options.Width;
        var height = (int)options.Height;
        using var backend = new Engine.Reference.ReferenceBackend();
        using var surface = backend.CreateSurface(width, height);
        var builder = new Engine.DisplayListBuilder();
        for (var frame = 0; frame < 4; frame++)
        {
            builder = new Engine.DisplayListBuilder();
            host.RenderFrame(builder, frame * 800f);
        }
        backend.Render(builder.Build(), surface);

        var pixels = new byte[width * height * 4];
        surface.ReadPixelsSrgb(pixels);
        File.WriteAllBytes(path, Engine.PngCodec.Encode(width, height, pixels));
        // The headless path needs this MORE than the windowed one, not less: a CI screenshot step
        // is exactly where nobody is looking at the picture.
        ReportFrames($"screenshot: {path}", app, host.Boundary);
    }
}
