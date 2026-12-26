using System.Globalization;
using eQuantic.UI.Codegen;

namespace eQuantic.UI.Build;

/// <summary>
/// The pictures under an app's web root, read once at BUILD time and written as one C# class, <c>Images</c>, with an
/// <c>ImageSource</c> per file: the address the server answers it at and the size its header states (#682). Layout needs a
/// picture's aspect before its file arrives, and this is where an app gets it without stating it.
/// </summary>
public static class ImageCatalog
{
    private const string Class = "Images";

    /// <summary>
    /// Writes the catalog for every picture under <paramref name="webRoot"/>, outside <c>_equantic/</c>, the SDK's own
    /// output. Returns how many it carried: zero writes nothing and removes the catalog an earlier build wrote, so a member
    /// whose file is gone is a compile error again. A picture whose size cannot be read, whose name the catalog cannot
    /// write, or whose member's name is taken, gets no member and a warning, EQ4016, said to <paramref name="log"/>.
    /// </summary>
    /// <param name="webRoot">The folder the server answers files from.</param>
    /// <param name="outputPath">The C# file the catalog is written to.</param>
    /// <param name="namespace">The namespace of the class.</param>
    /// <param name="basePath">The path the web root is served under, the project's <c>StaticWebAssetBasePath</c>: <c>/</c> for
    /// an app, <c>_content/…</c> where a project says so.</param>
    /// <param name="log">Where the build reads what the catalog left out.</param>
    /// <param name="unpublished">The files the project took out of its content, by their full path: the published app has
    /// none of them, so neither has the catalog.</param>
    public static int Write(string webRoot, string outputPath, string @namespace, string basePath, TextWriter log,
        IReadOnlyCollection<string>? unpublished = null)
    {
        var left = new HashSet<string>(unpublished ?? [], StringComparer.Ordinal);
        var prefix = basePath.Replace('\\', '/').Trim('/');
        var pictures = new List<(string Member, WrittenPath Source, ImageRead Size)>();
        // Which file holds a member's name.
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (file, relative) in Pictures(webRoot).Where(picture => !left.Contains(Path.GetFullPath(picture.File))))
        {
            void Unlisted(string why) => log.WriteLine($"{WrittenPath.OnALine(file)}: warning EQ4016: "
                + $"no member of Images for '{WrittenPath.OnALine(relative)}', since {why}.");

            if (WrittenPath.From(prefix.Length == 0 ? relative : $"{prefix}/{relative}") is not { } source)
            {
                Unlisted("the catalog cannot write its name");
                continue;
            }

            var size = Size(file);
            if (size.Refusal is { } why)
            {
                Unlisted(why);
                continue;
            }

            var member = CatalogMemberName.From(relative, Class, "Image");
            if (CatalogMemberName.IsKept(member, Class))
                Unlisted($"'{member}' is a name the class keeps");
            else if (!names.TryAdd(member, relative))
                Unlisted($"'{member}' is already {names[member]}");
            else
                pictures.Add((member, source, size));
        }

        if (pictures.Count == 0)
        {
            if (File.Exists(outputPath)) File.Delete(outputPath);
            return 0;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        var text = Catalog(@namespace, pictures);
        // Only when it CHANGED: rewriting the file every build re-triggers the compiler, and this runs before every one.
        if (!File.Exists(outputPath) || File.ReadAllText(outputPath) != text) File.WriteAllText(outputPath, text);
        return pictures.Count;
    }

    /// <summary>How the web root is walked: every folder and file, hidden ones too, and no link, since what a link points
    /// at may stand outside the web root and a folder of links can point back at itself. A folder that cannot be read
    /// stops the build.</summary>
    private static readonly EnumerationOptions Walk = new()
    {
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
        IgnoreInaccessible = false,
    };

    /// <summary>Every picture under the web root, in the order of its path, with that path written with <c>/</c>.</summary>
    private static IEnumerable<(string File, string Relative)> Pictures(string webRoot) =>
        !Directory.Exists(webRoot)
            ? []
            : Directory.EnumerateFiles(webRoot, "*", Walk)
                .Where(file => PictureHeader.For(Path.GetExtension(file)) is not null)
                .Select(file => (File: file, Relative: Path.GetRelativePath(webRoot, file).Replace(Path.DirectorySeparatorChar, '/')))
                .Where(picture => !picture.Relative.StartsWith("_equantic/", StringComparison.OrdinalIgnoreCase))
                .OrderBy(picture => picture.Relative, StringComparer.Ordinal);

    /// <summary>What the picture at <paramref name="file"/> states, or that it cannot be read: one file's trouble is that
    /// file's warning.</summary>
    private static ImageRead Size(string file)
    {
        try
        {
            return PictureHeader.For(Path.GetExtension(file))!.Read(file);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return ImageRead.Refused("it cannot be read");
        }
    }

    private static string Catalog(string @namespace, IReadOnlyList<(string Member, WrittenPath Source, ImageRead Size)> pictures)
    {
        var code = new CodeWriter();
        code.AppendLine("// <auto-generated/>");
        code.AppendLine("// Written by eqicon from the web root's pictures. Do not edit by hand.");
        code.AppendLine("#nullable enable");
        // The catalog puts itself in scope, as Vectors does, and a global using goes first.
        code.AppendLine($"global using {@namespace};");
        code.AppendLine("using eQuantic.UI.Primitives;");
        code.AppendLine();
        code.AppendLine($"namespace {@namespace};");
        code.AppendLine();
        code.AppendLine("/// <summary>The app's pictures, read from its web root at build time, each with the size its file states.");
        code.AppendLine("/// Draw one with <c>Image(Images.Name, SizeValue.Fill)</c>.</summary>");
        code.AppendLine($"public static class {Class}");
        using (code.BeginScope())
        {
            foreach (var (member, source, size) in pictures)
            {
                code.AppendLine($"/// <summary><c>/{source.Documentation}</c>, {Number(size.Width)} by {Number(size.Height)}.</summary>");
                code.AppendLine($"public static readonly ImageSource {member} = new({WrittenPath.Literal(Address(source.Relative))}, "
                    + $"{Number(size.Width)}f, {Number(size.Height)}f);");
            }
        }

        return code.ToString();
    }

    /// <summary>The address the file is served at. The three characters an address reads as its own syntax are escaped;
    /// a browser escapes what else needs it, and a source written by hand is written the same way.</summary>
    private static string Address(string relative) =>
        "/" + relative.Replace("%", "%25").Replace("#", "%23").Replace("?", "%3F");

    private static string Number(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);
}
