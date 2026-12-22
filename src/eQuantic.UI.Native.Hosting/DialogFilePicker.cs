using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Hosting;

/// <summary>
/// <see cref="IFilePicker"/> on a desktop, through the native open dialog <see cref="IFileDialogs"/> already drives
/// (#1216): the person chooses, and the page gets each chosen file as a <see cref="PickedFile"/> that reads its
/// content without telling the page where it is (<see cref="PathPickedFile"/>).
/// <para>
/// The shell says what type a file is, by the platform's own table (<paramref name="mimeTypeOf"/>, given the
/// file's extension with its dot), as a browser asks its platform: no table is kept here to drift from the
/// system's. A cancelled dialog is an ordinary answer, as <see cref="IFilePicker"/> says.
/// </para>
/// </summary>
public sealed class DialogFilePicker(IFileDialogs dialogs, Func<string, string> mimeTypeOf) : IFilePicker
{
    /// <inheritdoc />
    public bool IsAvailable => true;

    /// <inheritdoc />
    public async ValueTask<PickedFile?> PickFileAsync(IReadOnlyList<FileFilter>? filters = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = await dialogs.PickFile(filters: filters).WaitAsync(cancellationToken);
        return path is null ? null : Open(path);
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<PickedFile>> PickFilesAsync(IReadOnlyList<FileFilter>? filters = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var paths = await dialogs.PickFiles(filters: filters).WaitAsync(cancellationToken);
        return [.. paths.Select(Open).OfType<PickedFile>()];
    }

    /// <summary>The file at <paramref name="path"/>, typed by the platform, or null when there is none to read.</summary>
    public PickedFile? Open(string path) => PathPickedFile.At(path, mimeTypeOf(Path.GetExtension(path)));
}
