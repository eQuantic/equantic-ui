using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// WHAT A BROWSER'S SERVICE HANDS A PAGE IS THE VALUE'S TWIN (#2838). TypeScript takes <c>{ online, kind }</c> for a
/// <c>NetworkState</c>, whose twin is a class with the same members, and the text of such an object is
/// <c>[object Object]</c>, where .NET writes <c>NetworkState { Online = True, Kind = Other }</c>. So a service of the web
/// builds the twin of each vocabulary value its C# contract hands over.
/// <para>
/// Derived, never listed: every capability <c>standalone-modules.ts</c> gives the page, as <c>modules.generated.json</c> has it, and
/// every struct and record its C# answers, or passes to a callback it is given. One the browser holds as plain data (<c>[TwinIsData]</c>) has no class to
/// build, and eqc writes its text from its type.
/// </para>
/// </summary>
public class AServicesAnswerIsItsTwinTests
{
    private static string Shared([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..", "src", "eQuantic.UI.Runtime", "src", "shared"));

    [Fact]
    public void EveryValueAServiceHandsOver_IsBuiltAsItsTwin()
    {
        var contracts = new[] { typeof(VisualNode).Assembly, typeof(ICodeServer).Assembly }
            .SelectMany(assembly => assembly.GetExportedTypes()).Where(type => type.IsInterface)
            .ToDictionary(type => type.Name, StringComparer.Ordinal);
        var sources = Directory.GetFiles(Path.Combine(Shared(), "devices"), "*.ts").Where(path => !path.EndsWith(".spec.ts", StringComparison.Ordinal))
            .Select(File.ReadAllText).ToList();
        using var modules = JsonDocument.Parse(File.ReadAllText(Path.Combine(Shared(), "components", "modules.generated.json")));
        var handed = new List<string>();
        var offenders = new List<string>();
        foreach (var given in modules.RootElement.GetProperty("capabilities").EnumerateObject())
        {
            var (contract, service) = (given.Name, given.Value.GetString()!);
            var source = sources.Single(text => Regex.IsMatch(text, $@"^export class {service}\b", RegexOptions.Multiline));
            foreach (var value in HandedOver(contracts[contract]).Distinct())
            {
                handed.Add(value.Name);
                if (!source.Contains($"new {value.Name}(", StringComparison.Ordinal))
                    offenders.Add($"{service} hands {contract}'s {value.Name} over without building its twin");
            }
        }

        handed.Should().Contain([nameof(NetworkState), nameof(GeoLocation), nameof(MotionReading), nameof(PasskeyResult), nameof(ServerConnection)],
            "the scan has to find the values it is for");
        offenders.Should().BeEmpty();
    }

    /// <summary>Every value a page receives from the contract: what a member answers, and what a callback of its is passed.</summary>
    private static IEnumerable<Type> HandedOver(Type contract) =>
        contract.GetMethods().SelectMany(method => Values(method.ReturnType)
            .Concat(method.GetParameters().Where(parameter => typeof(Delegate).IsAssignableFrom(parameter.ParameterType))
                .SelectMany(parameter => parameter.ParameterType.GetMethod("Invoke")!.GetParameters())
                .SelectMany(passed => Values(passed.ParameterType))));

    /// <summary>The vocabulary's own structs and records in a type: itself, or what a task, a list or a nullable holds.</summary>
    private static IEnumerable<Type> Values(Type type) =>
        type.IsGenericType && type.Assembly != typeof(VisualNode).Assembly ? type.GetGenericArguments().SelectMany(Values)
        : type.Assembly == typeof(VisualNode).Assembly && !type.IsEnum && (type.IsValueType || IsRecord(type))
            && !type.IsDefined(typeof(TwinIsDataAttribute), false) ? [type]
        : [];

    private static bool IsRecord(Type type) =>
        type.GetMethod("PrintMembers", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, [typeof(StringBuilder)]) is not null;
}
