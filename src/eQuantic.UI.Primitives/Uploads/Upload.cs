namespace eQuantic.UI.Primitives;

/// <summary>
/// One file on its way to the app's server, under an <see cref="UploadPolicy"/>: what
/// <see cref="IUploads.Start"/> answers with, and what a page holds to show the file's progress and to
/// pause, resume or cancel it.
/// <code>
/// var upload = uploads.Start(file, Uploads.Models);
/// _subscription = upload.Subscribe(_ =&gt; SetState(() =&gt; { }));
/// …
/// if (await upload.WaitForEndAsync() is { } model) await SaveModel(model);
/// </code>
/// <para>
/// The file travels in parts, and an upload whose connection drops goes on from the last part the
/// server holds, by itself. One the person started on an earlier visit goes on too: starting the same
/// file again under the same policy asks the server how much of it already arrived.
/// </para>
/// <para>
/// A file the policy does not accept is refused before a byte is sent: the upload starts
/// <see cref="UploadState.Failed"/>, and <see cref="Refusal"/> names the rule, which the page says in its
/// culture as the server would (<see cref="UploadPolicy.RefusalOf"/>).
/// </para>
/// <para>
/// Its changes are heard through <see cref="Subscribe"/>, which answers an <see cref="IDisposable"/>
/// rather than a .NET event, as <see cref="INetworkStatus"/> does: a component ends its subscription
/// where it ends, in <c>OnUnmount</c>. Each target realizes it over its own transport, and a page never
/// constructs one.
/// </para>
/// </summary>
public abstract class Upload
{
    /// <summary>For a target's realization: the file it sends and the policy it sends it under.</summary>
    protected Upload(PickedFile file, UploadPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(policy);
        File = file;
        Policy = policy;
    }

    /// <summary>The file being sent.</summary>
    public PickedFile File { get; }

    /// <summary>The policy it is sent under.</summary>
    public UploadPolicy Policy { get; }

    /// <summary>Where the upload stands.</summary>
    public abstract UploadState State { get; }

    /// <summary>How many of the file's bytes the server holds, counting the part in flight as it goes.</summary>
    public abstract long Sent { get; }

    /// <summary>How many bytes the file holds: the end <see cref="Sent"/> reaches.</summary>
    public long Size => File.Size;

    /// <summary>
    /// Why the upload <see cref="UploadState.Failed"/>, when its policy did not refuse the file: the server's
    /// reason as it gave it, or the connection's, or a target's with nothing to send through (server
    /// rendering). Null while it has not failed, and when the policy refused the file before it was sent,
    /// which <see cref="Refusal"/> names.
    /// </summary>
    public abstract string? Error { get; }

    /// <summary>
    /// The rule of <see cref="Policy"/> that refused the file, so it failed before a byte was sent; null while
    /// the upload has not failed, and when it failed for a reason <see cref="Error"/> gives. A value rather
    /// than words, so whoever shows it says it in the page's culture: <c>FileUpload</c> with
    /// <c>SdkStrings.UploadRefused(upload.Policy, refusal)</c>, the words the server answers with (#2026).
    /// <para>
    /// It is the policy's own answer for the file, asked again once the upload failed with no reason of its
    /// own: every target asks the policy before it sends, so a file the policy refuses is one that failed for
    /// that reason and no other, and a target that gives a reason (one with nothing to send through) failed for
    /// that one.
    /// </para>
    /// </summary>
    public UploadRefusal? Refusal =>
        State == UploadState.Failed && Error is null ? Policy.RefusalOf(File.Name, File.Size) : null;

    /// <summary>The file as a Server Action receives it, once <see cref="UploadState.Completed"/>; null
    /// before.</summary>
    public abstract UploadedFile? Result { get; }

    /// <summary>Stops sending. The server keeps what arrived. Does nothing unless the upload is waiting
    /// or sending.</summary>
    public abstract void Pause();

    /// <summary>Goes on from where the server stands. Does nothing unless the upload is paused.</summary>
    public abstract void Resume();

    /// <summary>
    /// Stops for good: the upload is <see cref="UploadState.Cancelled"/> at once, and the server is asked to
    /// remove what arrived, again while it is busy with it, which nobody waits for. Does nothing once the
    /// upload completed or was cancelled.
    /// </summary>
    public abstract void Cancel();

    /// <summary>
    /// Listens to the upload: <paramref name="onChanged"/> is called with it on every change from now on,
    /// its state and its progress, not for where it stands now. Disposing stops it; disposing twice is
    /// fine.
    /// </summary>
    public abstract IDisposable Subscribe(Action<Upload> onChanged);

    /// <summary>
    /// Waits for the upload to end, and answers its <see cref="Result"/>: the file once it
    /// <see cref="UploadState.Completed"/>, and null once it <see cref="UploadState.Failed"/> or was
    /// <see cref="UploadState.Cancelled"/>. A page that sends a file as one step of something else awaits it:
    /// <code>
    /// if (await uploads.Start(file, Uploads.Photos).WaitForEndAsync() is { } photo) await AddPhoto(photo);
    /// </code>
    /// <para>
    /// A paused upload has not ended, and the wait goes on until it is resumed and ends. An upload that has
    /// already ended answers at once.
    /// </para>
    /// </summary>
    /// <param name="cancellationToken">Ends the wait, and not the upload, which goes on:
    /// <see cref="Cancel"/> is what stops it.</param>
    /// <exception cref="OperationCanceledException">The token cancelled before the upload ended.</exception>
    public async Task<UploadedFile?> WaitForEndAsync(CancellationToken cancellationToken = default)
    {
        if (!HasEnded)
        {
            var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var changes = Subscribe(_ => EndIfItHas());
            // A subscription hears only what comes after it, and the upload may have ended just before.
            EndIfItHas();
            await ended.Task.WaitAsync(cancellationToken).ConfigureAwait(false);

            void EndIfItHas()
            {
                if (HasEnded) ended.TrySetResult();
            }
        }

        return Result;
    }

    private bool HasEnded => State is UploadState.Completed or UploadState.Failed or UploadState.Cancelled;
}
