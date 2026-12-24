using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A component's constructor takes its services as interfaces, so an interface of the contract is read as a service
/// unless it says otherwise (<c>[NotAService]</c>, #2070). Nothing but its author knows which of the two a new one is,
/// and the wrong answer drops an argument in the browser without a word. So each one says it, and the hosts are asked:
/// a service is one a host registers, and a value is one none does.
/// </summary>
public class AnInterfaceIsAServiceOrAValueTests
{
    /// <summary>The services an app registers itself, which no host of the SDK does.</summary>
    private static readonly Dictionary<string, string> RegisteredByTheApp = new()
    {
        ["IComponentAssetProvider"] = "an app says which assets a component of its own needs, in Program.cs",
        ["IServerEventHandler"] = "an app answers what a page sends on its event channel, in Program.cs",
    };

    [Fact]
    public void EveryInterfaceOfTheContract_IsRegisteredByAHost_OrSaysItIsNotAService()
    {
        var registered = RegisteredByAHost();
        registered.Should().Contain(["IClock", "IThemeController", "IUploadStorage"], "both the browser's hosts and the server's are read");

        var interfaces = ContractAssemblies.Read().SelectMany(ContractAssemblies.TypesAnAppSees)
            .Where(type => type.TypeKind == TypeKind.Interface)
            .Select(type => (type.Name, Marked: type.GetAttributes().Any(mark => mark.AttributeClass?.Name == "NotAServiceAttribute")))
            .Distinct().ToList();
        interfaces.Should().Contain(("ITextInputFormatter", true)).And.Contain(("IClock", false));

        interfaces.Where(type => !type.Marked && !registered.Contains(type.Name) && !RegisteredByTheApp.ContainsKey(type.Name))
            .Select(type => type.Name).Should().BeEmpty(
                "no host registers it, so a component that takes one in its constructor loses the argument in the browser: "
                + "mark it [NotAService]");
        interfaces.Where(type => type.Marked && (registered.Contains(type.Name) || RegisteredByTheApp.ContainsKey(type.Name)))
            .Select(type => type.Name).Should().BeEmpty("a host registers it, so it is a service, and the mark is wrong");
        RegisteredByTheApp.Keys.Except(interfaces.Select(type => type.Name)).Should().BeEmpty("an exception that is gone leaves the list");
    }

    /// <summary>The interfaces the SDK's own hosts put in a container: the browser's registry, and every registration
    /// of the server's and the native hosts' C#.</summary>
    private static HashSet<string> RegisteredByAHost()
    {
        var source = Path.Combine(SdkProbe.RepoRoot(), "src");
        var registry = File.ReadAllText(Path.Combine(source, "eQuantic.UI.Runtime", "src", "shared", "devices", "register.ts"));
        var names = Regex.Matches(registry, @"services\.register\w+\(\s*'(I\w+)'").Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file).Split(Path.DirectorySeparatorChar);
            if (relative.Contains("obj") || relative.Contains("bin")) continue;
            foreach (Match match in Regex.Matches(File.ReadAllText(file), @"\.(?:Try)?Add(?:Singleton|Scoped|Transient)<\s*(?:[\w.]+\.)?(I[A-Z]\w+)"))
                names.Add(match.Groups[1].Value);
        }
        return names;
    }
}
