using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A served eqc that saves a page of the app does not compile the types of the projects it references again
/// (#2224). A referenced project's compilation was already kept between saves; what a save paid for was every
/// type the app's modules import, compiled once more each time, and the scan of each project that tells which
/// of its names are modules, made again from the project's whole source. The modules of those types are what a
/// save of the app's files left as they were, so a build whose save changed bodies in the app alone takes them
/// as the build before compiled them, and every case holds the warm build to what a cold build writes after the
/// same edit, byte for byte.
/// </summary>
public class AWarmBuildKeepsWhatAReferencedProjectCompiledTests
{
    private static Dictionary<string, string> ModulesOf(Built built) =>
        built.Modules.ToDictionary(name => name, name => built.Module(name)!);

    /// <summary>The page saved with a body changed, which no other file's compile reads.</summary>
    private static string SavedHome(string text) => SharedLibrary.Home.Replace("? \"two\"", $"? \"{text}\"");

    [Fact]
    public void ASaveOfThePage_TakesTheTypesOfTheReferencedProjectsAsTheyWere()
    {
        using var solution = SharedLibrary.Solution();
        var cold = solution.Build();
        cold.Failed.Should().BeFalse(cold.Errors);
        cold.AppBuild.ReferencedTypesWalked.Should().BeGreaterThan(0, "the page reaches the types of Common and of Domain");
        cold.AppBuild.ReferencedTypesCompiled.Should().Be(cold.AppBuild.ReferencedTypesWalked, "a cold build compiles every type it reaches");

        solution.Write("App", "Screens/Home.cs", SavedHome("zwei"));
        var (warm, wasWarm) = solution.Rebuild(cold);
        var warmModules = ModulesOf(warm);
        var warmCatalogs = new[] { "neutral", "pt-BR", "pt-PT" }.ToDictionary(culture => culture, culture => warm.Catalog(culture));
        var coldAgain = solution.Build();

        wasWarm.Should().BeTrue("only the text of a file changed");
        warm.Failed.Should().BeFalse(warm.Errors);
        warm.AppBuild.ReferencedTypesWalked.Should().Be(cold.AppBuild.ReferencedTypesWalked, "the page still reaches every type it did");
        warm.AppBuild.ReferencedTypesCompiled.Should().Be(0, "a body of the page changed, and no referenced project's file did");
        warm.AppBuild.CompiledFiles.Should().ContainSingle().Which.Should().EndWith("Home.cs");
        warm.AppBuild.ModulesWritten.Should().Be(1, "the page's module is the one whose text the save changed");
        warmModules["Home"].Should().Contain("zwei");
        warmModules.Should().Equal(ModulesOf(coldAgain), "a warm build writes what a cold build writes after the same edit");
        warmCatalogs["neutral"].Should().NotBeEmpty("a type taken as the last build compiled it still hands the catalogs the strings it reads");
        foreach (var culture in warmCatalogs.Keys)
            warmCatalogs[culture].Should().Equal(coldAgain.Catalog(culture), "the catalog of " + culture);
    }

    /// <summary>
    /// The save that matters to a referenced project's own file: its compilation is read again, the module of the
    /// type that changed is written with the edit, and the save of the page after it keeps what that build compiled.
    /// </summary>
    [Fact]
    public void AnEditToAReferencedFile_BetweenTwoSaves_ReachesItsModule()
    {
        using var solution = SharedLibrary.Solution();
        var cold = solution.Build();
        cold.Module("Palette").Should().Contain("Terracotta");

        solution.Write("App", "Screens/Home.cs", SavedHome("zwei"));
        var (first, firstWasWarm) = solution.Rebuild(cold);
        firstWasWarm.Should().BeTrue();
        first.AppBuild.ReferencedTypesCompiled.Should().Be(0);

        solution.Write("Common", "Palette.cs", SharedLibrary.Palette.Replace("Terracotta", "Ochre"));
        var (edited, editedWasWarm) = solution.Rebuild(first);
        editedWasWarm.Should().BeFalse("a referenced project's compilation is read again when one of its files changed");
        edited.Failed.Should().BeFalse(edited.Errors);
        edited.Module("Palette").Should().Contain("Ochre").And.NotContain("Terracotta");
        edited.AppBuild.ReferencedTypesCompiled.Should().Be(edited.AppBuild.ReferencedTypesWalked, "a build that loaded cold compiles every type");

        solution.Write("App", "Screens/Home.cs", SavedHome("drei"));
        var (second, secondWasWarm) = solution.Rebuild(edited);
        var warmModules = ModulesOf(second);
        var coldAgain = ModulesOf(solution.Build());

        secondWasWarm.Should().BeTrue("the save after the edit starts from the compilation the build of the edit loaded");
        second.Failed.Should().BeFalse(second.Errors);
        second.AppBuild.ReferencedTypesCompiled.Should().Be(0, "it keeps what the build of the edit compiled");
        warmModules["Palette"].Should().Contain("Ochre").And.NotContain("Terracotta");
        warmModules["Home"].Should().Contain("drei");
        warmModules.Should().Equal(coldAgain, "a warm build writes what a cold build writes after the same edits");
    }

    [Fact]
    public void ADeclarationOfThePage_CompilesTheReferencedTypesAgain()
    {
        using var solution = SharedLibrary.Solution();
        var cold = solution.Build();

        solution.Write("App", "Screens/Home.cs",
            SharedLibrary.Home.Replace("private Receipt? _receipt;", "private Receipt? _receipt;\n    private int _taps;"));
        var (warm, wasWarm) = solution.Rebuild(cold);

        wasWarm.Should().BeTrue();
        warm.Failed.Should().BeFalse(warm.Errors);
        warm.AppBuild.ReferencedTypesCompiled.Should().Be(warm.AppBuild.ReferencedTypesWalked,
            "a declaration changed, which nothing the last build recorded can say no compile read");
        warm.Output.Should().Contain("A declaration changed in");
    }

    private const string Ledger =
        """
        namespace Wallet;

        public interface ILedger
        {
            decimal Balance { get; }
        }

        public sealed class Ledger : ILedger
        {
            public decimal Balance => 120m;
        }
        """;

    private const string BalanceCard =
        """
        using eQuantic.UI.Primitives;

        namespace Wallet;

        public sealed class BalanceCard(ILedger ledger) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text(ledger.Balance.ToString(), TypeRole.Title, context.Theme.TextPrimary, maxLines: 1);
        }
        """;

    private const string Home =
        """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;
        using Wallet;

        namespace App.Screens;

        public sealed class Home(ILedger ledger) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Column(gap: Space.S4, children: [new BalanceCard(ledger)]);
        }
        """;

    /// <summary>The registration written in the body of a method the app calls, which a save changes without changing a declaration.</summary>
    private const string Program =
        """
        using Microsoft.Extensions.DependencyInjection;
        using Wallet;

        var services = new ServiceCollection();
        Setup.Register(services);

        public static class Setup
        {
            public static void Register(IServiceCollection services)
            {
                services.AddSingleton<ILedger, Ledger>();
            }
        }
        """;

    /// <summary>
    /// What a component of a referenced project builds its service with is the app's registration, which the type
    /// did not read the file of: a save to the registration is a save that changes what the type compiles to.
    /// </summary>
    [Fact]
    public void ASaveToARegistrationInABody_CompilesTheTypesThatResolveTheService()
    {
        using var solution = new Solution()
            .Library("Wallet", globalUsings: SharedLibrary.Factories, files: [("Ledger.cs", Ledger), ("BalanceCard.cs", BalanceCard)])
            .App("App", references: ["Wallet"], globalUsings: SharedLibrary.Factories,
                files: [("Program.cs", Program), ("Screens/Home.cs", Home)]);
        var cold = solution.Build();
        cold.Failed.Should().BeFalse(cold.Errors);
        cold.Module("BalanceCard").Should().Contain("'singleton'");

        solution.Write("App", "Program.cs", Program.Replace("AddSingleton", "AddScoped"));
        var (warm, wasWarm) = solution.Rebuild(cold);
        var warmModules = ModulesOf(warm);
        var coldAgain = ModulesOf(solution.Build());

        wasWarm.Should().BeTrue();
        warm.Failed.Should().BeFalse(warm.Errors);
        warmModules["BalanceCard"].Should().Contain("'scoped'", "the registration is the one the save wrote");
        warmModules["Home"].Should().Contain("'scoped'");
        warmModules.Should().Equal(coldAgain, "a warm build writes what a cold build writes after the same edit");
    }
}
