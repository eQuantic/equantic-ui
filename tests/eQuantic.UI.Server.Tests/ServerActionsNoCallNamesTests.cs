using eQuantic.UI.Primitives;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What the registry makes of an action no call can name (#3279): a call says a component and an action, and no type argument,
/// so it runs no generic method and makes no generic component. eqc refuses each where it is written (EQ2025), and a package
/// that was built before it did reaches the server all the same. Each app is an assembly of its own here, since a scan reads
/// a whole one.
/// </summary>
public class ServerActionsNoCallNamesTests
{
    private const string Build = "public override VisualNode Build(ComponentContext context) => new Text(string.Empty);";

    /// <summary>It was registered, and each call of it failed inside the reflection that runs it.</summary>
    [Theory]
    [InlineData("public class Shelf : StatelessComponent { [ServerAction] public Task<T> Of<T>(T value) => Task.FromResult(value); @ }")]
    [InlineData("public class Shelf : StatelessComponent { [ServerAction] public virtual Task<T> Of<T>(T value) => Task.FromResult(value); @ } public class Store : Shelf { public override Task<U> Of<U>(U value) => null!; }")]
    public void AGenericAction_StopsTheAppAtStart_NamingIt(string components)
    {
        var scan = () => Scanned(components);

        scan.Should().Throw<InvalidOperationException>().WithMessage("*'App.Shelf/Of' is generic*App.Shelf.Of*");
    }

    /// <summary>.NET shows a component the method its own hides, and both answered to one id.</summary>
    [Theory]
    [InlineData("[ServerAction]", "Of")]
    [InlineData("[ServerAction(Name = \"Of\")]", "By")]
    public void ASecondActionUnderABasesName_StopsTheAppAtStart_NamingBoth(string mark, string name)
    {
        var scan = () => Scanned("public class Shelf : StatelessComponent { [ServerAction] public Task<int> Of() => Task.FromResult(1); @ } "
            + $"public class Store : Shelf {{ {mark} public new Task<int> {name}() => Task.FromResult(2); }}");

        scan.Should().Throw<InvalidOperationException>().WithMessage($"Two Server Actions answer to 'App.Store/Of': *App.Shelf.Of()*").And.Message.Should().Contain($"App.Store.{name}()");
    }

    /// <summary>One that hides its base's under a Name of its own is an action beside it.</summary>
    [Fact]
    public void AnActionThatHidesItsBases_UnderAnotherName_IsOneOfItsOwn()
    {
        var registry = Scanned("public class Shelf : StatelessComponent { [ServerAction] public Task<int> Of() => Task.FromResult(1); @ } "
            + "public class Store : Shelf { [ServerAction(Name = \"Mine\")] public new Task<int> Of() => Task.FromResult(2); }");

        registry.GetAllActions().Select(action => $"{action.ActionId} {action.Method.DeclaringType!.Name}")
            .Should().BeEquivalentTo("App.Shelf/Of Shelf", "App.Store/Of Shelf", "App.Store/Mine Store");
    }

    /// <summary>A generic component has nobody to make it, and an heir that closes it is a component like any other.</summary>
    [Fact]
    public void AGenericComponentsAction_AnswersForTheHeirThatClosesIt()
    {
        var registry = Scanned("public class Grid<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => Task.FromResult(1); @ } "
            + "public class Store : Grid<int> { public override Task<int> Of() => Task.FromResult(2); }");

        registry.GetAllActions().Select(action => action.ActionId).Should().Equal("App.Store/Of");
    }

    private static ServerActionRegistry Scanned(string components)
    {
        var code = $"using System.Threading.Tasks; using eQuantic.UI.Primitives; namespace App; {components.Replace("@", Build)}";
        var compilation = CSharpCompilation.Create($"App{Guid.NewGuid():N}", [CSharpSyntaxTree.ParseText(code)],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).Select(TestReferences.Of),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        using var image = new MemoryStream();
        compilation.Emit(image).Diagnostics.Where(said => said.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var registry = new ServerActionRegistry();
        registry.ScanAssembly(System.Reflection.Assembly.Load(image.ToArray()));
        return registry;
    }
}
