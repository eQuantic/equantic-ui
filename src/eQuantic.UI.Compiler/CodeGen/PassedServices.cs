using System.Collections.Immutable;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What a component is handed in a service's place, by a construction site or by another constructor's call (#2868). The
/// twin takes the service from the browser's container, so the argument is left out of the call, which is right for the
/// container's own (<c>new BalanceCard(ledger)</c>, in a component that took <c>ledger</c> itself). An argument that is not
/// the container's was left out all the same, in silence: <c>new Row(new Five(), "a")</c> drew with <c>Five</c> on the
/// server and without it in the browser. The build refuses it (EQ2116).
/// </summary>
internal static class PassedServices
{
    /// <summary>
    /// Refuses each argument that stands in a service's place and is not the container's: one the code made, or one the
    /// container handed out for another service, wherever the service is registered, and one the build cannot tell of where
    /// it reads no registration of the service, since the browser then has none to draw with.
    /// </summary>
    /// <param name="constructor">The component's constructor that is called.</param>
    /// <param name="arguments">The arguments the call binds, or none where the call is not bound.</param>
    /// <param name="registrations">What the app registers, as far as the build read.</param>
    /// <param name="compilation">The build, which answers for the file a member was given its value in.</param>
    /// <param name="report">Takes the refusal, at the argument.</param>
    public static void Check(IMethodSymbol constructor, ImmutableArray<IArgumentOperation> arguments,
        ServiceRegistrations registrations, Compilation? compilation, Action<SyntaxNode, ConversionSeverity, string, string> report)
    {
        if (arguments.IsDefaultOrEmpty || compilation is null) return;
        foreach (var argument in arguments)
        {
            if (argument is not { ArgumentKind: ArgumentKind.Explicit, Parameter: { } parameter } || !CapabilityRule.IsDependency(parameter)) continue;
            var isNobodys = registrations.WasRead && registrations.IsTheAppsToRegister(parameter.Type)
                && registrations.All(parameter.Type.Name).Count == 0;
            var origins = new ServiceOrigins(parameter.Type, isNobodys, compilation).Of(argument.Value);
            var isAnother = origins.HasFlag(ServiceOrigin.Other);
            if (isAnother || (isNobodys && origins.HasFlag(ServiceOrigin.Unknown)))
                report(argument.Syntax, ConversionSeverity.Error, "EQ2116", Refusal(constructor.ContainingType.Name, parameter, isAnother, isNobodys));
        }
    }

    private static string Refusal(string component, IParameterSymbol parameter, bool isAnother, bool isNobodys)
    {
        var service = parameter.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        var why = (isAnother, isNobodys) switch
        {
            (true, false) => ", so what is passed here would be used on the server alone.",
            (true, true) => ", so what is passed here would be used on the server alone, and the build reads no registration of it.",
            _ => ". The build reads no registration of it, and cannot tell that what is passed here is always null, so the server could draw with "
                + "a service the browser does not have.",
        };
        var marked = parameter.Type.OriginalDefinition.Locations.Any(location => location.IsInSource)
            ? $"mark {service} with [NotAService] if it is a value the caller passes"
            : null;
        var pass = $"pass the container's, which a constructor parameter or GetService<{service}>() hands over";
        var ways = isNobodys
            ? $"Either {marked}, or register it in Program.cs with builder.Services.AddSingleton<{service}, TImplementation>() "
                + $"(or AddScoped, AddTransient) and {pass}."
            : marked is null ? $"{char.ToUpperInvariant(pass[0])}{pass[1..]}." : $"Either {pass}, or {marked}.";
        return $"'{parameter.Name}' of {component} is {service}, which the browser takes from the container whatever is passed{why} {ways}";
    }
}
