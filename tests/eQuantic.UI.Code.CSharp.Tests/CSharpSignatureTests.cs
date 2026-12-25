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
    [InlineData("class O : Q { /// <inheritdoc/>\npublic override void N(int a) { } }\nclass P : O { /// <inheritdoc/>\npublic override void N(int a) { } void Z() { N(|); } }")]
    public async Task AMemberThatInheritsItsWords_SaysItsBases(string code)
    {
        var said = (await InAsync(code + """

            class Q { /// <summary>N's.</summary>
            /// <param name="a">The one.</param>
            public virtual void N(int a) { } }
            interface IQ { /// <summary>N's.</summary>
            /// <param name="a">The one.</param>
            void N(int a); }
            """))!.Signatures[0];

        said.Documentation.Should().Be("N's.");
        said.Parameters[0].Documentation.Should().Be("The one.");
    }
}
