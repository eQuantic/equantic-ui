using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The script of a page holds what the page reaches, followed as a build of the app follows it (#3308): from the page, through each
/// name a module imports, to the one type the import means. A module that was missing stopped the page at a name nothing defines, one
/// the page does not reach stopped it with what the build does not refuse, and two types of one name were each other's.
/// </summary>
public sealed class APageHoldsWhatItReachesTests
{
    private static readonly Regex Declared = new(@"(?<=^(?:export )?(?:default )?)(?:class|function) [\w$]+[ (]", RegexOptions.Multiline);

    private static DesignSession Opened(BuiltApp app)
    {
        var session = Sessions.AnyPath();
        session.Initialize(app.Folder, app.RefsFile, generatedDir: null);
        return session;
    }

    /// <summary>The script holds each module the page reaches in another file, whatever the module is: a static class of functions
    /// is one a function, a nested type is one of its own, and one may reach the next through any number of files.</summary>
    [Theory]
    [InlineData("new Text(Money.Of(3))", "function Money$of(")]
    [InlineData("new Text(Money.Of(3))", "function Money$sign(")]
    [InlineData("new Text(Shop.Tax.Of(3))", "function Shop$Tax$of(")]
    [InlineData("new Text(new Cart.Item(2).Says())", "class Cart$Item ")]
    [InlineData("new Text(new Item().Says())", "class Item ")]
    [InlineData("new Text(Step0.Of(3))", "function Step11$of(")]
    [InlineData("new Text(new Till().Says())", "class Memo ")]
    public void APage_HoldsWhatItReachesInAnotherFile(string node, string held)
    {
        using var app = new BuiltApp();
        app.Write("app/Money.cs", "public static class Money { public static string Of(int n) => Sign(n) + n; private static string Sign(int n) => n < 0 ? \"-\" : \"+\"; }");
        app.Write("app/Shop.cs", "public static class Shop { public static class Tax { public static string Of(int n) => \"tax\"; } }");
        app.Write("app/Cart.cs", "public sealed class Cart { public sealed record Item(int N) { public string Says() => \"an item\"; } }");
        app.Write("app/Item.cs", "public sealed class Item { public string Says() => \"one of the shop\"; }");
        app.Write("app/Till.cs", "public sealed class Till { public string Says() => new Common.Memo().Says(); }");
        for (var step = 0; step < 12; step++)
            app.Write($"app/Step{step}.cs", $"public static class Step{step} {{ public static string Of(int n) => {(step == 11 ? "\"end\"" : $"Step{step + 1}.Of(n)")}; }}");

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf(node));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain(held);
        PreviewScript.Stops(compiled.Js, compiled.ClassName).Should().BeEmpty();
    }

    /// <summary>What the build refuses of a type in another file is said, with its file, and no script is answered: the page
    /// stopped at a name nothing defined. What the page does not reach stops nothing and is not in the script, one file further too,
    /// a function beside the one it calls among it.</summary>
    [Theory]
    [InlineData("new Text(Notes.Read())", "Notes.cs(1,", null)]
    [InlineData("new Text(new Notes.Page().Says())", "Notes.cs(2,", null)]
    [InlineData("new Text(new Reader().Says())", "Disk.cs(1,", null)]
    [InlineData("new Text(Tools.Kept())", "Disk.cs(1,", null)]
    [InlineData("new Text(new Beside().Says())", null, "class Beside ")]
    [InlineData("new Text(new Drawer().Says())", null, "class Drawer ")]
    [InlineData("new Text(Tools.Pure())", null, "function Tools$pure(")]
    [InlineData("new Text(new Common.Greeting().Says())", null, "class Greeting ")]
    public void WhatABuildRefusesInAnotherFile_IsSaidWhereThePageReachesIt(string node, string? said, string? held)
    {
        using var app = new BuiltApp(beside: new Dictionary<string, string>
        {
            ["Store.cs"] = "namespace Common; public sealed class Store { public string Read() => System.IO.File.ReadAllText(\"store\"); }",
        });
        app.Write("lib/Greeting.cs", "namespace Common; public sealed class Greeting { public string Says() => \"a greeting\"; } public sealed class Archive { public string Says() => new Store().Read(); }");
        app.Write("app/Disk.cs", "public sealed class Disk { public string Read() => System.IO.File.ReadAllText(\"disk\"); }");
        app.Write("app/Tools.cs", "public static class Tools { public static string Pure() => \"pure\"; public static string Kept() => new Disk().Read(); }");
        app.Write("app/Notes.cs", "public static class Notes { public static string Read() => System.IO.File.ReadAllText(\"notes\");\n"
            + "public sealed class Page { public string Says() => System.IO.File.ReadAllText(\"page\"); } }\n"
            + "public sealed class Beside { public string Says() => \"beside\"; }\n"
            + "public sealed class Reader { public string Says() => new Disk().Read(); }\n"
            + "public sealed class Drawer { public string Says() => \"a drawer\"; public sealed class Key { public string Says() => System.IO.File.ReadAllText(\"key\"); } }");

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf(node));

        compiled.Success.Should().Be(said is null);
        if (said is null) compiled.Marks.Should().BeEmpty();
        else compiled.Marks.Should().ContainSingle().Which.Message.Should().StartWith(said);
        Declared.Matches(compiled.Js).Select(module => module.Value).Should().BeEquivalentTo(held is null ? [] : [held, "class Home "]);
    }

    /// <summary>A refusal that names no place in the file is drawn at its start.</summary>
    [Fact]
    public void ARefusalWithNoPlace_IsAtTheStart()
    {
        using var app = new BuiltApp();
        app.Write("app/Unions.cs", "namespace System.Runtime.CompilerServices; public interface IUnion { object? Value { get; } } public sealed class UnionAttribute : System.Attribute { }");

        var mark = Opened(app).Compile(app.File, BuiltApp.PageOf("new Text(new Pet(new Cat()).Name())") + "\npublic sealed class Cat { }\npublic union Pet(Cat) { public string Name() => \"Tom\"; }").Marks
            .Should().ContainSingle().Subject;

        mark.Code.Should().Be("EQ2008");
        (mark.StartLine, mark.StartColumn, mark.EndLine, mark.EndColumn).Should().Be((0, 0, 0, 1));
    }

    /// <summary>A type of another file that names one of the page's gets the page's as it is typed, never as it was saved, and
    /// one of the page's that names the other first.</summary>
    [Fact]
    public void WhatAnotherFileReachesInThePage_IsAsItIsTyped()
    {
        using var app = new BuiltApp();
        const string Beside = "\npublic sealed class Caption { public string Says() => new Sign().Says(); }\npublic sealed class Label { public string Says() => \"SAID\"; }";
        app.Write("app/Home.cs", BuiltApp.Page + Beside.Replace("SAID", "as saved", StringComparison.Ordinal));
        app.Write("app/Sign.cs", "public sealed class Sign { public string Says() => new Label().Says(); }");

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf("new Text(new Caption().Says())") + Beside.Replace("SAID", "as typed", StringComparison.Ordinal));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain("as typed").And.NotContain("as saved");
    }

    /// <summary>What nothing reaches runs on the server, beside the page too: the entity it stores, the class that reads it.</summary>
    [Fact]
    public void AServersClassInThePagesFile_StopsNothing()
    {
        using var app = new BuiltApp();
        var page = BuiltApp.PageOf("new Text(\"a\")").Replace("    public override", "    [ServerAction] public System.Threading.Tasks.Task<string> Load() => System.Threading.Tasks.Task.FromResult(new NotesStore().Read());\n    public override", StringComparison.Ordinal)
            + "\npublic sealed class NotesStore { public string Read() => System.IO.File.ReadAllText(\"notes\"); }";

        var compiled = Opened(app).Compile(app.File, page);

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain("class Home ").And.NotContain("NotesStore {");
    }

    /// <summary>Every component of the file is one a build starts from, whether the page draws it or not.</summary>
    [Fact]
    public void AnotherComponentOfThePagesFile_IsHeldAndRefusedAsTheBuildDoes()
    {
        using var app = new BuiltApp();
        const string Aside = "\npublic sealed class Aside : eQuantic.UI.Primitives.StatelessComponent { public override VisualNode Build(ComponentContext context) => new Text(SAID); }";
        var session = Opened(app);

        session.Compile(app.File, BuiltApp.PageOf("new Text(\"a\")") + Aside.Replace("SAID", "\"aside\"", StringComparison.Ordinal)).Js.Should().Contain("class Aside ");
        session.Compile(app.File, BuiltApp.PageOf("new Text(\"a\")") + Aside.Replace("SAID", "System.IO.File.ReadAllText(\"a\")", StringComparison.Ordinal)).Marks
            .Should().ContainSingle().Which.Code.Should().Be("EQ2112");
    }

    /// <summary>Two types of one name are two: the script holds the one the page names, whichever file each is in.</summary>
    [Theory]
    [InlineData("Orders", "Billing")]
    [InlineData("Billing", "Orders")]
    public void ATypeOfANameAnotherHas_IsTheOneNamed(string named, string other)
    {
        using var app = new BuiltApp(beside: new Dictionary<string, string>
        {
            ["Orders.cs"] = "namespace Common.Orders { public sealed class Status { public string Says() => \"Orders\"; } public sealed class Kind { public string Says() => \"Orders\"; } }",
            ["Billing.cs"] = "namespace Common.Billing { public sealed class Status { public string Says() => \"Billing\"; } }\nnamespace Common.Selling { public sealed class Status { public string Says() => \"Selling\"; } }",
        });

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf($"new Text(new Common.{named}.Status().Says())"));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain($"'{named}'").And.NotContain($"'{other}'").And.NotContain("'Selling'");
    }

    /// <summary>A module is known by its type's name alone, so the build refuses a library's type of a name the app has too, and two of
    /// one name that the page reaches. So does the editor, which drew the app's in the place of the library's.</summary>
    [Theory]
    [InlineData("new Text(new Common.Greeting().Says())", "EQ1005")]
    [InlineData("new Text(new Acme.Data.Greeting().Says() + new Till().Says())", "EQ1005")]
    [InlineData("new Text(new Acme.Data.Greeting().Says())", null)]
    public void TwoTypesOfOneName_AreRefusedAsTheBuildDoes(string node, string? code)
    {
        using var app = new BuiltApp(beside: new Dictionary<string, string>
        {
            ["Seal.cs"] = "namespace Common; public sealed class Seal { public string Says() => new Greeting().Says(); }",
        });
        app.Write("app/Greeting.cs", "namespace Acme.Data; public sealed class Greeting { public string Says() => \"of the app\"; }");
        app.Write("app/Till.cs", "public sealed class Till { public string Says() => new Common.Seal().Says(); }");

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf(node));

        compiled.Marks.Select(mark => mark.Code).Should().Equal(code is null ? [] : [code]);
        compiled.Js.Contains("of the app", StringComparison.Ordinal).Should().Be(code is null);
    }

    /// <summary>A static class of functions is one module a function, whichever half each is written in.</summary>
    [Fact]
    public void AClassInTwoFiles_IsHeldFromBoth()
    {
        using var app = new BuiltApp();
        app.Write("app/Money.cs", "public static partial class Money { public static string Of(int n) => Sign(n) + n; }");
        app.Write("app/Money.Sign.cs", "public static partial class Money { private static string Sign(int n) => n < 0 ? \"-\" : \"+\"; }");

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf("new Text(Money.Of(3))"));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain("function Money$of(").And.Contain("function Money$sign(");
    }

    /// <summary>A type written since the app was opened is found, in a buffer not saved yet or in one of a file that was there.</summary>
    [Theory]
    [InlineData("Sign.cs")]
    [InlineData("Fresh.cs")]
    public void ATypeMadeSinceTheAppWasOpened_IsHeld(string file)
    {
        using var app = new BuiltApp();
        app.Write("app/Sign.cs", "public sealed class Sign { }");
        var session = Opened(app);
        session.SyncBuffers([new OpenBuffer(Path.Combine(app.Folder, file), "public sealed class Fresh { public string Says() => \"fresh\"; }")]);

        var compiled = session.Compile(app.File, BuiltApp.PageOf("new Text(new Fresh().Says())"));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain("class Fresh ");
    }

    /// <summary>A file the page reaches that C# cannot read, as one is while it is typed in, refuses the page once with what C# says of it, where it says
    /// it. One the page does not reach stops nothing.</summary>
    [Theory]
    [InlineData("var a = 1 + ;", "CS1525")]
    [InlineData("foreach (var x in ) { }", "CS1525")]
    [InlineData("var a = true ? 1 ;", "CS1003,CS1525")]
    [InlineData("var a = () => ;", "CS1525")]
    [InlineData("var a = System.Math.Max(1, );", "CS1525")]
    [InlineData("var a = new", "CS1002,CS1526")]
    public void AFileHalfTyped_IsSaidWhereItStops(string statement, string said)
    {
        using var app = new BuiltApp();
        const string Card = "public sealed class Kard { public string Says() { ; return \"a card\"; } }\npublic sealed class Other { public string Says() => \"other\"; }";
        const string Greeting = "namespace Common; public sealed class Greeting { public string Says() { ; return \"a greeting\"; } }";
        var card = app.Write("app/Card.cs", Card);
        app.Write("app/Label.cs", "public sealed class Label { public string Says() => \"a label\"; }");
        var session = Opened(app);
        session.SyncBuffers([new OpenBuffer(card, Card.Replace("{ ;", "{ " + statement, StringComparison.Ordinal)),
            new OpenBuffer(app.LibrarySource, Greeting.Replace("{ ;", "{ " + statement, StringComparison.Ordinal))]);

        foreach (var (node, file) in new[] { ("new Text(new Kard().Says() + new Other().Says())", "Card.cs(1,"), ("new Text(new Common.Greeting().Says())", "Greeting.cs(1,") })
        {
            var marks = session.Compile(app.File, BuiltApp.PageOf(node)).Marks;
            marks.Select(mark => mark.Code).Order().Should().Equal(said.Split(','));
            marks.Should().OnlyContain(mark => mark.Message.StartsWith(file, StringComparison.Ordinal));
        }
        session.Compile(app.File, BuiltApp.PageOf("new Text(new Label().Says())")).Js.Should().Contain("a label");
    }

    /// <summary>What was refused while another file was being typed in is refused no longer once it is mended, whichever file that is
    /// and however it is mended: typed, saved, or closed with nothing kept.</summary>
    [Theory]
    [InlineData("typed")]
    [InlineData("saved")]
    [InlineData("closed")]
    public void WhatIsMendedInAnotherFile_IsRefusedNoLonger(string how)
    {
        using var app = new BuiltApp();
        app.Write("app/Sign.cs", "public sealed class Sign { public string Says() => new Label().Says(); }");
        const string Whole = "public sealed class Label { public string Says() => \"a label\"; }";
        var label = app.Write("app/Label.cs", Whole);
        var session = Opened(app);
        var page = BuiltApp.PageOf("new Text(new Sign().Says())");
        session.Compile(app.File, page).Js.Should().Contain("a label");

        session.SyncBuffers([new OpenBuffer(label, Whole.Replace("Says", "Sa", StringComparison.Ordinal))]);
        session.Compile(app.File, page).Marks.Should().ContainSingle().Which.Message.Should().StartWith("Sign.cs(1,");

        if (how == "saved") Saved(label, Whole.Replace("a label", "another label", StringComparison.Ordinal));
        session.SyncBuffers(how == "typed" ? [new OpenBuffer(label, Whole)] : []);
        var mended = session.Compile(app.File, page);
        mended.Marks.Should().BeEmpty();
        mended.Js.Should().Contain(how == "saved" ? "another label" : "a label");
    }

    /// <summary>A body copied into another type's module is read there again when it is typed: a default of an interface is written into
    /// each class that takes it.</summary>
    [Fact]
    public void ABodyAnotherModuleHolds_IsAsItIsTyped()
    {
        using var app = new BuiltApp();
        app.Write("app/Sign.cs", "public sealed class Sign : ISaid { }");
        const string Said = "public interface ISaid { string Says() => \"SAID\"; }";
        var said = app.Write("app/ISaid.cs", Said);
        var session = Opened(app);
        var page = BuiltApp.PageOf("new Text(((ISaid)new Sign()).Says())");
        session.Compile(app.File, page).Js.Should().Contain("SAID");

        session.SyncBuffers([new OpenBuffer(said, Said.Replace("SAID", "TYPED", StringComparison.Ordinal))]);

        session.Compile(app.File, page).Js.Should().Contain("TYPED").And.NotContain("SAID");
    }

    /// <summary>What two modules of the script take of the runtime is imported once: declared twice, it is no script.</summary>
    [Fact]
    public void ANameOfTheRuntimeTwoModulesUse_IsImportedOnce()
    {
        using var app = new BuiltApp();
        app.Write("app/Card.cs", "public sealed class Kard : eQuantic.UI.Primitives.StatelessComponent { public override eQuantic.UI.Primitives.VisualNode Build(eQuantic.UI.Primitives.ComponentContext context) => new eQuantic.UI.Components.Button(\"a card\"); }");
        var session = Sessions.AnyPath();
        session.Initialize(app.Folder, app.RefsFile, generatedDir: null, runtimeModules: app.WritesARuntimeOf("Button"));

        var compiled = session.Compile(app.File, BuiltApp.PageOf("new eQuantic.UI.Components.Button(\"a page\")") .Replace("return page;", "page.Add(new Kard()); return page;", StringComparison.Ordinal));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Split('\n').Count(line => line.Contains("\"@equantic/runtime/Button.js\"", StringComparison.Ordinal)).Should().Be(1);
        compiled.Js.Split('\n').Count(line => line.Contains("\"@equantic/runtime\"", StringComparison.Ordinal)).Should().Be(1);
    }

    /// <summary>A type of the app's that has the name of one of the runtime's is the app's where the app names it and the runtime's where a module
    /// means that one, in one script. The page itself may have the name.</summary>
    [Theory]
    [InlineData("Home", "new eQuantic.UI.Primitives.Row()", "new Acme.Row()")]
    [InlineData("Home", "new eQuantic.UI.Primitives.Row()", "new Text(new Acme.Badge().Says())")]
    [InlineData("Badge", "new Kard()", "new eQuantic.UI.Components.Badge(3)")]
    public void ATypeWithANameOfTheRuntimes_IsOneOfTwoInTheScript(string page, string node, string beside)
    {
        using var app = new BuiltApp();
        app.Write("app/Row.cs", "namespace Acme; public sealed class Row : eQuantic.UI.Primitives.StatelessComponent { public override eQuantic.UI.Primitives.VisualNode Build(eQuantic.UI.Primitives.ComponentContext context) => new eQuantic.UI.Primitives.Text(\"mine\"); }");
        if (page != "Badge") app.Write("app/Badge.cs", "namespace Acme; public sealed class Badge { public string Says() => \"mine\"; }");
        app.Write("app/Card.cs", $"using eQuantic.UI.Primitives; public sealed class Kard : eQuantic.UI.Primitives.StatelessComponent {{ public override VisualNode Build(ComponentContext context) => {beside}; }}");

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf(node).Replace("return page;", "page.Add(new Kard()); page.Add(new eQuantic.UI.Components.Badge(4)); return page;", StringComparison.Ordinal)
            .Replace("class Home", $"class {page}", StringComparison.Ordinal).Replace(page == "Badge" ? "page.Add(new eQuantic.UI.Components.Badge(4)); " : "\0", "", StringComparison.Ordinal));

        compiled.Marks.Should().BeEmpty();
        PreviewScript.Stops(compiled.Js, compiled.ClassName).Should().BeEmpty();
    }

    /// <summary>A module the script sets apart keeps every line of its own: text of the page that reads as code is text.</summary>
    [Fact]
    public void TextThatReadsAsAModule_IsText()
    {
        using var app = new BuiltApp();
        const string Text = "\nimport { Row } from \\\"./Row\\\";\nexport class Row { }\n";
        app.Write("app/Row.cs", "namespace Acme; public sealed class Row { public string Says() => \"mine\"; }");
        app.Write("app/Card.cs", "using eQuantic.UI.Primitives; public sealed class Kard : eQuantic.UI.Primitives.StatelessComponent { public override VisualNode Build(ComponentContext context) => new Text(new Acme.Row().Says()); }");

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf("new eQuantic.UI.Primitives.Row()").Replace("return page;", $"page.Add(new Kard()); page.Add(new Text(\"{Text.Replace("\n", "\\n", StringComparison.Ordinal)}\")); return page;", StringComparison.Ordinal));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain("export class Row { }");
        PreviewScript.Stops(compiled.Js, compiled.ClassName).Should().BeEmpty();
    }

    /// <summary>A file of a library is shown with each of its types, two of one name in two namespaces among them, which the page of a build never
    /// reaches together.</summary>
    [Fact]
    public void AFileOfALibraryWithTwoTypesOfOneName_IsShown()
    {
        using var app = new BuiltApp(beside: new Dictionary<string, string>
        {
            ["Sheet.cs"] = "namespace Common.Orders { public sealed class Status { public string Says() => \"Orders\"; } }\nnamespace Common.Billing { public sealed class Status { public string Says() => \"Billing\"; } }\n"
                + "namespace Common { public sealed class Sheet : eQuantic.UI.Primitives.StatelessComponent { public override eQuantic.UI.Primitives.VisualNode Build(eQuantic.UI.Primitives.ComponentContext context) => new eQuantic.UI.Primitives.Text(new Billing.Status().Says()); } }",
        });
        var file = Path.Combine(Path.GetDirectoryName(app.LibrarySource)!, "Sheet.cs");
        var session = Opened(app);

        var alone = session.Compile(file, File.ReadAllText(file));
        alone.Marks.Should().BeEmpty();
        alone.ClassName.Should().Be("Sheet");
        alone.Js.Should().Contain("'Billing'").And.NotContain("'Orders'");
        PreviewScript.Stops(alone.Js, alone.ClassName).Should().BeEmpty();
        session.Compile(app.File, BuiltApp.PageOf("new Common.Sheet()")).Marks.Should().BeEmpty();
    }

    /// <summary>A file that holds no component is shown for the types the browser can hold, and one of the server's is a file with no component in it,
    /// which is what a build makes of it.</summary>
    [Theory]
    [InlineData("public sealed class Disk { public string Read() => System.IO.File.ReadAllText(\"disk\"); }", null)]
    [InlineData("public enum Kind { One }", null)]
    [InlineData("public sealed class Disk { public string Read() => System.IO.File.ReadAllText(\"disk\"); } public sealed record Item(string Name);", "Item")]
    public void AFileWithNoComponent_IsShownForWhatTheBrowserHolds(string text, string? held)
    {
        using var app = new BuiltApp();
        var file = app.Write("app/Disk.cs", text);

        var compiled = Opened(app).Compile(file, text);

        compiled.ClassName.Should().Be(held ?? "");
        compiled.Marks.Select(mark => mark.Code).Should().Equal(held is null ? ["EQD001"] : []);
    }

    /// <summary>A project's folder may hold another project's, and each type is the one's whose compilation has it, whether the build says what each
    /// compiled or leaves their folders to be read.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AProjectInAnothersFolder_HoldsItsOwn(bool listed)
    {
        using var app = new BuiltApp();
        app.Write("lib/inner/Inner.cs", "namespace Inner; public sealed class Deep { public string Says() => \"deep\"; }");
        app.References("Inner", "lib/inner", "lib/inner/Inner.cs");
        if (!listed) app.SaysNoSources();

        var compiled = Opened(app).Compile(app.File, BuiltApp.PageOf("new Text(new Inner.Deep().Says())"));

        compiled.Marks.Should().BeEmpty();
        compiled.Js.Should().Contain("deep");
    }

    private static void Saved(string file, string text)
    {
        var before = File.GetLastWriteTimeUtc(file);
        File.WriteAllText(file, text);
        // A disk keeps times no finer than its own, and what is saved next is saved later.
        File.SetLastWriteTimeUtc(file, before.AddSeconds(2));
    }
}
