using System.Linq;
using eQuantic.UI.Compiler;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// Which calls write the argument they leave out (#3059): the ones that run what they find, whose method may declare
/// another default than the member the call is bound to, or none. A call of the method it names is written as it is,
/// and the method takes its own default. What each answers is <c>OmittedArgumentConformanceTests</c>', run on both sides.
/// </summary>
public class OmittedArgumentTests
{
    private static string Compile(string source, string name)
    {
        // As an app's build compiles it, with the SDK's references: a file alone is bound without them.
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(GeneratedProject.Of(source, "Probe.cs"));
        var result = compiler.CompileSource(source, "Probe.cs").Single(each => each.ComponentName == name);
        result.Errors.Should().BeEmpty();
        return result.TypeScript;
    }

    private const string Types = """
        public interface IStep { string Go(int by = 1); }
        public class Step : IStep { public string Go(int by = 2) => "" + by; public string Own(int by = 3) => "" + by; }
        public class B { public virtual string Go(int by = 4) => "" + by; }
        public class D : B { public override string Go(int by = 5) => "" + by; public string Up() => base.Go(); }
        public sealed class S : B { public override string Go(int by = 6) => "" + by; }
        public delegate string Walk(int by = 7);
        """;

    [Theory]
    [InlineData("a call through an interface", "IStep x", "x.Go()", "x.go(1)")]
    [InlineData("a call of a virtual", "B x", "x.Go()", "x.go(4)")]
    [InlineData("a call of an override a derived type may override", "D x", "x.Go()", "x.go(5)")]
    [InlineData("a call of a delegate", "Walk x", "x()", "x(7)")]
    [InlineData("a call of a sealed type's method, which is the one that runs", "S x", "x.Go()", "x.go()")]
    [InlineData("a call of a class's own method, whatever interface it answers", "Step x", "x.Go()", "x.go()")]
    [InlineData("a call that gives the argument", "IStep x", "x.Go(9)", "x.go(9)")]
    public void AnOmittedArgument_IsWrittenWhereTheCallRunsWhatItFinds(string why, string parameter, string call, string written) =>
        Compile($$"""{{Types}} public static class Reader { public static string Read({{parameter}}) => {{call}}; }""", "Reader")
            .Should().Contain($"return {written};", why);

    /// <summary>A call through <c>base</c> runs the base's own method, whose default is the one C# hands.</summary>
    [Fact]
    public void ACallThroughBase_IsWrittenAsItIs() =>
        Compile(Types, "D").Should().Contain("super.go()");

    /// <summary>A component's methods are lowered by a path of their own, and call through it alike.</summary>
    [Fact]
    public void AComponentsCall_WritesItToo() =>
        Compile($$"""
            using eQuantic.UI.Primitives;
            {{Types}}
            [Page("/probe")]
            public sealed class Page : StatefulComponent
            {
                private readonly IStep _step = new Step();
                private string Read() => _step.Go();
                public override VisualNode Build(ComponentContext context) => new Text(Read() + _step.Go(), TypeRole.BodyM);
            }
            """, "Page").Should().Contain("return this._step.go(1);").And.Contain("this.read() + this._step.go(1)");

    /// <summary>An interface of the SDK's is asked as an app's own is, since an app may answer it with a service of its
    /// own, and a type of .NET's is not: its translation takes the arguments the call writes.</summary>
    [Fact]
    public void AnInterfaceOfTheSdk_IsHandedItsDefault()
    {
        var written = Compile("""
            using eQuantic.UI.Primitives;
            public static class Reader
            {
                public static object Where(ILocation location) => location.GetCurrentAsync();
                public static string Text(object value) => value.ToString()!;
            }
            """, "Reader");

        written.Should().Contain("location.getCurrentAsync($eq.cancellation.none)");
    }
}
