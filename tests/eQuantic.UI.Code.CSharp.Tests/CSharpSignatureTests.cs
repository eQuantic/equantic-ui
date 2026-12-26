using FluentAssertions;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>What the service says of the call a caret is in: what it can call, which one applies and which argument is being
/// written.</summary>
public class CSharpSignatureTests
{
    private const string Shapes = """
        public class Circle
        {
            /// <summary>One of <paramref name="radius"/>.</summary>
            /// <param name="radius">How far it
            ///     reaches, never <see langword="null"/>.</param>
            public Circle(int radius) { }
            protected Circle() { }
            public Circle(int radius, string name) { }
            /// <summary>Its point at <paramref name="index"/>.</summary>
            public int this[int index] => index;
            public static Circle Of(params int[] radii) => new(1);
            public void Grow() { }
            public void Grow(int by) { }
            public void Grow(string by, bool twice = false) { }
            public (int Width, int By) Size(int By, int Width) => default;
        }
        public class Ring(int radius) : Circle(radius) { /// <inheritdoc/>
            public override string ToString() => ""; }
        """;

    private static Task<CodeSignatureHelp?> InAsync(string marked)
    {
        var project = new CSharpProject();
        project.Add("Shapes.cs", Shapes);
        var (document, caret) = Asked.At(marked);
        return project.File("Program.cs").SignatureHelpAsync(document, caret, new CodeSignatureContext(CodeSignatureTrigger.Invoked), default);
    }

    /// <summary>The signature that applies, with the argument being written between brackets.</summary>
    private static string Shown(CodeSignatureHelp help)
    {
        var signature = help.Signatures[help.ActiveSignature];
        var at = signature.ActiveParameter ?? help.ActiveParameter;
        var start = signature.ParameterStart(at);
        return start < 0 ? signature.Label : signature.Label.Insert(start + signature.Parameters[at].Label.Length, "»").Insert(start, "«");
    }

    [Theory]
    [InlineData("class P { void M(Circle c) { c.Grow(| } }", "void Circle.Grow()")]
    [InlineData("class P { void M(Circle c) { c.Grow(1|); } }", "void Circle.Grow(«int by»)")]
    [InlineData("class P { void M(Circle c) { c.Grow(\"a, b|\"); } }", "void Circle.Grow(«string by», bool twice = false)")]
    [InlineData("class P { void M(Circle c) { c.Grow(\"a\", | } }", "void Circle.Grow(string by, «bool twice = false»)")]
    [InlineData("class P { void M(Circle c) { c.Grow(\"a\",|); } }", "void Circle.Grow(string by, «bool twice = false»)")]
    [InlineData("class P { void M(Circle c) { c.Grow(twice: true, | } }", "void Circle.Grow(«string by», bool twice = false)")]
    [InlineData("class P { void M(Circle c) { c.Grow(twice: tr|ue, by: \"\"); } }", "void Circle.Grow(string by, «bool twice = false»)")]
    [InlineData("class P { void M(Circle c) { c?.Grow(1|); } }", "void Circle.Grow(«int by»)")]
    [InlineData("class P { void M() { Circle.Of(1, 2, | } }", "Circle Circle.Of(«params int[] radii»)")]
    [InlineData("class P { void M() { var c = new Circle(1, | } }", "Circle(int radius, «string name»)")]
    [InlineData("class P { void M() { Circle c = new(|); } }", "Circle(«int radius»)")]
    [InlineData("class P { void M() { TimeSpan? c = new(1, 2, |); } }", "TimeSpan(int hours, int minutes, «int seconds»)")]
    [InlineData("class P { void M() { var c = new Nullable<int>(1|); } }", "int?(«int value»)")]
    [InlineData("class P : Circle { P() : base(| }", "Circle()")]
    [InlineData("class P : Circle { P() : base(1|) { } }", "Circle(«int radius»)")]
    [InlineData("class P : Circle { P(int a) : this(|) { } P() { } }", "P()")]
    [InlineData("class P(int a) : Circle(a, |);", "Circle(int radius, «string name»)")]
    [InlineData("class P { void M(Circle c) { var x = c[|]; } }", "int Circle.this[«int index»]")]
    [InlineData("class P { void M(Circle? c) { var x = c?[|]; } }", "int Circle.this[«int index»]")]
    [InlineData("[Obsolete(\"no\", |)] class P { }", "ObsoleteAttribute(string? message, «bool error»)")]
    [InlineData("[Obsolete(DiagnosticId = \"|\")] class P { }", "ObsoleteAttribute()")]
    [InlineData("class P { void M(Func<int, string> f) { f(|); } }", "string Func<int, string>(«int arg»)")]
    [InlineData("class P { void M() { int Twice(int of) => of * 2; Twice(|); } }", "int Twice(«int of»)")]
    [InlineData("class P { Circle Circle => new(1); void M() { Circle.Of(| } }", "Circle Circle.Of(«params int[] radii»)")]
    [InlineData("class P { Circle Circle => new(1); void M() { Circle.Grow(1| } }", "void Circle.Grow(«int by»)")]
    [InlineData("class P { Circle Circle => new(1); void M() { Circle.Of(\"x\"| } }", "Circle Circle.Of(«params int[] radii»)")]
    [InlineData("class P { Circle Circle => new(1); void M() { Circle.Grow(2, 2| } }", "void Circle.Grow(string by, «bool twice = false»)")]
    [InlineData("class P { void M(Circle c) { c.Size(| } }", "(int Width, int By) Circle.Size(«int By», int Width)")]
    public async Task ACall_SaysTheSignatureThatApplies(string code, string shown) => Shown((await InAsync(code))!).Should().Be(shown);

    /// <summary>Which of its overloads a call is saying: the one it binds to, and before it does, the first that takes the arguments
    /// written, each as it is handed.</summary>
    [Theory]
    [InlineData("void N(object a) { } void N(string a) { }", "N(\"x\"|)", "void P.N(«string a»)")]
    [InlineData("void N(int a, int b) { } void N<T>(T a, T b) { }", "N(\"x\", |)", "void P.N<T>(T a, «T b»)")]
    [InlineData("void N(int a, int b) { } void N<T>(List<T> a, T b) { }", "N(new List<string>(), |)", "void P.N<T>(List<T> a, «T b»)")]
    [InlineData("void N(int a) { } void N(params string[] all) { }", "N(\"a\"|, )", "void P.N(«params string[] all»)")]
    [InlineData("void N(int a) { } void N(params List<string> all) { }", "N(\"a\"|, )", "void P.N(«params List<string> all»)")]
    [InlineData("void N(int a, int b) { } void N(ref int a, int b) { }", "N(ref x, |)", "void P.N(ref int a, «int b»)")]
    [InlineData("void N(int a, int b) { } void N(in int a, string b) { }", "N(in x, |)", "void P.N(in int a, «string b»)")]
    [InlineData("void N(int a, int b) { } void N(in int a, string b) { }", "N(b: \"\", a: x|, )", "void P.N(«in int a», string b)")]
    [InlineData("void N(int a, int b) { } void N(ref readonly int a, string b) { }", "N(ref x, |)", "void P.N(ref readonly int a, «string b»)")]
    [InlineData("void N(ref int a, int b) { } void N(in int a, string b) { }", "N(in x, |)", "void P.N(in int a, «string b»)")]
    [InlineData("void N(in string a, int b) { } void N(in int a, string b) { }", "N(in x, |)", "void P.N(in int a, «string b»)")]
    [InlineData("void N(in int a, int b) { } void N(out int a, string b) { a = 0; }", "N(out x, |)", "void P.N(out int a, «string b»)")]
    [InlineData("void N(out int a, int b) { a = 0; } void N(int a, int b) { }", "N(x, |)", "void P.N(int a, «int b»)")]
    [InlineData("void N(int a, bool b, int c) { } void N(string a, int b, int c) { }", "N(1, |)", "void P.N(int a, «bool b», int c)")]
    [InlineData("void N(int a, bool b, int c) { } void N(string a, int b, int c) { }", "N(b: 1, |)", "void P.N(«string a», int b, int c)")]
    public async Task AmongOverloads_TheOneThatTakesWhatIsWritten(string members, string call, string shown) =>
        Shown((await InAsync($"class P {{ {members} void Z(int x) {{ {call}; }} }}"))!).Should().Be(shown);

    /// <summary>What only its bindings tell: the type of a value and the one of its name, a static member and the others.</summary>
    [Fact]
    public async Task ACall_SaysWhatItCanCall_AndNothingElse()
    {
        (await InAsync("class P { void M(Circle c) { c.Grow(| } }"))!.Signatures.Select(each => each.Label).Should().Equal(
            "void Circle.Grow()", "void Circle.Grow(int by)", "void Circle.Grow(string by, bool twice = false)");
        (await InAsync("class P { void M() { new Circle(| } }"))!.Signatures.Should().HaveCount(2, "the third is its own children's");
        (await InAsync("class P { void M() { Circle.Grow(| } }")).Should().BeNull();
        (await InAsync("class P { void N(int a, int b) { } void N(int a) { } void M() { N(| } }"))!.Signatures.Select(each => each.Label).Should().Equal(
            "void P.N(int a)", "void P.N(int a, int b)");
        (await InAsync("class P { P(int a) : this(|) { } P(string a, int b) { } }"))!.Signatures.Select(each => each.Label).Should().Equal("P(string a, int b)");
        (await InAsync("class P { void G<T>(T a) { } void G<T>(T a, int b) { } void M() { G<|>(1); } }"))!.Signatures.Should().ContainSingle("they take the same");
        (await InAsync("class P { static void N(int a) { } void N() { } void M(P p) { p.N(| } }"))!.Signatures.Select(each => each.Label).Should().Equal("void P.N()");
    }

    [Theory]
    [InlineData("class P { void M(int[] a) { a.Select(each => each.ToString(|)); } }", "string int.ToString()")]
    [InlineData("class P { void M(Circle c) { c.Grow(c[|]); } }", "int Circle.this[«int index»]")]
    [InlineData("class P { void M(Circle c) { c.Grow(c[1]|); } }", "void Circle.Grow(«int by»)")]
    [InlineData("class P { void M(Circle c) { c.Grow(c[1|]); } }", "int Circle.this[«int index»]")]
    [InlineData("class P { void M(Circle c, string[] n) { c.Grow(n[|0], ); } }", "void Circle.Grow(«string by», bool twice = false)")]
    [InlineData("class P { void M(Circle c) { c.Grow(nameof(|c), ); } }", "void Circle.Grow(«string by», bool twice = false)")]
    [InlineData("class P { void M(Circle c) { c.Grow(Missing(|)); } }", "void Circle.Grow(«int by»)")]
    [InlineData("class P { void M(Circle c) { c.Grow(Missing<|>()); } }", "void Circle.Grow(«int by»)")]
    public async Task ACallInsideAnother_IsTheOneTheCaretIsIn(string code, string shown) => Shown((await InAsync(code))!).Should().Be(shown);

    [Theory]
    [InlineData("class P { void M(Circle c) { c.Grow|(1); } }")]
    [InlineData("class P { void M(Circle c) { c.Grow(1)|; } }")]
    [InlineData("class P { void M(Circle c) { | } }")]
    [InlineData("class P { void M() { Task.Run(() => { var a = 1; | }); } }")]
    [InlineData("class P { void M(| }")]
    [InlineData("class P { void M() { Missing(| } }")]
    [InlineData("class P { string S = nameof(|); }")]
    [InlineData("class P { void M(int[] a) { var x = a[|]; } }")]
    [InlineData("class P { void M(int a) { if (a < |) { } } }")]
    public async Task WhereNoCallIsWritten_NothingIsSaid(string code) => (await InAsync(code)).Should().BeNull();

    /// <summary>What a place can call: a static one no instance member, another class nothing private, and <c>new</c> no constructor
    /// left to a derived class.</summary>
    [Theory]
    [InlineData("static void M() { N(|); }", "void P.N(int a)")]
    [InlineData("int A = N(|);", "void P.N(int a)")]
    [InlineData("int A { get; } = N(|);", "void P.N(int a)")]
    [InlineData("P() : this(N(|)) { } P(int a) { }", "void P.N(int a)")]
    [InlineData("void M() { static void L() { N(|); } }", "void P.N(int a)")]
    [InlineData("void M() { Action a = static () => N(|); }", "void P.N(int a)")]
    [InlineData("void M() { N(|); }", "void P.N()", "void P.N(int a)")]
    [InlineData("void M() { int A = N(|); }", "void P.N()", "void P.N(int a)")]
    [InlineData("static void M() { void L() { } L(|); }", "void L()")]
    [InlineData("void M(Hidden h) { h.Secret(|); }")]
    [InlineData("void M(Hidden h) { h.Half(|); }", "void Hidden.Half(int a)")]
    [InlineData("void M(Hidden h) { var a = h[|]; }", "int Hidden.this[int index]")]
    [InlineData("void M() { new Hidden(|); }", "Hidden()")]
    public async Task APlace_SaysOnlyWhatItCanCall(string member, params string[] signatures)
    {
        const string Hidden = "class Hidden { public Hidden() { } protected Hidden(string a) { } void Secret(int a) { } public void Half(int a) { } void Half() { } public int this[int index] => 1; int this[string index] => 1; }";
        var said = await InAsync($"class P : Hidden {{ void N() {{ }} static void N(int a) {{ }} {member} }} {Hidden}");

        (said?.Signatures.Select(each => each.Label) ?? []).Should().Equal(signatures);
    }

    /// <summary>What a value has is an instance's, one the code can reach on that value, and an instance's method is of the class
    /// the code is in, and of no class around it.</summary>
    [Theory]
    [InlineData("void M(P p) { p?.N(|); }", "void P.N(string a)")]
    [InlineData("void M(P p) { p?.Next.N(|); }", "void P.N(string a)")]
    [InlineData("void M(P p) { p?.Next?.N(|); }", "void P.N(string a)")]
    [InlineData("class Q { void M() { N(|); } }", "void P.N(int a)")]
    [InlineData("class Q : P { void M() { N(|); } }", "void P.N(int a)", "void P.N(string a)")]
    [InlineData("class Q { void M() { Equals(|); } }", "bool object.Equals(object? obj)", "bool object.Equals(object? objA, object? objB)")]
    [InlineData("interface Q { void M() { GetHashCode(|); } }", "int object.GetHashCode()")]
    [InlineData("class Q { void M() { void L() { } L(|); } }", "void L()")]
    [InlineData("void M(Base b) { b.Kept(|); }")]
    [InlineData("void M(Base b) { b?.Kept(|); }")]
    [InlineData("void M(P p) { p.Kept(|); }", "void Base.Kept(int a)")]
    [InlineData("void M(P p) { p?.Kept(|); }", "void Base.Kept(int a)")]
    [InlineData("void M<T>(T p) where T : P { p.Kept(|); }", "void Base.Kept(int a)")]
    [InlineData("void M() { this.Kept(|); }", "void Base.Kept(int a)")]
    [InlineData("void M() { base.Kept(|); }", "void Base.Kept(int a)")]
    [InlineData("void M() { Kept(|); }", "void Base.Kept(int a)", "void Base.Kept(string a)")]
    [InlineData("void M(Base b) { b.Held(|); }")]
    [InlineData("void M(Base b) { b?.Held(|); }")]
    [InlineData("void M<T>(T b) where T : Base { b.Held(|); }")]
    [InlineData("class Q { void M(Base b) { b.Held(|); } }")]
    [InlineData("void M(P p) { p.Held(|); }", "void Base.Held()")]
    [InlineData("void M() { base.Held(|); }", "void Base.Held()")]
    [InlineData("void M() { Held(|); }", "void Base.Held()")]
    [InlineData("Base Base => this; void M() { Base.Held(|); }")]
    [InlineData("void M(P p) { var a = p[|]; }", "int Base.this[int a]")]
    [InlineData("void M() { var a = base[|]; }", "int Base.this[int a]")]
    [InlineData("void M(Base b) { var a = b[|]; }")]
    [InlineData("class Q { void M(P p) { p.Kept(|); } }", "void Base.Kept(int a)")]
    [InlineData("Base Base => this; void M() { Base.Kept(|); }", "void Base.Kept(string a)")]
    [InlineData("P Self => this; void M() { Self.N(|); }", "void P.N(string a)")]
    public async Task AValue_HasWhatTheCodeCanCallOnIt(string member, params string[] signatures)
    {
        var said = await InAsync($$"""
            class P : Base { static void N(int a) { } void N(string a) { } P Next => this; {{member}} }
            class Base { protected void Kept(int a) { } protected static void Kept(string a) { } protected void Held() { } protected int this[int a] => 1; }
            """);

        (said?.Signatures.Select(each => each.Label) ?? []).Should().BeEquivalentTo(signatures);
    }

    /// <summary>The statements of a file run with no instance of the Program they are in.</summary>
    [Fact]
    public async Task AStatementOfTheFile_CallsNoInstanceMethod() =>
        (await InAsync("void L() { N(|); }\npartial class Program { static void N(int a) { } void N() { } }"))!.Signatures.Select(each => each.Label)
            .Should().Equal("void Program.N(int a)");

    /// <summary>One that overrides or hides its base's is the one there is, and one of other parameters stands beside it.</summary>
    [Theory]
    [InlineData("Over", "int Over.this[int a]", "int Base.this[string a]")]
    [InlineData("New", "string New.this[int a]", "int Base.this[string a]")]
    [InlineData("INew", "string INew.this[int a]", "int IBase.this[string a]")]
    [InlineData("Of<int>", "int Of<int>.this[int a]", "int Base.this[string a]")]
    [InlineData("Refs", "int Refs.this[int a]", "int Refs.this[in int a]")]
    [InlineData("Two<int>", "int Two<int>.this[int a]", "int Two<int>.this[int a]")]
    public async Task AnIndexer_IsSaidOnce(string type, params string[] signatures) =>
        (await InAsync($$"""
            class P { void M({{type}} a) { var b = a[|]; } }
            class Base { public virtual int this[int a] => 1; public int this[string a] => 1; }
            class Over : Base { public override int this[int a] => 2; }
            class New : Base { public new string this[int a] => ""; }
            class Of<T> : Base { public new T this[T a] => a; }
            class Refs { public int this[int a] => 1; public int this[in int a] => 1; }
            class Two<T> { public int this[int a] => 1; public int this[T a] => 1; }
            interface IBase { int this[int a] { get; } int this[string a] { get; } }
            interface INew : IBase { new string this[int a] { get; } }
            """))!.Signatures.Select(each => each.Label).Should().BeEquivalentTo(signatures);

    [Theory]
    [InlineData("class P : Circle { P() : base(|) { } }", 3)]
    [InlineData("class P { protected P(int a) { } void M() { new P(|); } }", 1)]
    [InlineData("class P { protected P(int a) { } class Q { void M() { new P(|); } } }", 1)]
    [InlineData("class P { protected internal P(int a) { } } class Q : P { Q() : base(1) { } void M() { new P(|); } }", 1)]
    [InlineData("class P : System.Exception { void M() { new P(|); } }", 1)]
    public async Task AProtectedConstructor_IsItsClassesAndItsChildrens(string code, int signatures) =>
        (await InAsync(code))!.Signatures.Should().HaveCount(signatures);

    /// <summary>What stands after <c>?.</c> is asked of what stands before the first of them it belongs to.</summary>
    [Theory]
    [InlineData("var a = c?[|]?.ToString();", "Point Circles.this[«int index»]")]
    [InlineData("var a = c?[0]?[|];", "int Point.this[«string name»]")]
    [InlineData("var a = c?.Next?[|]?.X;", "Point Circles.this[«int index»]")]
    [InlineData("var a = v?[|];", "int Pair.this[«bool first»]")]
    [InlineData("var a = c?.Get<|>();", "Get<«T»>")]
    [InlineData("var a = c?.Next?.Get<|>();", "Get<«T»>")]
    [InlineData("var a = v?.Of<|>();", "Of<«V»>")]
    public async Task AfterAQuestionMark_ItIsAskedOfWhatIsBeforeIt(string statement, string shown) =>
        Shown((await InAsync($$"""
            class P { int Get<Mine>() => 1; void M(Circles c, Pair? v) { {{statement}} } }
            class Circles { public Point this[int index] => null!; public Circles Next => this; public T Get<T>() => default!; }
            class Point { public int this[string name] => 1; public int X; }
            struct Pair { public int this[bool first] => 1; public V Of<V>() => default!; }
            """))!).Should().Be(shown);

    /// <summary>What an initializer writes between brackets is an index of what is being made.</summary>
    [Theory]
    [InlineData("var a = new Pairs { [|", "int Pairs.this[«string key»]")]
    [InlineData("var a = new Pairs { [|] = 1 };", "int Pairs.this[«string key»]")]
    [InlineData("var a = new Pairs { [\"a\"] = 1, [|] = 2 };", "int Pairs.this[«string key»]")]
    [InlineData("var a = new Pairs { [1, |] = 1 };", "int Pairs.this[int row, «int column»]")]
    [InlineData("Pairs a = new() { [|] = 1 };", "int Pairs.this[«string key»]")]
    [InlineData("N(new Pairs { [|] = 1 });", "int Pairs.this[«string key»]")]
    [InlineData("N(new Pairs { [\"a\"] = | });", "void P.N(«object a»)")]
    [InlineData("var a = new Holder { Held = { [|] = 1 } };", "int Pairs.this[«string key»]")]
    [InlineData("var a = new Holder { [0] = { [|] = 1 } };", "int Pairs.this[«string key»]")]
    [InlineData("var a = new Holder { [|] = { [\"a\"] = 1 } };", "Pairs Holder.this[«int at»]")]
    public async Task AnIndexInAnInitializer_IsOfWhatIsMade(string statement, string shown) =>
        Shown((await InAsync($$"""
            class P { void N(object a) { } void M() { {{statement}} } }
            class Pairs { public int this[string key] { set { } } public int this[int row, int column] { set { } } }
            class Holder { public Pairs Held = new(); public Pairs this[int at] => Held; }
            """))!).Should().Be(shown);

    /// <summary>An editor closes a bracket as it is typed, and where a statement starts C# reads the two as the type of an array.</summary>
    [Theory]
    [InlineData("d[|]", "int Pairs.this[«string key»]")]
    [InlineData("d[|] = 1;", "int Pairs.this[«string key»]")]
    [InlineData("d[|]\nd = new Pairs();", "int Pairs.this[«string key»]")]
    [InlineData("d[|]\nd[1, 2] = 3;", "int Pairs.this[«string key»]")]
    [InlineData("d[|]++;", "int Pairs.this[«string key»]")]
    [InlineData("d[,|] = 1;", "int Pairs.this[int row, «int column»]")]
    [InlineData("d?[|]", "int Pairs.this[«string key»]")]
    [InlineData("h.Held[|] = 1;", "int Pairs.this[«string key»]")]
    [InlineData("Holder.Shared[|] = 1;", "int Pairs.this[«string key»]")]
    [InlineData("Action z = () => { d[|] = 1; };", "int Pairs.this[«string key»]")]
    [InlineData("using (d[|])", "int Pairs.this[«string key»]")]
    // Named as its type, it is a value where nothing is declared.
    [InlineData("Pairs[|] = 1;", "int Pairs.this[«string key»]")]
    [InlineData("Pairs[|] many = null;", null)]
    [InlineData("Pairs[|]\nmany = null;", "int Pairs.this[«string key»]")]
    [InlineData("Holder[|]\nmany = null;", null)]
    [InlineData("var a = Holder[|];", null)]
    [InlineData("var a = string[|];", null)]
    [InlineData("Holder[|]", null)]
    [InlineData("string[|]", null)]
    [InlineData("Missing[|] = 1;", null)]
    [InlineData("n[|] = 1;", null)]
    [InlineData("Pairs[] many[|]", null)]
    [InlineData("N(typeof(Pairs[|]));", "void P.N(«object a»)")]
    [InlineData("N(new Pairs[|]);", "void P.N(«object a»)")]
    public async Task AnIndexThatStartsAStatement_IsAnIndex(string statement, string? shown) =>
        (await InAsync($$"""
            class P { Pairs Pairs; void N(object a) { } void M(Pairs d, Holder h, int[] n) { {{statement}} } }
            class Pairs { public int this[string key] { get => 1; set { } } public int this[int row, int column] { set { } } }
            class Holder { public Pairs Held; public static Pairs Shared; public int this[bool at] => 1; }
            """) is { } said ? Shown(said) : null).Should().Be(shown);

    [Fact]
    public async Task AnIndexThatStartsAFilesStatement_IsAnIndex() =>
        Shown((await InAsync("var d = new Dictionary<string, int>();\nd[|] = 1;"))!).Should().Be("int Dictionary<string, int>.this[«string key»]");

    /// <summary>An editor closes no <c>&lt;</c>, and without its <c>&gt;</c> C# reads a comparison.</summary>
    [Theory]
    [InlineData("N<|", "N<«T», U>")]
    [InlineData("N<|;", "N<«T», U>")]
    [InlineData("N<|\nM(1, d);", "N<«T», U>")]
    [InlineData("N<int, |", "N<T, «U»>")]
    [InlineData("N<int, |\nM(1, d);", "N<T, «U»>")]
    [InlineData("N<int, stri|", "N<T, «U»>")]
    [InlineData("N<int,|", "N<T, «U»>")]
    [InlineData("N<int, |\nvar a = 1;", "N<T, «U»>")]
    [InlineData("N<int?, |", "N<T, «U»>")]
    [InlineData("N<int[,], |", "N<T, «U»>")]
    [InlineData("N<(int, string), |", "N<T, «U»>")]
    [InlineData("N<Dictionary<int, List<int>>, |", "N<T, «U»>")]
    [InlineData("N<System.DateTime, global::System.|", "N<T, «U»>")]
    [InlineData("this.N<|", "N<«T», U>")]
    [InlineData("var a = N<|;", "N<«T», U>")]
    [InlineData("var a = N<int, |;", "N<T, «U»>")]
    [InlineData("M(N<|)", "N<«T», U>")]
    [InlineData("M(N<int, |)", "N<T, «U»>")]
    [InlineData("d.Select<|", "Select<«TSource», TResult>")]
    [InlineData("d?.Cast<|", "Cast<«TResult»>")]
    [InlineData("Dictionary<|", "Dictionary<«TKey», TValue>")]
    [InlineData("Dictionary<string, |\nM(1, d);", "Dictionary<TKey, «TValue»>")]
    [InlineData("Dictionary<string, List<|", "List<«T»>")]
    [InlineData("Dictionary<string, List<int>, |", "Dictionary<TKey, TValue>")]
    [InlineData("System.Collections.Generic.List<|", "List<«T»>")]
    [InlineData("if (d is List<|)", "List<«T»>")]
    // A comparison is one.
    [InlineData("var a = x < |", null)]
    [InlineData("var a = d.Count < |", null)]
    [InlineData("var a = x < d.Count && Missing < |", null)]
    [InlineData("M(d.Count < |)", "void P.M(«int x», List<int> d)")]
    [InlineData("M(x < d.Count, |)", "void P.M(int x, «List<int> d»)")]
    public async Task TypeArgumentsBeingTyped_AreSaidAsArguments(string statement, string? shown) =>
        (await InAsync($$"""class P { int N<T, U>() => 1; void M(int x, List<int> d) { {{statement}} } }""") is { } said ? Shown(said) : null).Should().Be(shown);

    /// <summary>The end of a file is in no class, and the call before it still is.</summary>
    [Theory]
    [InlineData("N(|")]
    [InlineData("p.N(|")]
    [InlineData("this.N(|")]
    [InlineData("var a = p.N(|")]
    [InlineData("p.N(\n  |")]
    public async Task ACallAtTheEndOfAFile_ReachesWhatItsClassDoes(string call) =>
        Shown((await InAsync("class P { private int N(int a) => a; void M(P p) { " + call))!).Should().Be("int P.N(«int a»)");

    [Theory]
    [InlineData("a(|)", "int delegate*(«int», string)")]
    [InlineData("a(1, |)", "int delegate*(int, «string»)")]
    [InlineData("N(a(|))", "int delegate*(«int», string)")]
    [InlineData("b[0](|)", "void delegate*(«Circle»)")]
    public async Task AFunctionPointer_SaysWhatItTakes(string call, string shown) =>
        Shown((await InAsync($"unsafe class P {{ void N(object a) {{ }} void M(delegate*<int, string, int> a, delegate*<Circle, void>* b) {{ {call}; }} }}"))!).Should().Be(shown);

    /// <summary>An attribute is written without the ending of its name.</summary>
    [Theory]
    [InlineData("[Named<|>(1)] class P { }", "NamedAttribute<«T»>")]
    [InlineData("[Named<|", "NamedAttribute<«T»>")]
    [InlineData("[NamedAttribute<|>(1)] class P { }", "NamedAttribute<«T»>")]
    [InlineData("[Names.Named<|>] class P { }", "NamedAttribute<«U»>")]
    [InlineData("[global::Named<|>(1)] class P { }", "NamedAttribute<«T»>")]
    [InlineData("[global::Names.Named<|>] class P { }", "NamedAttribute<«U»>")]
    [InlineData("[Named<Named<|>>(1)] class P { }", "Named<«NotOne»>")]
    [InlineData("[Named<int>(|)] class P { }", "NamedAttribute<int>(«int a»)")]
    public async Task AGenericAttribute_IsFoundByItsShortName(string code, string shown) =>
        Shown((await InAsync($$"""
            class Named<NotOne> { }
            class NamedAttribute<T> : Attribute { public NamedAttribute(T a) { } }
            namespace Names { class NamedAttribute<U> : Attribute { } }
            {{code}}
            """))!).Should().Be(shown);

    [Theory]
    [InlineData("class P { List<|> A; }", "List<«T»>")]
    [InlineData("class P { Dictionary<int, |> A; }", "Dictionary<TKey, «TValue»>")]
    [InlineData("class P { System.Collections.Generic.Dictionary<|> A; }", "Dictionary<«TKey», TValue>")]
    [InlineData("class P { void M(int[] a) { a.Select<int, |>(null); } }", "Select<TSource, «TResult»>")]
    [InlineData("class P { void M() { Array.Empty<|>(); } }", "Empty<«T»>")]
    [InlineData("class P { void G<T>() { } void G<T, U>() { } void M() { G<int, |>(); } }", "G<T, «U»>")]
    public async Task TypeArguments_AreSaidAsArguments(string code, string shown) => Shown((await InAsync(code))!).Should().Be(shown);

    [Fact]
    public async Task ASignature_SaysItsDocumentation_AndEachParameters()
    {
        var said = (await InAsync("class P { void M() { new Circle(| } }"))!.Signatures[0];

        said.Documentation.Should().Be("One of radius.");
        said.Parameters.Should().ContainSingle().Which.Documentation.Should().Be("How far it reaches, never null.");

        var framework = (await InAsync("class P { void M(string s) { s.Substring(| } }"))!.Signatures[0];
        framework.Documentation.Should().StartWith("Retrieves a substring from this instance.");
        framework.Parameters[0].Documentation.Should().NotBeNullOrEmpty();
    }

    /// <summary>The words of a comment are not wrapped where its file wraps them, and one that inherits its words has its
    /// base's.</summary>
    [Theory]
    [InlineData("/// <summary>One\n/// two <c>three</c>.<para>Four, see <see cref=\"Q.N(int)\"/>.</para></summary>\npublic void M() { }", "One two three.\n\nFour, see Q.N(int).")]
    [InlineData("/// <summary>One:<list type=\"bullet\"><item>two</item><item><description>three</description></item></list></summary>\npublic void M() { }", "One:\ntwo\nthree")]
    [InlineData("/// <summary>One <see cref=\"Missing\"/> & <see href=\"https://a.b\">two</see>.</summary>\npublic void M() { }", null)]
    [InlineData("/// <summary>One <see cref=\"Missing\"/> <see href=\"https://a.b\">two</see>.</summary>\npublic void M() { }", "One Missing two.")]
    [InlineData("/// <inheritdoc/>\npublic override void N(int a) { M(a); } void M(int a) { }", null)]
    [InlineData("/// <summary> </summary>\npublic void M() { }", null)]
    public async Task TheDocumentation_IsPlainWords(string member, string? words) =>
        (await InAsync($"class Q {{ /// <summary>N's.</summary>\npublic virtual void N(int a) {{ }} }}\nclass P : Q {{\n{member}\nvoid Z() {{ M(|); }} }}"))!
            .Signatures[0].Documentation.Should().Be(words);

    [Theory]
    [InlineData("One:<list type=\"bullet\"><listheader><term>Kind</term><description>What</description></listheader><item><term>A </term><description> first</description></item><item><term>B</term></item><item><term/><description>none</description></item></list>Two.",
        "One:\nKind – What\nA – first\nB\nnone\nTwo.")]
    [InlineData("One <code>\n/// a(); // first\n///\n///   b();\n/// </code> two.", "One\na(); // first\n\n  b();\ntwo.")]
    [InlineData("One <code>a();</code> two.", "One\na();\ntwo.")]
    [InlineData("One <code>\n/// </code> two.", "One\ntwo.")]
    public async Task ListsAndCode_KeepTheirLines(string summary, string words) =>
        (await InAsync($"class P {{ /// <summary>{summary}</summary>\npublic void M() {{ }}\nvoid Z() {{ M(|); }} }}"))!.Signatures[0].Documentation.Should().Be(words);

    /// <summary>One that inherits a part says that part, where it says so.</summary>
    [Theory]
    [InlineData("<summary><inheritdoc cref=\"Q.O(int)\"/></summary>", "O's.", null)]
    [InlineData("<summary>First. <inheritdoc cref=\"Q.O(int)\" path=\"/summary/node()\"/> Last.</summary>", "First. O's. Last.", null)]
    [InlineData("<summary><para>First. <inheritdoc cref=\"Q.O(int)\" path=\"//remarks\"/></para></summary>", "First. Noted.", null)]
    [InlineData("<summary><inheritdoc/></summary>", "N's.", null)]
    [InlineData("<param name=\"a\"><inheritdoc/></param>", null, "The one.")]
    [InlineData("<param name=\"a\"><inheritdoc cref=\"Q.O(int)\" path=\"/param[@name='b']\"/></param>", null, "O's one.")]
    [InlineData("<inheritdoc path=\"/param\"/>", null, "The one.")]
    [InlineData("<inheritdoc path=\"/param\"/>\n/// <inheritdoc cref=\"Q.O(int)\" path=\"/summary\"/>", "O's.", "The one.")]
    [InlineData("<inheritdoc/>\n/// <summary>Its own.</summary>", "Its own.", "The one.")]
    [InlineData("<summary>First. <inheritdoc cref=\"Q.O(int)\" path=\"/[\"/></summary>", "First.", null)]
    [InlineData("<summary>First. <inheritdoc cref=\"Q.O(int)\" path=\"/param/@name\"/></summary>", "First.", null)]
    [InlineData("<summary>First. <inheritdoc cref=\"Q.O(int)\" path=\"count(/param)\"/></summary>", "First.", null)]
    [InlineData("<summary>First. <inheritdoc cref=\"Q.O(int)\" path=\"//summary/../..\"/></summary>", "First.", null)]
    [InlineData("<summary>First. <inheritdoc cref=\"Missing\"/></summary>", "First.", null)]
    [InlineData("<summary>First. <inheritdoc cref=\"N(int)\"/></summary>", "First.", null)]
    [InlineData("<remarks><inheritdoc cref=\"Q.O(int)\"/></remarks>", null, null)]
    public async Task AMember_InheritsThePartItAsksFor(string comment, string? words, string? one)
    {
        var said = (await InAsync($$"""
            class P : Q { /// {{comment}}
            public override void N(int a) { }
            void Z() { N(|); } }
            class Q { /// <summary>N's.</summary>
            /// <param name="a">The one.</param>
            public virtual void N(int a) { }
            /// <summary>O's.</summary>
            /// <remarks>Noted.</remarks>
            /// <param name="b">O's one.</param>
            public void O(int b) { } }
            """))!.Signatures[0];

        said.Documentation.Should().Be(words);
        said.Parameters[0].Documentation.Should().Be(one);
    }

    /// <summary>What a member says itself is over what it inherits, and it may inherit from one it names.</summary>
    [Theory]
    [InlineData("/// <inheritdoc/>\n/// <param name=\"a\">Its own.</param>\npublic override void N(int a) { }", "N's.", "Its own.")]
    [InlineData("/// <summary>Its own.</summary>\n/// <inheritdoc/>\npublic override void N(int a) { }", "Its own.", "The one.")]
    [InlineData("/// <inheritdoc cref=\"Q.N(int)\"/>\nnew void N(int a) { }", "N's.", "The one.")]
    [InlineData("/// <inheritdoc cref=\"N(int)\"/>\nnew void N(int a) { }", null, null)]
    [InlineData("/// <inheritdoc cref=\"Missing\"/>\nnew void N(int a) { }", null, null)]
    public async Task AMember_SaysItsOwnWordsFirst(string member, string? words, string? one)
    {
        var said = (await InAsync($"class P : Q {{ {member}\nvoid Z() {{ N(|); }} }}\nclass Q {{ /// <summary>N's.</summary>\n/// <param name=\"a\">The one.</param>\npublic virtual void N(int a) {{ }} }}"))!.Signatures[0];

        said.Documentation.Should().Be(words);
        said.Parameters[0].Documentation.Should().Be(one);
    }

    [Theory]
    [InlineData("class P : Q { /// <inheritdoc/>\npublic override void N(int a) { } void Z() { N(|); } }")]
    [InlineData("class P : IQ { /// <inheritdoc/>\npublic void N(int a) { } void Z() { N(|); } }")]
    [InlineData("class P : Q { /// <inheritdoc/>\npublic override void N<T>(T a) { } void Z() { N<int>(|); } }")]
    [InlineData("class P : IQ { /// <inheritdoc/>\npublic void N<T>(T a) { } void Z() { N<int>(|); } }")]
    [InlineData("class O : Q { /// <inheritdoc/>\npublic override void N(int a) { } }\nclass P : O { /// <inheritdoc/>\npublic override void N(int a) { } void Z() { N(|); } }")]
    // With no comment of its own, what it overrides or implements says it, as the hover does.
    [InlineData("class P : Q { public override void N(int a) { } void Z() { N(|); } }")]
    [InlineData("class P : IQ { public void N(int a) { } void Z() { N(|); } }")]
    [InlineData("class P : IQ { public void N<T>(T a) { } void Z() { N<int>(|); } }")]
    [InlineData("class O : Q { public override void N(int a) { } }\nclass P : O { /// <inheritdoc/>\npublic override void N(int a) { } void Z() { N(|); } }")]
    [InlineData("class P : Q { public override int this[int a] => a; int Z() => this[|]; }")]
    // What makes a P is not what makes a Q, unless it says so.
    [InlineData("class P : Q { /// <inheritdoc/>\npublic P(int a) : base(a) { } object Z() => new P(|); }")]
    public async Task AMemberThatInheritsItsWords_SaysItsBases(string code)
    {
        var said = (await InAsync(code + """

            class Q { /// <summary>N's.</summary>
            /// <param name="a">The one.</param>
            public virtual void N(int a) { }
            /// <summary>N's.</summary>
            /// <param name="a">The one.</param>
            public virtual void N<T>(T a) { }
            public Q() { }
            /// <summary>Not N's.</summary>
            public Q(string a) { }
            /// <summary>N's.</summary>
            /// <param name="a">The one.</param>
            public Q(int a) { }
            /// <summary>N's.</summary>
            /// <param name="a">The one.</param>
            public virtual int this[int a] => a; }
            interface IQ { /// <summary>N's.</summary>
            /// <param name="a">The one.</param>
            void N(int a);
            /// <summary>N's.</summary>
            /// <param name="a">The one.</param>
            void N<T>(T a); }
            """))!.Signatures[0];

        said.Documentation.Should().Be("N's.");
        said.Parameters[0].Documentation.Should().Be("The one.");
    }

    [Theory]
    [InlineData("class P : Q { public P(int a) : base(a) { } object Z() => new P(|); }")]
    [InlineData("class P : Q { public new void N(int a) { } void Z() { N(|); } }")]
    public async Task WhatInheritsNothing_SaysNothing(string code) =>
        (await InAsync(code + "\nclass Q { /// <summary>Q's.</summary>\npublic Q(int a) { }\n/// <summary>N's.</summary>\npublic void N(int a) { } }"))!.Signatures[0].Documentation.Should().BeNull();

    [Theory]
    [InlineData("class P { Child<|> A; }", "Holds.", "What it holds.")]
    [InlineData("class P { IChild<|> A; }", "Gives.", "What it gives.")]
    [InlineData("class P { Only<|> A; }", "Gives.", "What it gives.")]
    public async Task ATypeThatInheritsItsWords_SaysItsBases(string code, string words, string one)
    {
        var said = (await InAsync(code + """

            /// <summary>Holds.</summary>
            /// <typeparam name="T">What it holds.</typeparam>
            class Parent<T> { }
            /// <summary>Gives.</summary>
            /// <typeparam name="T">What it gives.</typeparam>
            interface IParent<T> { }
            /// <inheritdoc/>
            class Child<T> : Parent<T>, IParent<T> { }
            /// <inheritdoc/>
            interface IChild<T> : IParent<T> { }
            /// <inheritdoc/>
            class Only<T> : IParent<T> { }
            """))!.Signatures[0];

        said.Documentation.Should().Be(words);
        said.Parameters[0].Documentation.Should().Be(one);
    }
}
