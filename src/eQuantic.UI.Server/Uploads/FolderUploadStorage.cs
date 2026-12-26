using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// The <see cref="IUploadStorage"/> an app has until it registers its own: each upload's bytes in a file
/// named by its id, and its record beside them as <c>&lt;id&gt;.upload.json</c>, in the folder the options
/// name. The records are read back the first time the storage is asked, so an upload cut off by a restart
/// or a deploy can still be continued, and received, by its owner and nobody else. The folder is private to
/// the account that runs the app, unless it was there already with permissions the app's owner gave it.
/// <para>
/// Once read, the records are held in memory, since this storage is the only writer of its folder: it
/// serves ONE instance of the app. An app that runs several registers a storage they all reach.
/// </para>
/// </summary>
internal sealed class FolderUploadStorage : IUploadStorage
{
    private const string RecordSuffix = ".upload.json";

    /// <summary>The size of the buffer a file is written and read through.</summary>
    private const int BufferSize = 81920;

    /// <summary>What a folder of uploads allows, where permissions are Unix's: everything to its account, and nothing to any other.</summary>
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    private readonly ConcurrentDictionary<string, StoredUpload> _records = new(StringComparer.Ordinal);
    private readonly Lazy<Task> _loaded;
    private readonly ILogger<FolderUploadStorage> _logger;

    public FolderUploadStorage(IOptions<UploadsOptions> options, IHostEnvironment environment, ILogger<FolderUploadStorage> logger)
    {
        _logger = logger;
        Folder = FolderOf(options.Value, environment);
        if (string.IsNullOrWhiteSpace(options.Value.Folder)) CreateOwn(Folder);
        else Create(Folder);
        logger.LogInformation("Uploads are kept in {Folder}", Folder);
        _loaded = new Lazy<Task>(LoadAsync);
    }

    /// <summary>The folder the uploads are kept in.</summary>
    public string Folder { get; }

    public async ValueTask CreateAsync(StoredUpload upload, CancellationToken cancellationToken = default)
    {
        await _loaded.Value;
        // The bytes first, empty, so a record the storage answers by always has a file to append to.
        await using (new FileStream(BytesPath(upload.Id), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
        }

        await File.WriteAllTextAsync(RecordPath(upload.Id), JsonSerializer.Serialize(upload), cancellationToken);
        _records[upload.Id] = upload;
    }

    public async ValueTask<StoredUpload?> FindAsync(string id, CancellationToken cancellationToken = default)
    {
        await _loaded.Value;
        return _records.GetValueOrDefault(id);
    }

    public ValueTask<long> LengthAsync(string id, CancellationToken cancellationToken = default)
    {
        var file = new FileInfo(BytesPath(id));
        return ValueTask.FromResult(file.Exists ? file.Length : 0);
    }

    public async ValueTask<long> AppendAsync(string id, long offset, Stream content, CancellationToken cancellationToken = default)
    {
        // Opened alone, so the length read is still the length when the bytes are written after it.
        await using var file = new FileStream(BytesPath(id), FileMode.Open, FileAccess.Write, FileShare.None, BufferSize,
            FileOptions.Asynchronous);
        if (file.Length != offset) return 0;
        file.Position = offset;
        try
        {
            await content.CopyToAsync(file, BufferSize, cancellationToken);
        }
        finally
        {
            // What arrived before a cut is kept, as far as it was written: the page asks the length and
            // sends the rest from there.
            await file.FlushAsync(CancellationToken.None);
        }

        return file.Position - offset;
    }

    public ValueTask<Stream> OpenReadAsync(string id, CancellationToken cancellationToken = default)
    {
        var path = BytesPath(id);
        if (!File.Exists(path))
            throw new FileNotFoundException("The upload's content is gone: it was deleted, or it expired.", id);
        // Shared for deleting, so a Server Action that deletes the file while a stream of it is open is
        // not refused where the platform locks an open file.
        return ValueTask.FromResult<Stream>(new FileStream(path, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete, BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan));
    }

    public async ValueTask DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        await _loaded.Value;
        // The files first, the record's last, and the index only once they are gone: a delete that fails
        // leaves the upload as it was, counted, and removed by a later sweep. The side files an earlier
        // version's engine kept beside the bytes (<id>.uploadlength, .metadata…) go with them.
        File.Delete(BytesPath(id));
        foreach (var side in Directory.EnumerateFiles(Folder, id + ".*"))
            if (!side.EndsWith(RecordSuffix, StringComparison.Ordinal)) File.Delete(side);
        File.Delete(RecordPath(id));
        _records.TryRemove(id, out _);
    }

    public async IAsyncEnumerable<StoredUpload> ListAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await _loaded.Value;
        foreach (var record in _records.Values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return record;
        }
    }

    private async Task LoadAsync()
    {
        foreach (var path in Directory.EnumerateFiles(Folder, "*" + RecordSuffix))
        {
            var id = Path.GetFileName(path)[..^RecordSuffix.Length];
            try
            {
                var record = JsonSerializer.Deserialize<StoredUpload>(await File.ReadAllTextAsync(path));
                // A record names the bytes of its own file name and no other, and a record whose bytes
                // are gone (removed while the server was down) is forgotten.
                if (record is not null && record.Id == id && UploadStore.IsId(id) && File.Exists(BytesPath(id)))
                    _records[id] = record;
                else
                    File.Delete(path);
            }
            catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
            {
                _logger.LogWarning(exception, "Skipped the unreadable upload record {File}", path);
            }
        }
    }

    private string BytesPath(string id) => Path.Combine(Folder, id);

    private string RecordPath(string id) => Path.Combine(Folder, id + RecordSuffix);

    /// <summary>
    /// The folder the options name, under the app's content root when relative, or else one of the
    /// account's and the app's own in the system's temporary folder: two apps on one machine never share
    /// uploads they did not choose to share, and neither do two accounts that run the same app. It stands
    /// in the temporary folder itself, since a folder between the two would belong to whichever account ran
    /// an app first, and no other could write in it (#3009).
    /// </summary>
    internal static string FolderOf(UploadsOptions options, IHostEnvironment environment)
    {
        if (!string.IsNullOrWhiteSpace(options.Folder))
            return Path.GetFullPath(options.Folder, environment.ContentRootPath);
        var invalid = Path.GetInvalidFileNameChars();
        // An account with no name, as a container's may be, leaves its part out.
        var name = string.Join('-', new[] { "equantic-uploads", Environment.UserName, environment.ApplicationName }
            .Where(part => !string.IsNullOrEmpty(part)));
        return Path.Combine(Path.GetTempPath(), new string(name.Select(c => invalid.Contains(c) ? '-' : c).ToArray()));
    }

    /// <summary>Creates a folder nobody but this account reads. One that is there keeps the permissions it has.</summary>
    private static void Create(string folder)
    {
        // Windows gives a new folder the permissions of the one it is in, and its temporary folder is the account's.
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(folder);
        else Directory.CreateDirectory(folder, OwnerOnly);
    }

    /// <summary>
    /// Creates the folder no setting named, or takes back the one an earlier run left. Every account of a Unix
    /// machine writes in the same temporary folder, so one that is there is used only when it is this account's,
    /// which is the one its permissions can be set by.
    /// </summary>
    private static void CreateOwn(string folder)
    {
        Create(folder);
        if (OperatingSystem.IsWindows()) return;
        UnauthorizedAccessException? refused = null;
        if (new DirectoryInfo(folder).LinkTarget is null)
        {
            try
            {
                File.SetUnixFileMode(folder, OwnerOnly);
                return;
            }
            catch (UnauthorizedAccessException exception)
            {
                refused = exception;
            }
        }

        throw new InvalidOperationException(
            $"Uploads cannot be kept in {folder}, the folder used when {UploadsOptions.SectionName}:{nameof(UploadsOptions.Folder)} " +
            "names none: it is not this account's own. Name a folder of the app's there.", refused);
    }
}
