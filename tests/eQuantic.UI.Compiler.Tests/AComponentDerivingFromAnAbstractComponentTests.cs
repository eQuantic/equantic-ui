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
