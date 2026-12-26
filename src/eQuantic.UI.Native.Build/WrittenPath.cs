using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Build;

/// <summary>
/// A file's path inside the folder a build reads it from, as the SDK writes it: into a <c>///</c> line or a
/// literal of a generated catalog, and into a line of the build's output. A path that neither can hold whole
/// has no <see cref="WrittenPath"/>, and its file is left out and said.
/// </summary>
public sealed class WrittenPath
{
    private WrittenPath(string relative) => Relative = relative;

    /// <summary>The path relative to its folder, with <c>/</c> between its parts.</summary>
    public string Relative { get; }

    /// <summary>The path as the text of a <c>///</c> line, where <c>&amp;</c> and the angle brackets are markup.</summary>
    public string Documentation => Markup(Relative);

    /// <summary>
    /// The path <paramref name="relativePath"/>, or null where it holds a control character (U+0085 is one), U+2028
    /// or U+2029, or a backslash that is not this system's own separator.
    /// </summary>
    public static WrittenPath? From(string relativePath)
    {
        var relative = relativePath.Replace(Path.DirectorySeparatorChar, '/');
        return relative.Any(c => c == '\\' || EndsALine(c)) ? null : new WrittenPath(relative);
    }

    /// <summary>The C# string literal of <paramref name="value"/>, an address made of a path among them.</summary>
    public static string Literal(string value) => SymbolDisplay.FormatLiteral(value, quote: true);

    /// <summary>
    /// <paramref name="text"/> as part of one line of the build's output: a path, or a message that carries one.
    /// What would end the line or not show in it is written as its code, <c>\u000A</c>, and a backslash stays,
    /// since a path on Windows is made of them and the build reads the place from it.
    /// </summary>
    public static string OnALine(string text)
    {
        if (!text.Any(DoesNotShow)) return text;

        var line = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (DoesNotShow(c)) line.Append(@"\u").Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));
            else line.Append(c);
        }
        return line.ToString();
    }

    private static string Markup(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static bool EndsALine(char c) => char.IsControl(c) || c is '\u2028' or '\u2029';

    /// <summary>A mark that only orders or joins the letters around it stays in a catalog, where a name may need it,
    /// and is written out in a line a person reads.</summary>
    private static bool DoesNotShow(char c) => EndsALine(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format;
}
