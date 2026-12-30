using eQuantic.UI.Design;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The preview is one script, so the file that declares what a page imports is compiled and inlined ahead of it, found by the
/// name of the module the page asks for. It was looked for by the type's own name, and a module has another where the type is
/// written under another: a class in lower case (<c>item$</c>, #2919), a nested one (<c>Outer$Inner</c>, #584), a method of a
/// static class (<c>Prices$net</c>, #2196) and an interface's statics. The page then named something nothing defines.
/// </summary>
public sealed class ThePreviewFindsTheFileOfAModuleTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eq-module-" + Guid.NewGuid().ToString("N"));
    private readonly DesignSession _session = Sessions.AnyPath();

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    [Theory]
    [InlineData("a class", "public class Item { public string Made() => \"made\"; }", "new Item().Made()", "class Item ")]
    [InlineData("a class in lower case", "public class item { public string Made() => \"made\"; }", "new item().Made()", "class item$ ")]
    [InlineData("a record in lower case", "public record item(string Made);", "new item(\"made\").Made", "class item$ ")]
    [InlineData("a nested class", "public class Outer { public class Inner { public string Made() => \"made\"; } }", "new Outer.Inner().Made()", "class Outer$Inner ")]
    [InlineData("a method of a static class", "public static class Prices { public static string Net(int n) => \"made\" + n; }", "Prices.Net(2)", "Prices$net")]
    [InlineData("a method of a static class in lower case", "public static class prices { public static string Net(int n) => \"made\" + n; }", "prices.Net(2)", "prices$$net")]
    [InlineData("a method of a nested static class", "public class Shop { public static class Prices { public static string Net(int n) => \"made\" + n; } }", "Shop.Prices.Net(2)", "Shop$Prices$net")]
    [InlineData("a static class that holds state", "public static class Held { public static int N = 3; public static string Up() => \"made\" + N++; }", "Held.Up()", "class Held ")]
    [InlineData("an interface's static", "public interface IShape { static string Of(int n) => \"made\" + n; }", "IShape.Of(2)", "class IShape ")]
    [InlineData("a generic interface's static", "public interface IShape<T> { static string Of(int n) => \"made\" + n; }", "IShape<int>.Of(2)", "class IShape$1 ")]
    public void WhatAnotherFileDeclares_IsInThePreview(string what, string declared, string read, string written)
    {
        var compiled = Preview(read, ("Elsewhere.cs", declared));

        compiled.Success.Should().BeTrue($"{what}: {string.Join("; ", compiled.Marks.Select(mark => mark.ToString()))}");
        compiled.Js.Should().Contain("'made'", $"{what} is declared in the preview:\n{compiled.Js}");
        compiled.Js.Should().Contain(written).And.NotContain("from \"./");
    }

    /// <summary>A nested type of the same name is another module, whichever of the files is read first.</summary>
    [Fact]
    public void ANestedTypeOfTheSameName_InAnotherFile_IsNotTheOneThePageNames()
    {
        const string Nested = "public class {0} {{ public class Item {{ public string Made() => \"nested\"; }} }}";
        var compiled = Preview("new Item().Made()",
            ("Above.cs", string.Format(Nested, "Above")),
            ("Elsewhere.cs", "public class Item { public string Made() => \"made\"; }"),
            ("Under.cs", string.Format(Nested, "Under")));

        compiled.Success.Should().BeTrue(string.Join("; ", compiled.Marks.Select(mark => mark.ToString())));
        compiled.Js.Should().Contain("class Item ").And.Contain("'made'").And.NotContain("'nested'");
    }

    private CompileResult Preview(string read, params (string Name, string Text)[] others)
    {
        var page = $$"""
            using eQuantic.UI.Primitives;

            [Page("/probe")]
            public sealed class Probe : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text({{read}}, TypeRole.BodyM);
            }
            """;
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "Probe.cs"), page);
        foreach (var (name, text) in others) File.WriteAllText(Path.Combine(_directory, name), text + "\n");
        File.WriteAllText(Path.Combine(_directory, "Probe.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        _session.Initialize(_directory, AppReferences.WriteTo(_directory), generatedDir: null);

        return _session.Compile(Path.Combine(_directory, "Probe.cs"), page);
    }
}
