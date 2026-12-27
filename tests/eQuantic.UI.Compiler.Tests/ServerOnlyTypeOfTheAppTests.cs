using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A type of the app the build writes no module for, a top-level <c>[ServerOnly]</c> class among them,
/// is refused where client code writes its name (#823), by the rule a nested one already was (#584):
/// it, or a class it derives from, is <c>[ServerOnly]</c> or an attribute, or it is declared inside a
/// type that is. The fence said nothing of a type the compilation in hand declares, so a page that
/// called the app's own <c>Vault.Key()</c> built in silence and threw <c>Vault is not defined</c> in the
/// browser, while the same <c>Vault</c> in a referenced project was refused.
/// <para>
/// Refused exactly where the module would name a twin nothing writes, and nowhere else: a position the
/// module writes as nothing (a component's field or parameter, annotated <c>any</c>; a cast; a
/// <c>nameof</c>) is free, and so is code that never crosses (a Server Action's body, a
/// <c>[ServerOnly]</c> member).
/// </para>
/// </summary>
public sealed class ServerOnlyTypeOfTheAppTests
{
    /// <summary>Server code of the app, in the namespace <c>NS</c>: one type of each shape the build
    /// keeps out.</summary>
    private const string ServerTypes =
        """
        using eQuantic.UI.Primitives;

        namespace NS;

        [ServerOnly]
        public static class Vault
        {
            public static string Key() => Environment.GetEnvironmentVariable("VAULT_KEY") ?? "k";
            public static string Name => "vault";
            public const int Most = 50;
        }

        [ServerOnly]
        public static class Safe<T>
        {
            public static string Key() => "k";
        }

        [ServerOnly]
        public class Book<T>
        {
            public static string Title() => "t";
        }

        [ServerOnly]
        public sealed class Ledger
        {
            public int Total => 1;
            public static Ledger Open() => new();
            public string Describe() => "ledger";
        }

        [ServerOnly]
        public struct Amount
        {
            public int V;
            public static Amount operator +(Amount a, Amount b) => new Amount { V = a.V + b.V };
        }

        [ServerOnly]
        public static class Seal
        {
            public static string Sealed(this string text) => text + "!";
        }

        [ServerOnly]
        public sealed record Secret(string V);

        [ServerOnly]
        public class Account
        {
            public int N => 1;
        }

        public sealed class Savings : Account { }

        public sealed class MarkAttribute : Attribute
        {
            public string Of => "mark";
        }
        """;

    /// <summary>A type that crosses and hands out a value of a kept-out struct.</summary>
    private const string ShopType =
        "namespace NS;\n\npublic static class Shop\n{\n    public static Amount Price() => default;\n}\n";

    /// <summary>A page of <paramref name="kind"/> with <paramref name="members"/>, whose Build shows
    /// <paramref name="shown"/>.</summary>
    private static string Page(string kind, string members, string shown, string usings) =>
        $$"""
        using eQuantic.UI.Primitives;
        {{usings}}
        namespace App.Screens;

        public sealed class Home : {{kind}}
        {
        {{members}}

            public override VisualNode Build(ComponentContext context) =>
                Text({{shown}}, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }
        """;

    /// <summary>The server types in the app's own project, or in a project it references; the page in
    /// the app, naming them through the namespace <c>NS</c> stands for.</summary>
    private static Solution Of(bool inALibrary, string kind, string members, string shown, string usings = "")
    {
        var space = inALibrary ? "Common" : "App.Model";
        var page = Page(kind, members.Replace("NS", space), shown.Replace("NS", space),
            $"using {space};\n" + usings.Replace("NS", space));
        var solution = new Solution();
        return inALibrary
            ? solution
                .Library("Common", files: [("Vault.cs", ServerTypes.Replace("NS", space))])
                .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", page)])
            : solution.App("App", globalUsings: SharedLibrary.Factories, files:
            [
                ("Model/Vault.cs", ServerTypes.Replace("NS", space)),
                ("Screens/Home.cs", page),
            ]);
    }

    /// <summary>Every way client code writes the name of a type the build keeps out.</summary>
    public static TheoryData<string, string, string, string, string, bool> Named()
    {
        var data = new TheoryData<string, string, string, string, string, bool>();
        foreach (var inALibrary in new[] { false, true })
        {
            data.Add("a call, on a stateless page", "StatelessComponent", "", "", "Vault.Key()", inALibrary);
            data.Add("a call, on a stateful page", "StatefulComponent", "", "", "Vault.Key()", inALibrary);
            data.Add("a call, block-bodied", "StatelessComponent", "",
                "    private static string Read()\n    {\n        var key = Vault.Key();\n        return key;\n    }", "Read()", inALibrary);
            data.Add("a call qualified by its namespace", "StatelessComponent", "", "", "NS.Vault.Key()", inALibrary);
            data.Add("a call through its type arguments", "StatelessComponent", "", "", "Book<int>.Title()", inALibrary);
            data.Add("a call through its type arguments, qualified by its namespace", "StatelessComponent", "", "", "NS.Book<int>.Title()", inALibrary);
            data.Add("a call through a static class's type arguments", "StatefulComponent", "", "", "Safe<int>.Key()", inALibrary);
            data.Add("a call through an alias of its closed type", "StatelessComponent", "using Shut = NS.Book<int>;", "", "Shut.Title()", inALibrary);
            data.Add("a static read", "StatelessComponent", "", "", "Vault.Name", inALibrary);
            data.Add("a construction", "StatelessComponent", "", "", "new Ledger().Total.ToString()", inALibrary);
            data.Add("a static factory", "StatefulComponent", "", "", "Ledger.Open().Total.ToString()", inALibrary);
            data.Add("a call through using static", "StatelessComponent", "using static NS.Vault;", "", "Key()", inALibrary);
            data.Add("a read through using static", "StatelessComponent", "using static NS.Vault;", "", "Name", inALibrary);
            data.Add("a method group", "StatelessComponent", "", "    private static readonly Func<string> Read = Vault.Key;", "Read()", inALibrary);
            data.Add("an extension", "StatelessComponent", "", "", "\"x\".Sealed()", inALibrary);
            data.Add("a [ServerOnly] record", "StatelessComponent", "", "", "new Secret(\"x\").V", inALibrary);
            data.Add("a class over a [ServerOnly] base", "StatelessComponent", "", "", "new Savings().N.ToString()", inALibrary);
            data.Add("an attribute", "StatelessComponent", "", "", "new MarkAttribute().Of", inALibrary);
            data.Add("a type test", "StatelessComponent", "", "    private static bool Is(object o) => o is Ledger;", "Is(\"o\") ? \"y\" : \"n\"", inALibrary);
            data.Add("an as", "StatelessComponent", "", "    private static bool As(object o) => o as Ledger is null;", "As(\"o\") ? \"y\" : \"n\"", inALibrary);
            data.Add("a struct's zero", "StatelessComponent", "", "", "default(Amount).V.ToString()", inALibrary);
            data.Add("a field of the struct", "StatefulComponent", "", "    private Amount _amount;", "\"plain\"", inALibrary);
            data.Add("a local of the type", "StatelessComponent", "",
                "    private static string Hold()\n    {\n        Ledger? held = null;\n        return held is null ? \"none\" : \"some\";\n    }", "Hold()", inALibrary);
            data.Add("a Server Action's answer", "StatefulComponent", "",
                "    [ServerAction]\n    public Task<Secret> Load() => Task.FromResult(new Secret(Vault.Key()));", "\"plain\"", inALibrary);
            data.Add("a Server Action's parameter", "StatelessComponent", "",
                "    [ServerAction]\n    public Task<string> Store(List<Secret> secrets) => Task.FromResult(secrets.Count.ToString());", "\"plain\"", inALibrary);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Named))]
    public void ClientCodeThatNamesAKeptOutType_IsRefusedOnceWhereThePageWritesIt(
        string what, string kind, string usings, string members, string shown, bool inALibrary)
    {
        using var solution = Of(inALibrary, kind, members, shown, usings);
        var built = solution.Build();

        built.Failed.Should().BeTrue($"{what} names a type nothing writes a module for");
        built.ErrorsIn("App").Should().ContainSingle($"{what} is one site:\n{built.Errors}")
            .Which.Should().StartWith(solution.FileOf("App", "Screens/Home.cs") + "(")
            .And.Contain("error EQ2010").And.Contain("never reaches the browser");
        built.Modules.Should().NotContain(["Vault", "Safe", "Book", "Ledger", "Amount", "Seal", "Secret", "Account", "Savings", "MarkAttribute"],
            "a type that never crosses has no module, whoever names it");
    }

    /// <summary>
    /// An instance member of a type the build writes no module for, read off a VALUE of it: no twin holds
    /// the member, and a value's position names no type (a component's field and parameter are annotated
    /// <c>any</c>, a cast is the value), so no other fence refuses it. <c>ledger.Describe()</c> over a
    /// parameter was written as <c>ledger.describe()</c>, a method nothing defines, in the app as in a
    /// referenced project, where the type-level fence had refused it before #823 (Copilot's review of
    /// #944). A member whose receiver was refused where its expression named the type
    /// (<c>new Ledger().Total</c>, <c>Ledger.Open().Total</c>) is told once, by the rows of
    /// <see cref="Named"/>.
    /// </summary>
    public static TheoryData<string, string, string, string, bool> ReadOffAValue()
    {
        var data = new TheoryData<string, string, string, string, bool>();
        foreach (var inALibrary in new[] { false, true })
        {
            data.Add("a method called through a parameter", "StatelessComponent",
                "    private static string Read(Ledger ledger) => ledger.Describe();", "Ledger.Describe", inALibrary);
            data.Add("a property read through a parameter", "StatefulComponent",
                "    private static string Read(Ledger ledger) => ledger.Total.ToString();", "Ledger.Total", inALibrary);
            data.Add("a method group through a parameter", "StatelessComponent",
                "    private static Func<string> Read(Ledger ledger) => ledger.Describe;", "Ledger.Describe", inALibrary);
            data.Add("a call through a field and ?., block-bodied", "StatefulComponent",
                "    private Ledger? _ledger;\n\n    private string Read()\n    {\n        var text = _ledger?.Describe();\n        return text ?? \"none\";\n    }",
                "Ledger.Describe", inALibrary);
            data.Add("a read through a cast", "StatelessComponent",
                "    private static int Read(object o) => ((Ledger)o).Total;", "Ledger.Total", inALibrary);
            data.Add("a record's member through a parameter", "StatelessComponent",
                "    private static string Read(Secret secret) => secret.V;", "Secret.V", inALibrary);
            data.Add("a struct's field through a parameter", "StatelessComponent",
                "    private static int Read(Amount amount) => amount.V;", "Amount.V", inALibrary);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(ReadOffAValue))]
    public void AnInstanceMemberOfAKeptOutType_ReadOffAValue_IsRefusedOnceWhereThePageReadsIt(
        string what, string kind, string members, string member, bool inALibrary)
    {
        using var solution = Of(inALibrary, kind, members, "\"plain\"");
        var built = solution.Build();

        built.Failed.Should().BeTrue($"{what} names a member no twin holds");
        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().ContainSingle($"{what} is one site:\n{built.Errors}")
            .Which.Should().StartWith(solution.FileOf("App", "Screens/Home.cs") + "(")
            .And.Contain("error EQ2010").And.Contain("never reaches the browser")
            .And.Contain($"'{(inALibrary ? "Common" : "App.Model")}.{member}'");
    }

    /// <summary>A type that crosses and hands out a value of a kept-out struct, written into the
    /// project that holds the server types.</summary>
    private static string WithShop(Solution solution, bool inALibrary)
    {
        if (inALibrary)
        {
            solution.Write("Common", "Shop.cs", ShopType.Replace("NS", "Common"));
            return solution.FileOf("Common", "Shop.cs");
        }
        solution.Write("App", "Model/Shop.cs", ShopType.Replace("NS", "App.Model"));
        return solution.FileOf("App", "Model/Shop.cs");
    }

    /// <summary>A kept-out type named only as a type argument of a base list, a component's or a
    /// class's, is written as nothing: a component's twin implements no interface and extends its base
    /// component without the argument, and a class's twin extends its base without it. So the header is free, as every other
    /// position the module writes as nothing is. The client-boundary spec listed the base list among the
    /// refused sites after #944, and the build never refused it; this pins what it does.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AKeptOutTypeArgumentOfABaseList_IsWrittenAsNothing(bool inALibrary)
    {
        using var component = Of(inALibrary, "StatelessComponent, IMark<Ledger>", "", "\"plain\"");
        component.Write("App", "Screens/IMark.cs", "namespace App.Screens;\n\npublic interface IMark<T>\n{\n}\n");
        var builtComponent = component.Build();

        builtComponent.Failed.Should().BeFalse($"a component's interfaces never reach its twin:\n{builtComponent.Errors}");
        builtComponent.Module("Home").Should().NotMatchRegex(@"(?<![\w$'])Ledger(?![\w$'])");

        using var page = Of(inALibrary, "Shell<Ledger>", "", "\"plain\"");
        page.Write("App", "Screens/Shell.cs",
            "using eQuantic.UI.Primitives;\n\nnamespace App.Screens;\n\npublic abstract class Shell<T> : StatelessComponent\n{\n}\n");
        var builtPage = page.Build();

        builtPage.Failed.Should().BeFalse($"a component's twin extends its base component without the argument:\n{builtPage.Errors}");
        builtPage.Module("Home").Should().Contain("extends Shell").And.NotMatchRegex(@"(?<![\w$'])Ledger(?![\w$'])");

        var space = inALibrary ? "Common" : "App.Model";
        using var holder = Of(inALibrary, "StatelessComponent", "", "new LedgerHolder().N.ToString()");
        holder.Write("App", "Screens/Holder.cs", "namespace App.Screens;\n\npublic class Holder<T>\n{\n    public int N => 1;\n}\n");
        holder.Write("App", "Screens/LedgerHolder.cs",
            $"using {space};\n\nnamespace App.Screens;\n\npublic sealed class LedgerHolder : Holder<Ledger>\n{{\n}}\n");
        var builtHolder = holder.Build();

        builtHolder.Failed.Should().BeFalse($"a class's twin extends its base without the type argument:\n{builtHolder.Errors}");
        builtHolder.Module("LedgerHolder").Should().Contain("extends Holder")
            .And.NotMatchRegex(@"(?<![\w$'])Ledger(?![\w$'])");
    }

    /// <summary>An operator of a kept-out struct, on a value a type that crosses hands out, names the
    /// struct where the page writes it. In the app it built, and the page called <c>Amount.opAdd</c> on
    /// a class nothing wrote; from a referenced project it was told twice, at the operator and at the
    /// member read off its answer.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnOperatorOfAKeptOutStruct_IsRefusedWhereThePageWritesIt(bool inALibrary)
    {
        using var solution = Of(inALibrary, "StatelessComponent", "", "(Shop.Price() + Shop.Price()).V.ToString()");
        WithShop(solution, inALibrary);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line.StartsWith(solution.FileOf("App", "Screens/Home.cs") + "("))
            .Should().ContainSingle(built.Errors).Which.Should().Contain("error EQ2010").And.Contain("'" + (inALibrary ? "Common" : "App.Model") + ".Amount'");
    }

    /// <summary>A compound through a kept-out struct's operator is told once, at the compound: the
    /// compound asked the operator's lowering twice, once to learn whether a twin carries it and once for
    /// the call it writes (#948's review).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACompoundThroughAKeptOutStructsOperator_IsToldOnce(bool inALibrary)
    {
        using var solution = Of(inALibrary, "StatelessComponent",
            "    private static string Touch()\n    {\n        var total = Shop.Price();\n        total += Shop.Price();\n        return \"touched\";\n    }",
            "Touch()");
        WithShop(solution, inALibrary);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line.StartsWith(solution.FileOf("App", "Screens/Home.cs") + "("))
            .Should().ContainSingle(built.Errors)
            .Which.Should().Contain("error EQ2010").And.Contain("'" + (inALibrary ? "Common" : "App.Model") + ".Amount'");
    }

    /// <summary>The zero of a kept-out struct has no twin to build it, so the type that crosses and
    /// writes one is refused where it does: <c>Shop.Price()</c> answered undefined where C# answers a
    /// zeroed <c>Amount</c>. The page only calls it, so the zero is the one site; a page that reads a
    /// member off the value is a site of its own (<see cref="AMemberReadOffTheKeptOutValueAMethodAnswers_IsToldAtThePage"/>).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AZeroOfAKeptOutStruct_IsRefusedWhereTheTypeThatCrossesWritesIt(bool inALibrary)
    {
        using var solution = Of(inALibrary, "StatelessComponent",
            "    private static string Touch()\n    {\n        Shop.Price();\n        return \"touched\";\n    }", "Touch()");
        var shop = WithShop(solution, inALibrary);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().ContainSingle(built.Errors)
            .Which.Should().StartWith(shop + "(").And.Contain("error EQ2010");
    }

    /// <summary>A member read off the value a method of a type that crosses answers is a member no twin
    /// holds, whatever the method answers: <c>Shop.Price().V</c> threw in the browser, and is told where
    /// the page reads it, once.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AMemberReadOffTheKeptOutValueAMethodAnswers_IsToldAtThePage(bool inALibrary)
    {
        using var solution = Of(inALibrary, "StatelessComponent", "", "Shop.Price().V.ToString()");
        WithShop(solution, inALibrary);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line.StartsWith(solution.FileOf("App", "Screens/Home.cs") + "("))
            .Should().ContainSingle(built.Errors)
            .Which.Should().Contain("error EQ2010").And.Contain($"'{(inALibrary ? "Common" : "App.Model")}.Amount.V'");
    }

    /// <summary>A position the module writes as nothing names no twin, so it is free: a component's
    /// field and parameter are annotated <c>any</c>, a cast is the value, a list of the type holds
    /// references, its zero is null, and <c>nameof</c> is text.</summary>
    public static TheoryData<string, string, string, bool> Unnamed()
    {
        var data = new TheoryData<string, string, string, bool>();
        foreach (var inALibrary in new[] { false, true })
        {
            data.Add("a field", "    private Ledger? _ledger;", "_ledger is null ? \"none\" : \"some\"", inALibrary);
            data.Add("a parameter", "    private static string Of(Ledger? ledger) => ledger is null ? \"none\" : \"some\";", "Of(null)", inALibrary);
            data.Add("a list and its default", "    private readonly List<Ledger> _all = new();", "_all.FirstOrDefault() is null ? \"none\" : \"some\"", inALibrary);
            // A runtime collection's factory carries its type arguments (#1866), and a kept-out one is `any` there.
            data.Add("a queue and a dictionary of it", "    private readonly Queue<Ledger> _waiting = new();\n    private readonly Dictionary<string, Ledger> _byName = new();", "(_waiting.Count + _byName.Count).ToString()", inALibrary);
            data.Add("a Server Action's dictionary parameter", "    [ServerAction]\n    public Task<int> Save(Dictionary<string, Ledger> map) => Task.FromResult(map.Count);", "\"plain\"", inALibrary);
            data.Add("a cast", "    private static object Cast(object o) => (Ledger)o;", "Cast(\"o\").ToString() ?? \"\"", inALibrary);
            data.Add("a nameof", "", "nameof(Ledger) + nameof(Ledger.Total)", inALibrary);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Unnamed))]
    public void APositionTheModuleWritesAsNothing_IsFree(string what, string members, string shown, bool inALibrary)
    {
        using var solution = Of(inALibrary, "StatefulComponent", members, $"({shown}) + new App.Model.Badge(\"b\").Cast(\"x\")");
        solution.Write("App", "Model/Badge.cs",
            $"using {(inALibrary ? "Common" : "App.Model")};\n\nnamespace App.Model;\n\npublic sealed record Badge(string Label)\n{{\n    public object Cast(object x) => (Ledger)x;\n    public string Kind => \"Ledger\" + nameof(Ledger) + nameof(Vault.Key) + Label;\n}}\n");
        var built = solution.Build();

        built.Failed.Should().BeFalse($"{what} names no twin:\n{built.Errors}");
        built.Module("Home").Should().NotMatchRegex(@"(?<![\w$'])Ledger(?![\w$'])", $"{what} is written as nothing of Ledger's");
        built.Module("Badge").Should().Contain("'Ledger'").And.NotContain("import { Ledger }");
    }

    /// <summary>Code that never crosses names the type freely: a Server Action's body, a
    /// <c>[ServerOnly]</c> member of a page and of a class that crosses, and another
    /// <c>[ServerOnly]</c> class.</summary>
    [Theory]
    [InlineData("a Server Action's body", "    [ServerAction]\n    public Task<string> Load() => Task.FromResult(Vault.Key() + new Ledger().Total + \"x\".Sealed());", "", false)]
    [InlineData("a Server Action's body", "    [ServerAction]\n    public Task<string> Load() => Task.FromResult(Vault.Key() + new Ledger().Total + \"x\".Sealed());", "", true)]
    [InlineData("a [ServerOnly] member", "    [ServerOnly]\n    public string Warm()\n    {\n        var ledger = new Ledger();\n        return Vault.Key() + ledger.Total + default(Amount).V;\n    }", "", false)]
    [InlineData("a [ServerOnly] member", "    [ServerOnly]\n    public string Warm()\n    {\n        var ledger = new Ledger();\n        return Vault.Key() + ledger.Total + default(Amount).V;\n    }", "", true)]
    [InlineData("a [ServerOnly] member of a class that crosses", "", "public sealed class Keys\n{\n    public int Size => 1;\n\n    [ServerOnly]\n    public string All() => Vault.Key() + new Ledger().Total;\n}\n", false)]
    [InlineData("another [ServerOnly] class", "", "[ServerOnly]\npublic static class Keys\n{\n    public static string All() => Vault.Key() + new Ledger().Total;\n}\n", false)]
    public void ServerCodeNamesAKeptOutTypeFreely(string what, string members, string otherType, bool inALibrary)
    {
        using var solution = Of(inALibrary, "StatefulComponent", members, "\"plain\"");
        if (otherType.Length > 0)
            solution.Write("App", "Model/Keys.cs", "using eQuantic.UI.Primitives;\n\nnamespace App.Model;\n\n" + otherType);
        var built = solution.Build();

        built.Failed.Should().BeFalse($"{what} never crosses:\n{built.Errors}");
        foreach (var module in built.Modules)
            built.Module(module).Should().NotMatchRegex(@"(?<![\w$'])(Vault|Ledger)(?![\w$'])", $"{what} is in no module, {module}'s included");
    }

    /// <summary>A constant is its value wherever C# reads it, so one of a kept-out type names no twin, through its class or
    /// bare under a <c>using static</c>: in a page's Build and in an action's default, which its stub holds (#3015).</summary>
    public static TheoryData<string, string, string, string, bool> Constants()
    {
        var data = new TheoryData<string, string, string, string, bool>();
        foreach (var inALibrary in new[] { false, true })
        {
            foreach (var (spelling, usings) in new[] { ("Vault.Most", ""), ("NS.Vault.Most", ""), ("Most", "using static NS.Vault;") })
            {
                data.Add($"{spelling} in a page", usings, "", $"{spelling}.ToString()", inALibrary);
                data.Add($"{spelling} in an action's default", usings,
                    $"    [ServerAction]\n    public Task<int> Load(int most = {spelling}) => Task.FromResult(most);", "\"plain\"", inALibrary);
            }
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Constants))]
    public void AConstantOfAKeptOutType_IsItsValue(string what, string usings, string members, string shown, bool inALibrary)
    {
        using var solution = Of(inALibrary, "StatefulComponent", members, shown, usings);
        var built = solution.Build();

        built.Failed.Should().BeFalse($"{what} is its value:\n{built.Errors}");
        built.Module("Home").Should().Contain("50").And.NotContain("Vault").And.NotContain(".most");
    }

    /// <summary>What reads the constant and is no component: a class, a record, a struct, and a static class with and without
    /// a state of its own.</summary>
    public static TheoryData<string, string, string, bool, bool> Readers()
    {
        var data = new TheoryData<string, string, string, bool, bool>();
        foreach (var (inALibrary, besideIt) in new[] { (false, true), (true, false), (true, true) })
        {
            data.Add("a class", "public sealed class Shelf { public int Size() => Vault.Most; }", "new Shelf().Size()", inALibrary, besideIt);
            data.Add("a class, in what it holds and takes", "public sealed class Shelf { public int Room = NS.Vault.Most; public int Size(int most = Vault.Most) => most; }",
                "new Shelf().Size()", inALibrary, besideIt);
            data.Add("a class, in a case", "public sealed class Shelf { public int Size(int n) => n switch { Vault.Most => 1, _ => 2 }; }", "new Shelf().Size(3)", inALibrary, besideIt);
            data.Add("a record", "public sealed record Shelf(int N) { public int Size() => Vault.Most; }", "new Shelf(1).Size()", inALibrary, besideIt);
            data.Add("a struct", "public struct Shelf { public int N; public int Size() => Vault.Most; }", "new Shelf().Size()", inALibrary, besideIt);
            data.Add("a static class", "public static class Shelf { public static int Size() => Vault.Most; }", "Shelf.Size()", inALibrary, besideIt);
            data.Add("a static class with a state", "public static class Shelf { private static int _n = Vault.Most; public static int Size() => _n; }", "Shelf.Size()", inALibrary, besideIt);
        }
        return data;
    }

    /// <summary>The same outside a component, in the app and in the project that declares it: the module of a class named
    /// nothing kept out, and was refused for the name its syntax holds (#3026).</summary>
    [Theory]
    [MemberData(nameof(Readers))]
    public void AConstantOfAKeptOutType_IsItsValue_OutsideAComponent(string what, string reader, string shown, bool inALibrary, bool besideIt)
    {
        var space = inALibrary ? "Common" : "App.Model";
        var (project, home) = inALibrary && besideIt ? ("Common", "Common") : ("App", "App.Model");
        using var solution = Of(inALibrary, "StatelessComponent", "", shown + ".ToString()", home == space ? "" : $"using {home};");
        solution.Write(project, "Model/Shelf.cs", $"using {space};\n\nnamespace {home};\n\n{reader.Replace("NS", space)}\n");
        var built = solution.Build();

        built.Failed.Should().BeFalse($"{what} reads a value:\n{built.Errors}");
        var written = built.Modules.Single(module => module.StartsWith("Shelf", StringComparison.Ordinal));
        built.Module(written).Should().Contain("50").And.NotContain("Vault").And.NotContain(".most");
    }

    /// <summary>What a class or a function names in an annotation alone, which no fence sees and its module's import net does.</summary>
    [Theory]
    [InlineData("public static class Shelf { public static int Size(Ledger? held) => 1; }", "Shelf.Size(null)")]
    [InlineData("public static class Shelf { public static int Size(Ledger? held) { Ledger? other = held; return other is null ? 1 : 2; } }", "Shelf.Size(null)")]
    [InlineData("public static class Shelf { private static int _n = 1; public static int Size(Ledger? held) => _n; }", "Shelf.Size(null)")]
    [InlineData("public sealed class Shelf { public int Size(Ledger? held) => 1; }", "new Shelf().Size(null)")]
    [InlineData("public sealed class Shelf { public Ledger? Held = null; }", "(new Shelf().Held is null)")]
    public void AKeptOutTypeNamedInAnAnnotationAlone_IsRefused_OutsideAComponent(string reader, string shown)
    {
        using var solution = Of(inALibrary: false, "StatelessComponent", "", shown + ".ToString()");
        solution.Write("App", "Model/Shelf.cs", $"namespace App.Model;\n\n{reader}\n");
        var built = solution.Build();

        built.Errors.Should().Contain("Shelf.cs(3").And.Contain("EQ2010").And.Contain("Ledger");
    }

    /// <summary>Server types the vocabulary writes a form of its own for, so the text of a module may never hold their name.</summary>
    private const string SilentTypes =
        """
        using System.Collections;
        using eQuantic.UI.Primitives;

        namespace App.Model;

        [ServerOnly] public class Coded(int code) : Exception("code " + code) { public int Code => code; }
        [ServerOnly] public class Vaults { public class Lost(string message) : Exception(message) { } }
        [ServerOnly] public class Ledgers : List<int> { }
        [ServerOnly] public class Bag : IEnumerable<int>
        {
            public int this[int i] { get => i; set { } }
            public int Count => 3;
            public void Add(int n) { }
            public IEnumerator<int> GetEnumerator() { yield return 1; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        [ServerOnly] public sealed record Pair(string V, int N = 1);
        [ServerOnly] public class Note { public override string ToString() => "server"; }
        """;

    /// <summary>
    /// What builds, tests or reads a value of a kept-out type where the text of a module does not say its name: refused where
    /// it is written, once, in whatever holds it. A class and a static class were refused by the net over their module's
    /// imports alone, which read the names of the syntax, and a page, a record and a struct built (#3026).
    /// </summary>
    [Theory]
    [InlineData("an exception thrown", "throw new Coded(42);")]
    [InlineData("a nested exception thrown", "throw new Vaults.Lost(\"x\");")]
    [InlineData("an exception made of its target's type", "Coded t = new(1); return 1;")]
    [InlineData("a typed catch", "try { return 1; } catch (Coded) { return 2; }")]
    [InlineData("a catch of a nested one", "try { return 1; } catch (Vaults.Lost) { return 2; }")]
    [InlineData("a type test", "return o is Coded ? 1 : 0;")]
    [InlineData("a type test that declares", "return o is Coded t ? 1 : 0;")]
    [InlineData("an as", "return o as Coded is null ? 1 : 0;")]
    [InlineData("an arm of a switch", "return o switch { Coded => 1, _ => 2 };")]
    [InlineData("a filter by type", "return new List<object>().OfType<Coded>().Count();")]
    [InlineData("a collection expression", "Ledgers l = [1, 2]; return l.Count;")]
    [InlineData("a collection expression over its own Add", "Bag b = [1, 2]; return 1;")]
    [InlineData("an indexer read", "return ((Bag)o)[0];")]
    [InlineData("an indexer read behind ?.", "return ((Bag?)o)?[0] ?? 1;")]
    [InlineData("an indexer written", "((Bag)o)[0] = 3; return 1;")]
    [InlineData("an indexer added to", "((Bag)o)[0] += 3; return 1;")]
    [InlineData("an indexer stepped", "((Bag)o)[1]++; return 1;")]
    [InlineData("a list pattern", "return ((Bag)o) is [1, ..] ? 1 : 2;")]
    [InlineData("a with", "var s = (Pair)o; return s with { V = \"y\" } is null ? 1 : 2;")]
    [InlineData("a with over one it makes", "return ((new Pair(\"a\")) with { V = \"y\" }) is null ? 1 : 2;")]
    [InlineData("an indexer read off one it makes", "return new Bag()[0];")]
    [InlineData("a type compared with an exception's", "return o is Exception e && e.GetType() == typeof(Coded) ? 1 : 2;")]
    [InlineData("a deconstruction", "var (v, n) = (Pair)o; return n;")]
    [InlineData("a positional pattern", "return (Pair)o is (\"a\", 5) ? 1 : 2;")]
    [InlineData("the text of an interpolation", "return $\"{(Note)o}\".Length;")]
    [InlineData("the text of a concatenation", "return ((Note)o + \"a\").Length;")]
    [InlineData("a ToString", "return ((Note)o).ToString().Length;")]
    public void AKeptOutTypeItsModuleNeverNames_IsRefusedOnce_WhateverHoldsTheCode(string what, string body)
    {
        string Holding(string declared) => $"namespace App.Model;\n\n{declared.Replace("BODY", body)}\n";
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Server.cs", SilentTypes),
            ("Model/InClass.cs", Holding("public sealed class InClass { public int Size(object o) { BODY } }")),
            ("Model/InRecord.cs", Holding("public sealed record InRecord(int Z) { public int Size(object o) { BODY } }")),
            ("Model/InStruct.cs", Holding("public struct InStruct { public int Z; public int Size(object o) { BODY } }")),
            ("Model/InStatic.cs", Holding("public static class InStatic { public static int Size(object o) { BODY } }")),
            ("Screens/Home.cs", Page("StatelessComponent", $"    private static int Size(object o) {{ {body} }}",
                "(Size(1) + new InClass().Size(1) + new InRecord(1).Size(1) + new InStruct().Size(1) + InStatic.Size(1)).ToString()", "using App.Model;\n")),
        ]);
        var built = solution.Build();

        var errors = built.Errors.Split('\n').Where(line => line.Contains("error EQ")).ToList();
        errors.Should().OnlyContain(line => line.Contains("error EQ2010") && line.Contains("never reaches the browser"), what);
        foreach (var file in new[] { "InClass", "InRecord", "InStruct", "InStatic", "Home" })
            errors.Where(line => line.Contains($"{file}.cs(")).Should().ContainSingle($"{what} is one site of {file}:\n{built.Errors}");
    }

    /// <summary>Two uses of one line are two refusals: what an indexer is read off is asked apart from its key.</summary>
    [Fact]
    public void AnIndexerAndItsKey_AreRefusedApart()
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Server.cs", SilentTypes),
            ("Screens/Home.cs", Page("StatelessComponent", "    private static int Size(Bag b, object o) => b[((Coded)o).Code];", "\"\"", "using App.Model;\n")),
        ]);

        var errors = solution.Build().Errors.Split('\n').Where(line => line.Contains("Home.cs(8,") && line.Contains("error EQ")).ToList();
        errors.Should().HaveCount(2).And.OnlyContain(line => line.Contains("error EQ2010"));
        errors.Should().ContainSingle(line => line.Contains("App.Model.Bag")).And.ContainSingle(line => line.Contains("App.Model.Coded"));
    }

    /// <summary>A member an interface that stays on the server only declares is the one the type that crosses writes, and is
    /// read through whatever crosses: the fence asks what the code reads the member off, and not who declared it.</summary>
    [Theory]
    [InlineData("a call", "return ((IOpen)o).Go();")]
    [InlineData("a call behind ?.", "return ((IOpen?)o)?.Go() ?? 1;")]
    [InlineData("a call through a type parameter's constraint", "return Of((IOpen)o); int Of<X>(X x) where X : IOpen => x.Go();")]
    [InlineData("a property", "return ((IOpen)o).Count;")]
    [InlineData("an indexer", "return ((IOpen)o)[0];")]
    [InlineData("an indexer written", "((IOpen)o)[0] = 3; return 1;")]
    [InlineData("a deconstruction", "var (a, b) = (IOpen)o; return a + b;")]
    [InlineData("a positional pattern", "return (IOpen)o is (1, 2) ? 1 : 2;")]
    [InlineData("a list pattern", "return (IOpen)o is [1, ..] ? 1 : 2;")]
    public void WhatACrossingTypeWritesOfAKeptOutInterface_IsItsOwn(string what, string body)
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Server.cs", """
                using eQuantic.UI.Primitives;

                namespace App.Model;

                [ServerOnly]
                public class Vault
                {
                    public interface IShut { int Count { get; } int this[int i] { get; set; } int Go(); void Deconstruct(out int a, out int b); }
                }
                public interface IOpen : Vault.IShut { }
                public sealed class Open : IOpen
                {
                    public int Count => 1;
                    public int this[int i] { get => i; set { } }
                    public int Go() => 2;
                    public void Deconstruct(out int a, out int b) { a = 1; b = 2; }
                }
                """),
            ("Screens/Home.cs", Page("StatelessComponent", $"    private static int Size(object o) {{ {body} }}", "Size(new Open()).ToString()", "using App.Model;\n")),
        ]);

        var built = solution.Build();

        built.Failed.Should().BeFalse($"{what} is the class's own:\n{built.Errors}");
    }

    /// <summary>A type parameter constrained to a class that stays holds a value of that class, whatever else it takes.</summary>
    [Fact]
    public void AMemberReadThroughAParameterOfAClassThatStays_IsRefused()
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Server.cs", """
                using eQuantic.UI.Primitives;

                namespace App.Model;

                public interface IOpen { int Other(); }
                [ServerOnly] public class Vault { public int Go() => 1; }
                """),
            ("Screens/Home.cs", Page("StatelessComponent", "    private static int Of<X>(X x) where X : Vault, IOpen => x.Go();", "\"x\"", "using App.Model;\n")),
        ]);

        solution.Build().Errors.Should().Contain("'App.Model.Vault.Go' never reaches the browser");
    }

    /// <summary>A record over one that stays is refused where it is declared, and what the code takes apart of it is read off a
    /// type that crosses, whose declaration said it.</summary>
    [Theory]
    [InlineData("var (a, b) = new Own(); return a + b;")]
    [InlineData("return o is Own(1, 2) ? 1 : 2;")]
    public void ARecordOverOneThatStays_IsRefusedAtItsDeclarationAlone(string body)
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Server.cs", """
                using eQuantic.UI.Primitives;

                namespace App.Model;

                [ServerOnly] public class Vault { public record Two(int A, int B); }
                public sealed record Own() : Vault.Two(1, 2);
                """),
            ("Screens/Home.cs", Page("StatelessComponent", $"    private static int Size(object o) {{ {body} }}", "Size(new Own()).ToString()", "using App.Model;\n")),
        ]);

        var built = solution.Build();

        built.Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle(built.Errors)
            .Which.Should().Contain("Server.cs(6,").And.Contain("EQ2010").And.Contain("Vault.Two");
    }

    /// <summary>An annotation names a type by its own name, whatever the file calls it, and is refused by it.</summary>
    [Theory]
    [InlineData("public sealed class Shelf { public int Size(L? held) => 1; }", "new Shelf().Size(null)")]
    [InlineData("public static class Shelf { public static int Size(L? held) => 1; }", "Shelf.Size(null)")]
    [InlineData("public sealed class Shelf(L? held) { public int Size() => held is null ? 1 : 2; }", "new Shelf(null).Size()")]
    public void AKeptOutTypeNamedThroughAnAlias_IsRefused(string reader, string shown)
    {
        using var solution = Of(inALibrary: false, "StatelessComponent", "", shown + ".ToString()");
        solution.Write("App", "Model/Shelf.cs", $"using L = App.Model.Ledger;\n\nnamespace App.Model;\n\n{reader}\n");
        var built = solution.Build();

        built.Errors.Should().Contain("Shelf.cs(").And.Contain("EQ2010").And.Contain("Ledger");
    }

    /// <summary>A component crosses whatever it is marked, as <c>[ServerOnly]</c>'s own doc says: the
    /// parser writes its module, so a page that places it names a twin that exists.</summary>
    [Fact]
    public void AComponentMarkedServerOnly_StillCrossesAndIsPlaced()
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Screens/Badge.cs", "using eQuantic.UI.Primitives;\n\nnamespace App.Screens;\n\n[ServerOnly]\npublic sealed class Badge : StatelessComponent\n{\n    public override VisualNode Build(ComponentContext context) =>\n        Text(\"b\", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);\n}\n"),
            ("Screens/Home.cs", "using eQuantic.UI.Primitives;\n\nnamespace App.Screens;\n\npublic sealed class Home : StatelessComponent\n{\n    public override VisualNode Build(ComponentContext context) => new Badge();\n}\n"),
        ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Badge").Should().Contain("export class Badge");
        built.SiblingImportsOf("Home").Should().Contain("Badge");
    }
}
