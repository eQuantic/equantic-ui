using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Coverage;

/// <summary>
/// No component the SDK ships reads the app's mode (#2613). <c>ComponentContext.AppMode</c> is for what SHOWS the mode,
/// an app's own switch. A component that picked a color by it would hold one mode's color until it built again, on a
/// page the browser restyles with no build, and would be wrong under a subtree that states a mode of its own; a color
/// is a token, which holds both modes. This reads every source the SDK compiles, so a library added tomorrow is held
/// to it, and names the few files that hand the mode on from one context to the next.
/// </summary>
public class NoSdkComponentShowsTheModeTests
{
    /// <summary>What carries the mode to a component's context without showing it: the context and its owner, and each
    /// lowering that makes a context for a subtree.</summary>
    private static readonly string[] Carriers =
    [
        "src/eQuantic.UI.Email/EmailVisitor.cs",
        "src/eQuantic.UI.Native.Framework/Layout/LayoutEngine.cs",
        "src/eQuantic.UI.Primitives/Elements/BuildOwner.cs",
        "src/eQuantic.UI.Primitives/Nodes/UiComponent.cs",
        "src/eQuantic.UI.Web/MarkupHost.cs",
        "src/eQuantic.UI.Web/RenderChannels.cs",
        "src/eQuantic.UI.Web/WebLoweringVisitor.Interaction.cs",
        "src/eQuantic.UI.Web/WebLoweringVisitor.cs",
    ];

    [Fact]
    public void TheModeIsReadByWhatCarriesIt_AndByNoComponent()
    {
        var root = RepoRoot();
        var separator = Path.DirectorySeparatorChar;
        var readers = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{separator}obj{separator}") && !path.Contains($"{separator}bin{separator}"))
            .Where(NamesTheMode)
            .Select(path => Path.GetRelativePath(root, path).Replace(separator, '/'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(Carriers.Order(StringComparer.Ordinal), readers);
    }

    /// <summary>Whether the code names <c>AppMode</c>, in an access or a pattern. The parser leaves the documentation
    /// out, where the member may be named.</summary>
    private static bool NamesTheMode(string path)
    {
        var text = File.ReadAllText(path);
        if (!text.Contains("AppMode", StringComparison.Ordinal)) return false;
        return CSharpSyntaxTree.ParseText(text).GetRoot().DescendantNodes()
            .Any(node => node switch
            {
                IdentifierNameSyntax name => name.Identifier.ValueText == "AppMode",
                PropertyDeclarationSyntax property => property.Identifier.ValueText == "AppMode",
                _ => false,
            });
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "eQuantic.UI.sln")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
