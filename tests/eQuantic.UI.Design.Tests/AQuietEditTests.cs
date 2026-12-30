using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// At each key a page is compiled again and what it reaches is not, unless what was typed may mean something there. A private field of a page and the
/// space between two members are typed as often as a body is, and each compiled every module the page reached (#3308).
/// </summary>
public sealed class AQuietEditTests
{
    private const string Before = "public class Home { private int _n = 1; public int Of(int n) => n; public class Kept { } } public class Base { private int _b; } public class Heir : Base { }";

    [Theory]
    [InlineData("_n = 1", "_n = 12", true)]
    [InlineData("private int _n", "private long _count", true)]
    [InlineData("private int _n = 1;", "", true)]
    [InlineData("private int _n = 1;", "private int _n = 1; private string Name { get; set; } private event System.Action Gone; private async void Told() { }", true)]
    [InlineData("=> n;", "=> n + 1;", true)]
    [InlineData("public int Of", "\n\n    /* said */ public  int Of", true)]
    [InlineData("private int _n", "int _n", true)]
    [InlineData("private int _n", "public int _n", false)]
    [InlineData("private int _n", "internal int _n", false)]
    [InlineData("private int _n", "[System.Obsolete] private int _n", false)]
    [InlineData("private int _n", "private static int _n", false)]
    [InlineData("private int _n = 1;", "private Home() { }", false)]
    [InlineData("private int _n = 1;", "private class Own { }", false)]
    [InlineData("private int _n = 1;", "string System.IFormattable.ToString(string f, System.IFormatProvider p) => f;", false)]
    [InlineData("Of(int n)", "Of(int m)", false)]
    [InlineData("Of(int n)", "Of(int n = 2)", false)]
    [InlineData("public class Home", "using System; public class Home", false)]
    [InlineData("public class Home", "#if DEBUG\n#endif\npublic class Home", false)]
    [InlineData("private int _b", "private int _c", false)]
    [InlineData("public class Kept { }", "public class Kept { private int _k; }", true)]
    [InlineData("public class Kept { }", "public partial class Kept { private int _k; }", false)]
    public void AnEdit_IsQuietWhereNoOtherFileReadsIt(string was, string typed, bool quiet)
    {
        using var app = new BuiltApp();
        app.Write("app/Edited.cs", Before);
        var read = HandedSources.Compile(app.Folder, folder: null, [app.File, Path.Combine(app.Folder, "Edited.cs")], File.ReadAllLines(app.RefsFile), TestReferences.Of, _ => true, _ => true);
        var before = CSharpSyntaxTree.ParseText(Before);
        Before.Should().Contain(was);

        QuietEdit.Is(before, CSharpSyntaxTree.ParseText(Before.Replace(was, typed, StringComparison.Ordinal)), read).Should().Be(quiet);
    }
}
