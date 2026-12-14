using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A static class of a project the app references that holds no state crosses as functions, as the app's own does
/// (#2196), and a page that calls one of its methods imports that function and compiles nothing else of the class: the
/// constant the method reads is imported by it in turn, and a method nobody calls has no module.
/// </summary>
public sealed class AStatelessStaticClassOfAReferencedProjectTests : IDisposable
{
    private const string Ledger =
        """
        namespace Common;

        public static class Ledger
        {
            public const decimal Rate = 1.23m;
            public static decimal Gross(decimal net) => net * Rate;
            public static string Unused() => "nobody calls this";
        }
        """;

    private const string Home =
        """
        using eQuantic.UI.Primitives;
        using Common;

        namespace App.Screens;

        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text("" + Ledger.Gross(10m), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }
        """;

    private readonly Solution _solution = new Solution()
        .Library("Common", globalUsings: SharedLibrary.Factories, files: [("Ledger.cs", Ledger)])
        .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", Home)]);

    public void Dispose() => _solution.Dispose();

    [Fact]
    public void ACallToOneMethod_WritesThatFunction_AndTheConstantItReads_AndNoOtherMember()
    {
        var built = _solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().BeEquivalentTo(["Home", "Ledger$gross", "Ledger$rate"],
            "the page names Ledger.Gross, which reads Rate: neither the class nor Unused is a module");
        built.SiblingImportsOf("Home").Should().BeEquivalentTo(["Ledger$gross"]);
        built.SiblingImportsOf("Ledger$gross").Should().BeEquivalentTo(["Ledger$rate"]);
        built.Module("Ledger$gross").Should().Contain("export function Ledger$gross(net: Decimal)");
    }
}
