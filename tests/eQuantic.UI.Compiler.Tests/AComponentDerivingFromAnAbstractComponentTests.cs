using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A component may derive from an abstract component of its own, as any C# class may (#2246). Folding the spreadsheet
/// bars' shared constructor and lifecycle into one <c>SheetView : StatefulComponent</c> compiled and ran in .NET, and its
/// twin broke twice: the derived component dropped the arguments of <c>: base(controller)</c>, so the base's constructor
/// never received the controller, and a class that is not abstract was written <c>abstract</c> beside a stub
/// <c>build</c>, which <c>tsc</c> refused (TS1244, TS2416).
/// </summary>
public sealed class AComponentDerivingFromAnAbstractComponentTests
{
    private const string Source = """
        using eQuantic.UI.Primitives;

        public sealed class Controller
        {
            public int Changes;
        }

        public abstract class SheetView : StatefulComponent
        {
            protected SheetView(Controller controller)
            {
                Controller = controller;
            }

            public Controller Controller { get; private set; }

            protected override void OnMount() => Controller.Changes++;
        }

        public sealed class NameBox : SheetView
        {
            public NameBox(Controller controller) : base(controller)
            {
            }

            public override VisualNode Build(ComponentContext context) => new Spacer();
        }
        """;

    private static IReadOnlyDictionary<string, string> Compiled() =>
        new ComponentCompiler().CompileSource(Source).ToDictionary(result => result.ComponentName, result => result.TypeScript);

    [Fact]
    public void TheDerivedComponent_HandsTheBaseConstructorItsArguments()
    {
        var twins = Compiled();
        twins["NameBox"].Should().Contain("super(controller",
            $"the base's constructor receives what `: base(controller)` hands it:\n{twins["NameBox"]}");
    }

    /// <summary>A primary constructor with no parameters hands its base's clause too. The twin wrote no constructor for it, so
    /// the base was built with nothing (#2868).</summary>
    [Fact]
    public void APrimaryConstructorWithNoParameters_HandsItsBaseItsArguments()
    {
        var save = new ComponentCompiler().CompileSource("""
            using eQuantic.UI.Primitives;

            public abstract class Titled(string title, int size) : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => new Text(title + size, TypeRole.BodyM);
            }

            public sealed class Save() : Titled("Save", 3);
            """).Single(result => result.ComponentName == "Save").TypeScript;

        save.Should().Contain("super('Save', 3)", $"the base receives what the clause hands it:\n{save}");
    }

    /// <summary>
    /// A base that takes a dependency resolves it in its own body, and its twin's signature leaves it out, as a
    /// construction site leaves its argument out: the subclass hands on only what the base's twin takes, each in its
    /// place. Handed on whole, the clock went where the size goes.
    /// </summary>
    [Fact]
    public void ABaseThatTakesADependency_IsHandedTheRestInTheirPlaces()
    {
        var twins = new ComponentCompiler().CompileSource("""
            using eQuantic.UI.Primitives;

            public interface IClock
            {
                int Now { get; }
            }

            public abstract class Timed : StatefulComponent
            {
                protected Timed(IClock clock, int size)
                {
                    Clock = clock;
                    Size = size;
                }

                public IClock Clock { get; }

                public int Size { get; }
            }

            public sealed class Dial : Timed
            {
                public Dial(IClock clock, int size) : base(clock, size)
                {
                }

                public override VisualNode Build(ComponentContext context) => new Spacer();
            }
            """).ToDictionary(result => result.ComponentName, result => result.TypeScript);

        twins["Dial"].Should().Contain("super($s1)",
            $"the base's twin resolves the clock itself and takes the size alone:\n{twins["Dial"]}");
        twins["Dial"].Should().NotContain("$s0",
            $"the clock's argument is never read, since the subclass resolves its own after this call:\n{twins["Dial"]}");
    }

    /// <summary>
    /// A base clause may read the subclass's own dependency, which the subclass resolves from the container. Resolved
    /// after the base's constructor, as before, `: base(clock.Now)` read the clock before its `const` was reached.
    /// </summary>
    [Fact]
    public void ADependencyTheBaseClauseReads_IsResolvedBeforeTheBase()
    {
        var dial = new ComponentCompiler().CompileSource("""
            using eQuantic.UI.Primitives;

            public interface IClock
            {
                int Now { get; }
            }

            public abstract class Sized : StatefulComponent
            {
                protected Sized(int size) => Size = size;

                public int Size { get; }
            }

            public sealed class Dial : Sized
            {
                public Dial(IClock clock) : base(clock.Now)
                {
                }

                public override VisualNode Build(ComponentContext context) => new Spacer();
            }
            """).Single(result => result.ComponentName == "Dial").TypeScript;

        dial.IndexOf("const clock", StringComparison.Ordinal).Should().BeInRange(0, dial.IndexOf("super(", StringComparison.Ordinal),
            $"the clock is resolved before the base's constructor reads it:\n{dial}");
    }

    /// <summary>
    /// A primary constructor's base clause may read its dependency too. Resolved after the base, into <c>this</c>, the
    /// clause read a name nothing declared, since a dependency is no parameter of the twin's signature.
    /// </summary>
    [Fact]
    public void APrimaryConstructorsDependency_IsResolvedBeforeTheBase_AndHeldOnTheComponent()
    {
        var dial = new ComponentCompiler().CompileSource("""
            using eQuantic.UI.Primitives;

            public interface IClock
            {
                int Now { get; }
            }

            public abstract class Sized : StatefulComponent
            {
                protected Sized(int size) => Size = size;

                public int Size { get; }
            }

            public sealed class Dial(IClock clock) : Sized(clock.Now)
            {
                public int Ticks => clock.Now;

                public override VisualNode Build(ComponentContext context) => new Spacer();
            }
            """).Single(result => result.ComponentName == "Dial").TypeScript;

        var super = dial.IndexOf("super(", StringComparison.Ordinal);
        dial.IndexOf("const clock", StringComparison.Ordinal).Should().BeInRange(0, super,
            $"the clock is resolved before the base's constructor reads it:\n{dial}");
        dial.IndexOf("this.clock = clock", StringComparison.Ordinal).Should().BeGreaterThan(super,
            $"and held on the component once the base has run, where its members read it:\n{dial}");
    }

    /// <summary>An abstract component that declares its Build abstract again keeps it abstract, never a build that throws.</summary>
    [Fact]
    public void ABuildDeclaredAbstractAgain_StaysAbstract()
    {
        var panel = new ComponentCompiler().CompileSource("""
            using eQuantic.UI.Primitives;

            public abstract class Panel : StatefulComponent
            {
                public abstract override VisualNode Build(ComponentContext context);
            }
            """).Single(result => result.ComponentName == "Panel").TypeScript;

        panel.Should().NotContain("Build method not implemented", $"its Build stays abstract:\n{panel}");
    }

    [Fact]
    public void TheBaseStaysAbstract_AndTheDerivedOneIsNot()
    {
        var twins = Compiled();
        twins["SheetView"].Should().Contain("abstract class SheetView",
            $"the base is abstract, as in C#:\n{twins["SheetView"]}");
        twins["NameBox"].Should().NotContain("abstract",
            $"the derived component implements Build, and is no abstract class:\n{twins["NameBox"]}");
        twins["SheetView"].Should().NotContain("Build method not implemented",
            $"the base's Build stays abstract for the subclass to implement, never a build that throws:\n{twins["SheetView"]}");
    }
}
