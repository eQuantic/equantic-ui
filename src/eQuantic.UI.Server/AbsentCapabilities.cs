using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Server;

/// <summary>
/// What a device capability is DURING SERVER RENDERING: absent.
/// <para>
/// A page that takes a camera, a photo library or the app's storage through its constructor has to
/// be constructible on the server, or it cannot be server-rendered at all — and then the one page
/// that does something is the one page a crawler never sees, and the visitor waits for JavaScript
/// to be told the page exists. Without these the page did not render, it failed: no constructor
/// could be satisfied, and the request ended in a 500.
/// </para>
/// <para>
/// ABSENT, deliberately, and not simulated. Every one of these reports itself unavailable and hands
/// back nothing, which is the truth — there is no camera in a datacenter, and the visitor's
/// localStorage is on the visitor's machine. A server-side fake would be worse than a failure: the
/// page would render one thing, the browser would hydrate another, and the mismatch would be
/// blamed on the reconciler.
/// </para>
/// <para>
/// So a page's Build is written the way it has to be written anyway — check availability, draw the
/// fallback — and the SSR pass takes that branch. The client boot registers the real ones, and the
/// first client render replaces the fallback with whatever the browser can actually do.
/// </para>
/// <para>
/// Registered with TryAdd, so an app that has a genuine server-side answer for one of these — a
/// storage backed by the user's session, say — registers it and wins.
/// </para>
/// </summary>
internal static class AbsentCapabilities
{
    /// <summary>A store that holds nothing and says so: reads answer null, writes go nowhere.
    /// It cannot do otherwise — the storage this stands for lives on the visitor's machine, and a
    /// server-side dictionary pretending to be it would disagree with the real one the moment the
    /// page hydrated.</summary>
    internal sealed class Storage : IAppStorage, ISecretStore
    {
        public string? Get(string key) => null;

        public void Set(string key, string value)
        {
        }

        public void Remove(string key)
        {
        }
    }

    internal sealed class Clipboard : ITextClipboard
    {
        public Task<string?> ReadAsync() => Task.FromResult<string?>(null);

        public void Write(string text)
        {
        }
    }

    internal sealed class PhotoLibrary : IPhotoLibrary
    {
        public bool IsAvailable => false;

        public ValueTask<PermissionState> GetPermissionAsync(CancellationToken cancellationToken = default) =>
            new(PermissionState.Denied);

        public ValueTask<ImageData?> PickImageAsync(CancellationToken cancellationToken = default) =>
            new((ImageData?)null);

        public ValueTask<IReadOnlyList<ImageData>> PickImagesAsync(int limit = 0,
            CancellationToken cancellationToken = default) =>
            new((IReadOnlyList<ImageData>)Array.Empty<ImageData>());
    }

    /// <summary>No person to ask: the server render chooses nothing, which a page already draws as
    /// "nothing chosen yet".</summary>
    internal sealed class FilePicker : IFilePicker
    {
        public bool IsAvailable => false;

        public ValueTask<PickedFile?> PickFileAsync(IReadOnlyList<FileFilter>? filters = null,
            CancellationToken cancellationToken = default) =>
            new((PickedFile?)null);

        public ValueTask<IReadOnlyList<PickedFile>> PickFilesAsync(IReadOnlyList<FileFilter>? filters = null,
            CancellationToken cancellationToken = default) =>
            new((IReadOnlyList<PickedFile>)Array.Empty<PickedFile>());
    }

    /// <summary>
    /// No person to offer a file to, and the one capability here that says so by THROWING. A picker
    /// that chooses nothing draws as "nothing chosen yet", which is true; a save that did nothing
    /// would tell a page the person has a file they never received. A page that takes the saver still
    /// renders, since only a call fails, and a call belongs in a press handler, which runs in the
    /// browser (#1022).
    /// </summary>
    internal sealed class FileSaver : IFileSaver
    {
        internal const string Reason =
            "A file is offered to a person in their browser, in answer to a press, and this page is "
            + "rendering on the server, where there is no person to offer it to. Call IFileSaver from "
            + "a press handler.";

        public bool IsAvailable => false;

        public ValueTask<FileSaveOutcome> SaveTextAsync(string name, string text, string? mimeType = null,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(Reason);

        public ValueTask<FileSaveOutcome> SaveBytesAsync(string name, byte[] content, string? mimeType = null,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(Reason);
    }

    internal sealed class Camera : ICamera
    {
        public bool IsAvailable => false;

        public PermissionState Permission => PermissionState.Denied;

        public ValueTask<ICameraSession?> StartPreviewAsync(CancellationToken cancellationToken = default) =>
            new((ICameraSession?)null);
    }

    internal sealed class Location : ILocation
    {
        public bool IsAvailable => false;

        public PermissionState Permission => PermissionState.Denied;

        public ValueTask<GeoLocation?> GetCurrentAsync(CancellationToken cancellationToken = default) =>
            new((GeoLocation?)null);

        public IDisposable Subscribe(Action<GeoLocation> onChanged) => NoSubscription.Instance;
    }

    internal sealed class MotionSensor : IMotionSensor
    {
        public bool IsAvailable => false;

        public IDisposable Subscribe(Action<MotionReading> onReading) => NoSubscription.Instance;
    }

    internal sealed class Biometrics : IBiometrics
    {
        public bool IsAvailable => false;

        public ValueTask<BiometricResult> AuthenticateAsync(string reason,
            CancellationToken cancellationToken = default) =>
            new(BiometricResult.Unavailable);
    }

    /// <summary>No map app on a server: opening a place is the visitor's device's.</summary>
    internal sealed class Maps : IMaps
    {
        public bool IsAvailable => false;

        public ValueTask<bool> SearchAsync(string query) => new(false);

        public ValueTask<bool> ShowAsync(double latitude, double longitude, string? label = null) => new(false);
    }

    /// <summary>No ceremony on a server: the authenticator that would create or sign is the
    /// visitor's, and the relying party this server is verifies the answer rather than giving
    /// one.</summary>
    internal sealed class Passkeys : IPasskeys
    {
        public bool IsAvailable => false;

        public ValueTask<PasskeyResult> CreateAsync(string options,
            CancellationToken cancellationToken = default) =>
            new(new PasskeyResult(PasskeyOutcome.Unavailable, null));

        public ValueTask<PasskeyResult> AuthenticateAsync(string options,
            CancellationToken cancellationToken = default) =>
            new(new PasskeyResult(PasskeyOutcome.Unavailable, null));
    }

    /// <summary>
    /// The one that does NOT report absence — and the exception is the point. "Offline" here would
    /// mean the SSR pass renders the offline banner into the markup every crawler and every first
    /// paint sees, for visitors who are plainly online, since they just fetched the page. The
    /// server cannot observe the visitor's connection, so it says what the request already proved.
    /// </summary>
    internal sealed class NetworkStatus : INetworkStatus
    {
        public NetworkState Current => new(Online: true, NetworkKind.Other);

        public IDisposable Subscribe(Action<NetworkState> onChanged) => NoSubscription.Instance;
    }

    /// <summary>
    /// Not absent either, for the reason <see cref="NetworkStatus"/> gives: the markup is rendered to be
    /// seen, so it is rendered as the app in front. A page that drew its paused face here would send that
    /// face to every crawler and every first paint. The browser reads the page's real state when it
    /// hydrates, and a tab opened in the background then hears it is hidden (#1566).
    /// </summary>
    internal sealed class AppLifecycle : IAppLifecycle
    {
        public AppLifecycleState Current => AppLifecycleState.Resumed;

        public IDisposable Subscribe(Action<AppLifecycleState> onChanged) => NoSubscription.Instance;
    }

    /// <summary>Nobody types in a page while the server draws it, so an editor opened here has nothing to answer and asks
    /// nothing of the endpoint this same server maps (#2937).</summary>
    internal sealed class CodeServer : ICodeServer
    {
        public IServedCode Open(string name, string path = "") => Unasked.Instance;

        private sealed class Unasked : IServedCode
        {
            internal static readonly Unasked Instance = new();

            public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
                CodeCompletionContext context, CancellationToken cancellation) => Task.FromResult(CodeCompletionList.Empty);

            public Task<CodeHover?> HoverAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
                Task.FromResult<CodeHover?>(null);

            public Task<CodeSignatureHelp?> SignatureHelpAsync(CodeDocument document, CodePosition position,
                CodeSignatureContext context, CancellationToken cancellation) => Task.FromResult<CodeSignatureHelp?>(null);

            public Task<IReadOnlyList<CodeLocation>> DefinitionsAsync(CodeDocument document, CodePosition position,
                CodeDefinitionKind kind, CancellationToken cancellation) => Task.FromResult<IReadOnlyList<CodeLocation>>([]);

            public Task<IReadOnlyList<CodeLocation>> ReferencesAsync(CodeDocument document, CodePosition position,
                CancellationToken cancellation) => Task.FromResult<IReadOnlyList<CodeLocation>>([]);

            public Task<IReadOnlyList<CodeSymbol>> SymbolsAsync(CodeDocument document, CancellationToken cancellation) =>
                Task.FromResult<IReadOnlyList<CodeSymbol>>([]);

            public Task<IReadOnlyList<CodeFold>> FoldsAsync(CodeDocument document, CancellationToken cancellation) =>
                Task.FromResult<IReadOnlyList<CodeFold>>([]);
        }
    }

    /// <summary>
    /// Server rendering has no page to keep a connection for: a component that subscribes in
    /// <c>OnMount</c> renders here and connects nothing, and the browser subscribes once the page runs
    /// there. The connection reads as disconnected, with no event received.
    /// </summary>
    internal sealed class ServerEvents : IServerEvents
    {
        public ServerConnection Connection => ServerConnection.Disconnected;

        public IDisposable Subscribe<T>(ServerTopic<T> topic, Action<T> onEvent, Action<ServerTopicRefusal>? onRefused = null) =>
            NoSubscription.Instance;

        public IDisposable OnConnectionChanged(Action<ServerConnection> onChanged) => NoSubscription.Instance;
    }

    /// <summary>
    /// No browser to send from: server rendering draws the page before any file was chosen, so a page
    /// asks <see cref="IUploads.IsAvailable"/> and draws its area disabled here, and the browser's own
    /// capability takes over when the page runs there. A page that starts one anyway is answered with an
    /// upload that has already failed, saying so, rather than a throw that would fail the render.
    /// </summary>
    internal sealed class Uploads : IUploads
    {
        public bool IsAvailable => false;

        public Upload Start(PickedFile file, UploadPolicy policy) => new UnsentUpload(file, policy);
    }

    /// <summary>The upload a target with nothing to send through answers: failed, and nothing more.</summary>
    private sealed class UnsentUpload(PickedFile file, UploadPolicy policy) : Upload(file, policy)
    {
        public override UploadState State => UploadState.Failed;

        public override long Sent => 0;

        public override string? Error => "This page cannot upload a file until it runs in the browser.";

        public override UploadedFile? Result => null;

        public override void Pause()
        {
        }

        public override void Resume()
        {
        }

        public override void Cancel()
        {
        }

        public override IDisposable Subscribe(Action<Upload> onChanged) => NoSubscription.Instance;
    }

    /// <summary>
    /// No frame around a page the server renders: it is drawn before any page frames it, so it reads
    /// as unframed, a post goes nowhere and no message arrives. The browser's own takes over when the
    /// page runs there, and a page that reads <see cref="IFrameHost.IsFramed"/> in <c>OnMount</c> draws
    /// the same first frame on both sides (#2078).
    /// </summary>
    internal sealed class FrameHost : IFrameHost
    {
        public bool IsFramed => false;

        public void Post(string kind, string data)
        {
        }

        public IDisposable Subscribe(Action<FrameMessage> onMessage) => NoSubscription.Instance;
    }

    /// <summary>Nothing will ever be delivered, so unsubscribing has nothing to undo.</summary>
    private sealed class NoSubscription : IDisposable
    {
        internal static readonly NoSubscription Instance = new();

        public void Dispose()
        {
        }
    }

    /// <summary>
    /// A clock that never ticks, which is the truth rather than a gap: a server renders ONE frame
    /// and sends it, so there is no later for a periodic callback to arrive in. What the visitor
    /// gets is the first paint the component was built with, and the ticking starts when the page
    /// hydrates in their browser.
    /// </summary>
    internal sealed class Clock : IClock
    {
        public IDisposable Every(TimeSpan interval, Action onTick) => NoSubscription.Instance;
    }

    /// <summary>No frames on a server: subscribing succeeds and never fires, so the first paint is
    /// the state the component was built with — the same answer the periodic clock above gives, for
    /// the same reason.</summary>
    internal sealed class FrameTicker : IFrameTicker
    {
        public IDisposable OnFrame(Action<FrameTick> onFrame) => NoSubscription.Instance;
    }

    /// <summary>Analytics during server rendering: a no-op, and not an apology — analytics
    /// describes what a USER did, and SSR is not a user. A page that tracks on the server would
    /// count its own crawlers.</summary>
    internal sealed class Analytics : IAnalytics
    {
        public void Track(string eventName, Dictionary<string, object?>? data = null)
        {
        }
    }
}
