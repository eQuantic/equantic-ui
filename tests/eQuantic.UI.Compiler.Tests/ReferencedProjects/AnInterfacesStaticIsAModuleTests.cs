using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// The statics an interface declares are a module, as a static class's are (#2655), whatever reaches them (a page, a
/// class, a record, a static class's function) and whether the interface is the app's or a referenced project's. The
/// interface erases, and <c>IShape.Of(2)</c> was a call of a name nothing defined, under a build with no error.
/// </summary>
public sealed class AnInterfacesStaticIsAModuleTests
{
    private const string Faces =
        """
        namespace NS;

        public interface IShape
        {
            const int Max = 7;
            static int Seen = 3;
            static string Title { get; set; } = "shape";
            static string Of(int n) => "shape" + n;
            string Name { get; }
        }

        public interface ISquare : IShape { }

        public interface IBox<T>
        {
            static int Seen = 1;
            static string Of(int n) => "box" + n;
        }

        public sealed class Rack
        {
            public interface ISlot { static string Of(int n) => "slot" + n; }
        }

        public sealed class Crate<T>
        {
            public interface ILid { static string Of(int n) => "lid" + n; }
        }
        """;

    /// <summary>One module of each kind that names the interface, <c>READ</c> standing for the read.</summary>
    private static readonly (string Module, string File, string Source)[] Readers =
    [
        ("Home", "Screens/Home.cs",
            """
            public sealed class Home : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) =>
                    Text(READ + new Holder().Read() + new Note(1).Read() + Reader.Read(),
                        TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
            }
            """),
        ("Holder", "Screens/Holder.cs", "public sealed class Holder\n{\n    public string Read() => \"\" + READ;\n}\n"),
        ("Note", "Screens/Note.cs", "public sealed record Note(int N)\n{\n    public string Read() => N + \"\" + READ;\n}\n"),
        ("Reader$read", "Screens/Reader.cs", "public static class Reader\n{\n    public static string Read() => \"\" + READ;\n}\n"),
    ];

    private static Solution Of(bool inALibrary, string usings, string read)
    {
        var space = inALibrary ? "Common" : "App.Model";
        var readers = Readers.Select(reader => (reader.File,
            $"using eQuantic.UI.Primitives;\nusing {space};\n{usings.Replace("NS", space)}\n\nnamespace App.Screens;\n\n"
            + reader.Source.Replace("READ", read.Replace("NS", space))));
        var faces = Faces.Replace("NS", space);
        var solution = new Solution();
        return inALibrary
            ? solution
                .Library("Common", files: [("Faces.cs", faces)])
                .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [.. readers])
            : solution.App("App", globalUsings: SharedLibrary.Factories, files: [("Model/Faces.cs", faces), .. readers]);
    }

    public static TheoryData<string, string, string, string, bool> Reached()
    {
        var data = new TheoryData<string, string, string, string, bool>();
        foreach (var inALibrary in new[] { false, true })
        {
            data.Add("", "IShape.Of(2)", "IShape", "IShape.of(2)", inALibrary);
            data.Add("", "IShape.Seen", "IShape", "IShape.seen", inALibrary);
            data.Add("", "NS.IShape.Title", "IShape", "IShape.title", inALibrary);
            data.Add("using Face = NS.IShape;", "Face.Of(2)", "IShape", "IShape.of(2)", inALibrary);
            data.Add("using static NS.IShape;", "Of(2)", "IShape", "IShape.of(2)", inALibrary);
            data.Add("using static NS.IShape;", "Max", "IShape", "IShape.max", inALibrary);
            data.Add("", "ISquare.Of(2)", "IShape", "IShape.of(2)", inALibrary);
            data.Add("", "IBox<int>.Of(2)", "IBox$1", "$eq.statics(IBox$1, 'int').of(2)", inALibrary);
            data.Add("", "Crate<int>.ILid.Of(2)", "Crate$1$ILid", "$eq.statics(Crate$1$ILid, 'int').of(2)", inALibrary);
            data.Add("", "Rack.ISlot.Of(2)", "Rack$ISlot", "Rack$ISlot.of(2)", inALibrary);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Reached))]
    public void AModuleThatReachesAnInterfacesStatic_ImportsTheInterface(
        string usings, string read, string module, string written, bool inALibrary)
    {
        using var solution = Of(inALibrary, usings, read);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().Contain(module, "the module they import is written");
        foreach (var (reader, _, _) in Readers)
        {
            built.Module(reader).Should().Contain(written, $"{read} in {reader}");
            built.SiblingImportsOf(reader).Should().Contain(module, $"{read} in {reader}");
        }
    }

    /// <summary>The module holds the statics alone: what only an instance member names is no part of it, so a type of
    /// the host's there is no refusal, and two overloads there are no clash.</summary>
    [Fact]
    public void TheModule_HoldsTheStaticsAlone()
    {
        using var solution = Page("""
            public interface IStore
            {
                static string Of(int n) => "store" + n;
                System.IO.FileStream Open(string path);
                System.IO.FileStream Open(int slot);
                string Kind() => "kind";
                static abstract int Zero { get; }
                static virtual int One => 1;
            }
            """, "IStore.Of(1)");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("IStore").Should().Contain("static of(").And.NotContain("open").And.NotContain("kind")
            .And.NotContain("zero").And.NotContain("one");
    }

    [Theory]
    [InlineData("public interface IStore { static string Of(int n) => \"n\"; static string Of(string s) => \"s\"; }", "IStore.Of(1)", "EQ1007")]
    [InlineData("public interface IStore { [ServerOnly] static string Of(int n) => \"n\"; static int Seen = 1; }", "IStore.Of(1)", "EQ2010")]
    [InlineData("public partial interface IStore { [ServerOnly] public static partial string Of(int n); public static partial string Of(int n) => \"n\"; static int Seen = 1; }", "IStore.Of(1)", "EQ2010")]
    [InlineData("public interface IStore<T> { static string Of(int n) => \"n\"; }\npublic static class Any { public static string Go<T>(T v) => IStore<T>.Of(1); }", "Any.Go(1)", "EQ2018")]
    public void AStaticTheBrowserCannotHold_IsRefused(string model, string read, string code)
    {
        using var solution = Page(model, read);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain(code);
    }

    /// <summary>A static each type has of its own, <c>static abstract</c> or <c>static virtual</c>, is reached through a type
    /// parameter alone, and nothing the browser carries says whose it is: refused where it is reached, a member and an
    /// operator alike, in the interface's own statics and in any generic code. <c>T.zero</c> and <c>this.opAdd(a, a)</c>
    /// went out as written, and threw where they ran.</summary>
    [Theory]
    [InlineData("INum<Money>.Make().N", "static T Make() => T.Zero;", "")]
    [InlineData("INum<Money>.Make().N", "static T Make() => T.Of(3);", "")]
    [InlineData("INum<Money>.Make()", "static int Make() => T.One;", "")]
    [InlineData("INum<Money>.Twice(new Money(1)).N", "static T Twice(T a) => a + a;", "")]
    [InlineData("INum<Money>.Twice(new Money(1)).N", "static T Twice(T a) => -a;", "")]
    [InlineData("INum<Money>.Twice(new Money(1)).N", "static T Twice(T a) { a += a; return a; }", "")]
    [InlineData("INum<Money>.Twice(new Money(1))", "static int Twice(T a) => (int)a;", "")]
    [InlineData("Any.Go(new Money(1)).N", "", "public static T Go<T>(T a) where T : INum<T> => T.Zero;")]
    [InlineData("Any.Go(new Money(1)).N", "", "public static T Go<T>(T a) where T : INum<T> => a + a;")]
    [InlineData("Any.Go(new Money(1)).N", "", "public static T Go<T>(T a) where T : INum<T> { System.Func<int, T> of = T.Of; return of(1); }")]
    [InlineData("Any.Go(1)", "", "public static T Go<T>(T a) where T : System.Numerics.INumber<T> => T.Zero;")]
    [InlineData("Any.Go(1)", "", "public static T Go<T>(T a) where T : System.Numerics.INumber<T> => a + a;")]
    public void AStaticEachTypeHasOfItsOwn_IsRefusedThroughATypeParameter(string read, string own, string any)
    {
        using var solution = Page($$"""
            public interface INum<T> where T : INum<T>
            {
                static abstract T Zero { get; }
                static abstract T Of(int n);
                static virtual int One => 1;
                static abstract T operator +(T a, T b);
                static abstract T operator -(T a);
                static abstract explicit operator int(T a);
                static int Two => 2;
                {{own}}
            }
            public sealed record Money(int N) : INum<Money>
            {
                public static Money Zero => new(0);
                public static Money Of(int n) => new(n);
                public static Money operator +(Money a, Money b) => new(a.N + b.N);
                public static Money operator -(Money a) => new(-a.N);
                public static explicit operator int(Money a) => a.N;
            }
            public static class Any { {{any}} }
            """, "\"\" + " + read);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Split("error EQ").Should().HaveCount(2, "it is told once: " + built.Errors);
        built.Errors.Should().Contain("EQ2018").And.Contain("a static member reached through a type parameter");
    }

    /// <summary>What a type declares for itself is reached on the type, and generic code is handed the operation it computes with,
    /// since a number's operator through a type parameter is whichever type's the argument is (#3257).</summary>
    [Fact]
    public void WhatTheBrowserCanTell_IsNotRefused()
    {
        using var solution = Page("""
            public interface INum<T> where T : INum<T> { static abstract T Zero { get; } static int Two => 2; }
            public sealed record Money(int N) : INum<Money> { public static Money Zero => new(0); }
            public static class Any { public static T Go<T>(T a, System.Func<T, T, T> add) where T : System.Numerics.INumber<T> => add(a, a); }
            """, "\"\" + Money.Zero.N + INum<Money>.Two + Any.Go(2, (a, b) => a + b)");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
    }

    /// <summary>The code of a generic type reaches the statics of an interface it declares through its own type parameter,
    /// which no text names, as another generic interface's are (EQ2018).</summary>
    [Fact]
    public void AnInterfaceDeclaredInAGenericType_IsReachedThroughAClosedOne()
    {
        using var solution = Page("""
            public sealed class Crate<T>
            {
                public interface ILid { static int Count; static int Add() => ++Count; }
                public int Seal() => ILid.Add();
            }
            """, "\"\" + new Crate<int>().Seal()");
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain("EQ2018").And.Contain("'Crate<int>.ILid'");
    }

    /// <summary>Interfaces of one name and another arity are different interfaces, each with a module of its own, in one
    /// file or in two: the one a constraint names, which declares no static, and the one that declares some. One name for
    /// both failed the build with EQ1005, or left the second module out.</summary>
    [Theory]
    [InlineData(true, "bool Ok { get; }")]
    [InlineData(false, "bool Ok { get; }")]
    [InlineData(true, "bool Ok { get; } static string Of(int n) => \"none\" + n;")]
    [InlineData(false, "bool Ok { get; } static string Of(int n) => \"none\" + n;")]
    public void AnInterfaceAndItsGenericNamesake_AreTwoModules(bool inOneFile, string plain)
    {
        const string generic = "public interface IResult<T> : IResult { static string Of(T v) => \"one\" + v; }";
        var bare = $"public interface IResult {{ {plain} }}";
        const string Space = "namespace App.Model;\n\n";
        (string, string)[] model = inOneFile
            ? [("Model/Results.cs", $"{Space}{bare}\n{generic}\n")]
            : [("Model/A.cs", $"{Space}{bare}\n"), ("Model/B.cs", $"{Space}{generic}\n")];
        var home = """
            using App.Model;
            using eQuantic.UI.Primitives;

            namespace App.Screens;

            public sealed class Done : IResult { public bool Ok => true; }
            public sealed class Told<T>(T value) where T : IResult { public string Read() => value.Ok ? "ok" : "no"; }
            public sealed class Home : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) =>
                    Text(READ, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
            }
            """.Replace("READ", "new Told<Done>(new Done()).Read() + IResult<int>.Of(1)" + (plain.Contains("static") ? " + IResult.Of(2)" : ""));
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files: [.. model, ("Screens/Home.cs", home)]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Errors.Should().NotContain("EQ1006");
        built.Module("IResult$1").Should().Contain("export class IResult$1").And.Contain("static of(");
        built.SiblingImportsOf("Home").Should().Contain("IResult$1");
        if (plain.Contains("static")) built.Module("IResult").Should().Contain("static of(");
    }

    /// <summary>An interface declared inside a server-only class has no module, and its static is refused by whatever name
    /// reaches it: its own, or one of an interface that crosses and extends it, which built and wrote a name nothing
    /// imported.</summary>
    [Theory]
    [InlineData("Disk.IVault.Key()")]
    [InlineData("IStore.Key()")]
    [InlineData("IStore.Name")]
    [InlineData("App.Model.IStore.Key()")]
    [InlineData("Rack.ISlot.Key()")]
    [InlineData("IBox<int>.Key()")]
    [InlineData("new System.Func<int, string>(IStore.Of)(1)")]
    public void AStaticKeptOnTheServer_IsRefusedByEveryNameThatReachesIt(string read)
    {
        using var solution = Page("""
            [ServerOnly]
            public static class Disk
            {
                public interface IVault
                {
                    static string Name = "n";
                    static string Key() => "k";
                    static string Of(int n) => "k" + n;
                }
            }
            public interface IStore : Disk.IVault { static string Own() => "own"; }
            public sealed class Rack { public interface ISlot : Disk.IVault { } }
            public interface IBox<T> : Disk.IVault { static int Seen = 1; }
            """, read);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Split("EQ2010").Should().HaveCount(2, "it is told once: " + built.Errors);
        built.Errors.Should().Contain("Disk.IVault");
    }

    /// <summary>A type a module only mentions is no part of it: the statics of an interface a field, a parameter, a local
    /// or a base list names stay where they are, so one that opens a file is no refusal of the page that holds the value.</summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void AModuleThatOnlyMentionsTheInterface_DoesNotReachItsStatics(bool inALibrary, bool generic)
    {
        var (face, of) = generic ? ("IStore<T>", "IStore<int>") : ("IStore", "IStore");
        var model = "namespace Common;\n\npublic interface " + face
            + " { static string Load(string path) => System.IO.File.ReadAllText(path); static int Seen = 1; int Count { get; } }\n"
            + "public sealed class Shelf : " + of + " { public int Count => 2; }\n";
        var home = """
            using System;
            using System.Collections.Generic;
            using Common;
            using eQuantic.UI.Primitives;

            namespace App.Screens;

            public sealed class Home(IStore? given = null) : StatelessComponent
            {
                private readonly IStore _held = new Shelf();
                public int Counted => given?.Count ?? 0;
                private static int Of(IStore store) => store.Count;
                public override VisualNode Build(ComponentContext context)
                {
                    IStore local = _held;
                    List<IStore> all = [local];
                    Func<IStore, int> count = one => one.Count;
                    return Text("IStore" + Of(local) + count(all[0]) + (given ?? local).Count + new Holder(local).Read() + new Note(local).Read()
                        + Reader.Read(local) + State.Read(local), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                }
            }

            public sealed class Holder(IStore store) { private IStore _last = store; public IStore Last { get; set; } = store; public string Read() { IStore one = _last; return "IStore" + one.Count; } }
            public sealed record Note(IStore Store) { public IStore Again => Store; public string Read() => "IStore" + Again.Count; }
            public static class Reader { public static string Read(IStore store) { IStore one = store; return "IStore" + one.Count; } }
            public static class State { private static IStore? _last; public static int Read(IStore store) { _last = store; return _last.Count; } }
            """.Replace("IStore", of);
        using var solution = inALibrary
            ? new Solution().Library("Common", files: [("Store.cs", model)])
                .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", home)])
            : new Solution().App("App", globalUsings: SharedLibrary.Factories, files: [("Model/Store.cs", model), ("Screens/Home.cs", home)]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().Contain("Shelf").And.NotContain("IStore");
        foreach (var module in new[] { "Home", "Holder", "Note", "Reader$read", "State", "Shelf" })
            built.SiblingImportsOf(module).Should().NotContain("IStore", module);
    }

    /// <summary>What the interface takes from the ones it extends is no part of its module, so a default of theirs that
    /// shares a name with a member of its own is no clash.</summary>
    [Theory]
    [InlineData("public interface IShape { string Show() => \"a\"; }\npublic interface IStore : IShape { new string Show(); static string Of(int n) => \"s\" + n; }")]
    [InlineData("public interface IA { void Draw() { } }\npublic interface IB { void Draw() { } }\npublic interface IStore : IA, IB { static string Of(int n) => \"s\" + n; }")]
    [InlineData("public interface IA { int this[int i] => i; }\npublic interface IStore : IA, System.Collections.Generic.IEnumerable<int>, System.Collections.Generic.IEnumerable<string> { int IA.this[int i] => i + 1; static string Of(int n) => \"s\" + n; }")]
    [InlineData("public interface IShape { string Show(string path) => System.IO.File.ReadAllText(path); }\npublic interface IStore : IShape { static string Of(int n) => \"s\" + n; }")]
    public void WhatTheInterfaceInherits_IsNoPartOfItsModule(string model)
    {
        using var solution = Page(model, "IStore.Of(1)");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("IStore").Should().Contain("static of(").And.NotContain("show").And.NotContain("draw");
    }

    /// <summary>Statics divided over two files are said, as a partial class's members are: eqc writes a module per
    /// declaration, so the module holds one file's alone, and the build names the half it left out (EQ1006).</summary>
    [Fact]
    public void StaticsDividedOverTwoFiles_AreSaid()
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/A.cs", "namespace App.Model;\n\npublic partial interface IHalf { static string A() => \"A\"; }\n"),
            ("Model/B.cs", "namespace App.Model;\n\npublic partial interface IHalf { static string B() => \"B\"; }\n"),
            ("Screens/Home.cs", """
                using App.Model;
                using eQuantic.UI.Primitives;

                namespace App.Screens;

                public sealed class Home : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) =>
                        Text(IHalf.A() + IHalf.B(), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                }
                """),
        ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Errors.Should().Contain("warning EQ1006").And.Contain("App.Model.IHalf");
    }

    /// <summary>A static constructor in a file of its own starts the statics of the other file's half, so leaving it out is
    /// said too: the module holds one half, and <c>ICfg.X</c> answered 0 where .NET answers 5, the build having said nothing.</summary>
    [Fact]
    public void AStaticConstructorInAnotherFile_IsSaid()
    {
        using var solution = new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/A.cs", "namespace App.Model;\n\npublic partial interface ICfg { static int X; }\n"),
            ("Model/B.cs", "namespace App.Model;\n\npublic partial interface ICfg { static ICfg() { X = 5; } }\n"),
            ("Screens/Home.cs", """
                using App.Model;
                using eQuantic.UI.Primitives;

                namespace App.Screens;

                public sealed class Home : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) =>
                        Text("" + ICfg.X, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                }
                """),
        ]);
        var built = solution.Build();

        built.Errors.Should().Contain("warning EQ1006").And.Contain("App.Model.ICfg");
    }

    /// <summary>An interface no page reaches is server code, as a class is: nothing it does is refused.</summary>
    [Fact]
    public void AnInterfaceNoPageReaches_IsNoModule()
    {
        using var solution = Page("public interface IStore { static string Of(string path) => System.IO.File.ReadAllText(path); }", "\"a\"");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().NotContain("IStore");
    }

    private static Solution Page(string model, string read) =>
        new Solution().App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Model/Store.cs", $"using eQuantic.UI.Primitives;\n\nnamespace App.Model;\n\n{model}\n"),
            ("Screens/Home.cs", $$"""
                using App.Model;
                using eQuantic.UI.Primitives;

                namespace App.Screens;

                public sealed class Home : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) =>
                        Text({{read}}, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                }
                """),
        ]);
}
