using System.Reflection;
using System.Text;

namespace eQuantic.UI.Build;

/// <summary>
/// A file's path as a member of a typed catalog, the one rule <c>Vectors</c> and <c>Images</c> share:
/// <c>brand/logo-dark.svg</c> is <c>BrandLogoDark</c>. Folders are part of the name rather than nested classes, because a
/// folder in an assets tree is how a designer groups files, not a namespace the app agreed to. A first folder that says
/// the catalog's own name is left out, since <c>Images.ImagesLogo</c> says it twice.
/// </summary>
public static class CatalogMemberName
{
    /// <summary>The members every class inherits, read from <see cref="object"/> rather than listed.</summary>
    private static readonly HashSet<string> Inherited =
    [
        .. typeof(object).GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
            .Select(member => member.Name),
    ];

    /// <summary>The two names the browser's class of a catalog keeps, whose members start in lower case there: no class
    /// has a static field of either.</summary>
    private static readonly HashSet<string> KeptInTheBrowser = ["Constructor", "Prototype"];

    /// <summary>Whether <paramref name="member"/> is a name the class <paramref name="catalog"/> keeps: its own, which
    /// would not compile as a member, one it inherits, which a member would hide, or one its twin in the browser cannot
    /// have.</summary>
    public static bool IsKept(string member, string catalog) =>
        member == catalog || Inherited.Contains(member) || KeptInTheBrowser.Contains(member);

    /// <summary>The member for <paramref name="relativePath"/> in the class <paramref name="catalog"/>, or
    /// <paramref name="unnamed"/> for a file whose name has nothing a member can carry.</summary>
    public static string From(string relativePath, string catalog, string unnamed)
    {
        var path = relativePath.Replace('\\', '/');
        var folder = path.IndexOf('/');
        if (folder > 0 && path[..folder].Equals(catalog, StringComparison.OrdinalIgnoreCase)) path = path[(folder + 1)..];

        var name = new StringBuilder();
        var capitalize = true;
        foreach (var c in path[..^Path.GetExtension(path).Length])
        {
            if (c is '/' or '-' or '_' or ' ' or '.')
            {
                capitalize = true;
                continue;
            }
            if (!char.IsLetterOrDigit(c)) continue;
            name.Append(capitalize ? char.ToUpperInvariant(c) : c);
            capitalize = false;
        }

        if (name.Length == 0) return unnamed;
        // A member cannot start with a digit, and `_2024Report` is what C# itself would need.
        return char.IsDigit(name[0]) ? "_" + name : name.ToString();
    }
}
