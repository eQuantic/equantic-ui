namespace eQuantic.UI.Primitives;

/// <summary>
/// A kind of file the app takes from a person, declared once in C# that the page and the server both
/// read: its name, the formats it accepts and the largest file it takes. The server refuses what the
/// policy does not accept, whatever the page's own picker let through, so the page's filter is a
/// courtesy to the person and this is the rule.
/// <code>
/// public static readonly UploadPolicy Models = new("models",
///     filters: [new FileFilter("3D models", "stl", "obj", "3mf")],
///     maxSize: 250 * 1024 * 1024);
///
/// builder.Services.AddUI(ui =&gt; ui.UseUploads(uploads =&gt; uploads.Accept(Models)));
/// </code>
/// <para>
/// The server knows a policy by its <see cref="Name"/>, which is unique among the ones it accepts. A policy
/// accepted twice, by a library and by the app, is accepted once when it is the same object or declares the same
/// name, formats, largest size and sign-in rule; another policy under the name is refused.
/// </para>
/// </summary>
public sealed class UploadPolicy
{
    /// <summary>A kind of upload.</summary>
    /// <param name="name">The name the server knows the policy by, unique among the policies it
    /// accepts.</param>
    /// <param name="filters">The formats it accepts, extensions without the dot as
    /// <see cref="FileFilter"/> states them. Empty means any file.</param>
    /// <param name="maxSize">The largest file it accepts, in bytes.</param>
    /// <param name="requireSignedIn">Whether only a signed-in person may upload under it. A visitor's
    /// upload is otherwise kept for the browser that sent it.</param>
    /// <exception cref="ArgumentException">The name is empty or white space.</exception>
    /// <exception cref="ArgumentNullException">The name or the filters are null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The largest size is not positive.</exception>
    public UploadPolicy(string name, IReadOnlyList<FileFilter> filters, long maxSize, bool requireSignedIn = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(filters);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSize);
        Name = name;
        Filters = filters;
        MaxSize = maxSize;
        RequireSignedIn = requireSignedIn;
    }

    /// <summary>The name the server knows the policy by.</summary>
    public string Name { get; }

    /// <summary>The formats the policy accepts; empty means any file.</summary>
    public IReadOnlyList<FileFilter> Filters { get; }

    /// <summary>The largest file the policy accepts, in bytes.</summary>
    public long MaxSize { get; }

    /// <summary>Whether only a signed-in person may upload under the policy.</summary>
    public bool RequireSignedIn { get; }

    /// <summary>
    /// Whether the policy accepts a file named <paramref name="fileName"/>: any file when it has no
    /// filters, otherwise one whose name ends in one of its extensions, compared without regard to case.
    /// The END of the name is compared, not the text after its last dot, so an extension of two parts
    /// (<c>tar.gz</c>) matches as written. A leading dot in a filter is read as absent, as
    /// <see cref="FileFilter"/> states extensions without it.
    /// </summary>
    public bool Accepts(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        if (Filters.Count == 0) return true;
        foreach (var filter in Filters)
        {
            foreach (var extension in filter.Extensions)
            {
                var bare = extension.TrimStart('.');
                if (bare.Length > 0 && fileName.EndsWith("." + bare, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The rule the policy refuses a file named <paramref name="fileName"/> of <paramref name="size"/> bytes
    /// by, or null when it accepts it: a format it does not name first, then a size past its largest. The page
    /// asks before it sends a byte, and the server asks again whatever the page let through. The answer is
    /// a value, and each side says it in the page's culture with the SDK's words for it
    /// (<c>SdkStrings.UploadRefused</c>): "Only STL, OBJ files are accepted here.", "The file is larger than
    /// the 250 MB accepted here." (#2026).
    /// </summary>
    public UploadRefusal? RefusalOf(string fileName, long size)
    {
        if (!Accepts(fileName)) return UploadRefusal.Format;
        if (size > MaxSize) return UploadRefusal.Size;
        return null;
    }
}
