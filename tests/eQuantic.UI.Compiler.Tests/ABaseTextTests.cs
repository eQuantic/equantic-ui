using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A <c>base.ToString()</c> the browser cannot answer (#2985): <c>super</c> was handed on as a value, so the app read the
/// bundler's message about a generated file, with no line of its C#.
/// </summary>
public class ABaseTextTests
{
    [Theory]
    [InlineData("public class Box<T> { public override string ToString() => base.ToString() ?? \"\"; }", "new Box<int>().ToString()", "the generic 'Box'")]
    [InlineData("public class Named : StatelessComponent { public override string ToString() => base.ToString() ?? \"\"; public override VisualNode Build(ComponentContext context) => new Text(ToString(), TypeRole.BodyM); }",
        "\"a\"", "the component 'Named'")]
    // An exception's text in .NET is its type's name, its message and where it was thrown; its twin writes JavaScript's.
    [InlineData("public class Oops : System.Exception { public Oops() : base(\"boom\") { } public override string ToString() => \"!\" + base.ToString(); }",
        "new Oops().ToString()", "'System.Exception'")]
    public void OfATypeWhoseNameTheBrowserDoesNotHold_IsRefusedWithTheWayOut(string declared, string drawn, string named) =>
        Errors(declared, drawn).Should().ContainSingle(d => d.Code == "EQ1004" && d.Message.Contains(named) && d.Message.Contains("write the text"));

    private const string Quoted = "public class Quoted { public override string ToString() => \"[\" + base.ToString() + \"]\"; public string Text() => \"a\"; } ";

    /// <summary>
    /// A generic type over one whose text is its name answered the base's name, with nothing said: .NET writes <c>Over`1[System.Int32]</c>.
    /// </summary>
    [Theory]
    [InlineData("public class Over<T> : Quoted { }", "new Over<int>().ToString()", "'Over'")]
    [InlineData("public class Over<T> : Quoted { public override string ToString() => \"of \" + base.ToString(); }", "new Over<int>().ToString()", "'Over'")]
    [InlineData("public class Held<T> { public class In : Quoted { } }", "new Held<int>.In().ToString()", "'In'")]
    public void AGenericTypeOverOneWhoseTextIsItsName_IsRefusedWhereItIsDeclared(string declared, string drawn, string named) =>
        Errors(Quoted + declared, drawn).Should().ContainSingle(d => d.Code == "EQ1004" && d.Message.Contains(named) && d.Message.Contains("Write a ToString"));

    /// <summary>Its own text settles what the base's <c>ToString</c> writes, never another member of the base that asks the same.</summary>
    [Fact]
    public void AGenericTypeOverOneThatAsksInAnotherMember_IsToldToAnswerItThere() =>
        Errors("public class Named { public string Name() => base.ToString() ?? \"\"; } public class Over<T> : Named { public override string ToString() => \"over\"; }",
                "new Over<int>().Name()")
            .Should().ContainSingle(d => d.Code == "EQ1004" && d.Message.Contains("'Over'") && d.Message.Contains("Answer that text in 'Named' without base.ToString()"));

    /// <summary>C# refuses a <c>ToString</c> over a sealed one (CS0239), so the message does not ask for it.</summary>
    [Fact]
    public void AGenericTypeOverOneThatSealsItsText_IsToldToAnswerItThere() =>
        Errors("public class Shut { public sealed override string ToString() => \"[\" + base.ToString() + \"]\"; } public class Over<T> : Shut { }", "new Over<int>().ToString()")
            .Should().ContainSingle(d => d.Code == "EQ1004" && d.Message.Contains("'Over'") && d.Message.Contains("Answer that text in 'Shut' without base.ToString()"));

    /// <summary>What a member kept on the server asks its base never reaches the browser, so no twin has to answer it.</summary>
    [Theory]
    [InlineData("public class Named { [ServerOnly] public string Log() => base.ToString() ?? \"\"; } public class Over<T> : Named { public string Text() => \"a\"; }", "new Over<int>().Text()")]
    [InlineData("public partial class Named { [ServerOnly] public partial string Log(); public partial string Log() => base.ToString() ?? \"\"; } public class Over<T> : Named { public string Text() => \"a\"; }",
        "new Over<int>().Text()")]
    public void AGenericTypeOverOneThatAsksOnTheServerAlone_IsWritten(string declared, string drawn) => Errors(declared, drawn).Should().BeEmpty();

    /// <summary>No object is ever an abstract type, so the class derived from it says the name, and a generic one derived from it is refused.</summary>
    [Fact]
    public void AnAbstractGenericType_LeavesTheNameToWhatDerivesFromIt()
    {
        const string Shape = "public abstract class Shape<T> { public override string ToString() => \"[\" + base.ToString() + \"]\"; } public abstract class Middle<T> : Shape<T> { } ";

        Errors(Shape + "public class Round : Middle<int> { }", "new Round().ToString()").Should().BeEmpty();
        Errors(Shape + "public class Round<T> : Middle<T> { }", "new Round<int>().ToString()")
            .Should().ContainSingle(d => d.Code == "EQ1004" && d.Message.Contains("'Round'"));
    }

    [Theory]
    [InlineData("public class Over<T> : Quoted { public override string ToString() => \"over\"; }", "new Over<int>().ToString()")]
    [InlineData("public class Over<T> : Quoted { public override string ToString() => Text(); }", "new Over<int>().ToString()")]
    [InlineData("public class Named : Quoted { public override string ToString() => \"named\"; } public class Over<T> : Named { }", "new Over<int>().ToString()")]
    public void AGenericTypeWithATextOfItsOwn_IsWritten(string declared, string drawn) => Errors(Quoted + declared, drawn).Should().BeEmpty();

    private static IEnumerable<CompilationError> Errors(string declared, string drawn)
    {
        var source = $$"""
            using eQuantic.UI.Primitives;

            {{declared}}

            public class Screen : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text({{drawn}}, TypeRole.BodyM);
            }
            """;
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Screen.cs"));

        return compiler.CompileSource(source, "Screen.cs").SelectMany(result => result.Errors);
    }
}
