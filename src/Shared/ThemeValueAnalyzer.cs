using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI;

/// <summary>
/// A theme's value that cannot cross (EQ3108, #2464): a record handed to <c>ThemeValues.Of</c>, laid over a
/// theme with <c>With</c>, or read with <c>Value&lt;T&gt;()</c> or <c>Get&lt;T&gt;()</c>, with a public member
/// that has no form on the wire, a delegate, a node or a service. The server writes every record a theme
/// carries into the page, and the browser revives it, so such a record failed where the page was served, after
/// a build that said nothing.
/// <para>
/// One file, linked into the web SDK's generator and the native SDK's: Photon never writes a theme to a wire,
/// but a record written for one target is refused on both, so it works on the other
/// (<see cref="ThemeRecordShape"/> says what a record may hold). The calls are bound by their symbols, never by
/// their names: a list's <c>Get&lt;T&gt;</c> is another method.
/// </para>
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ThemeValueAnalyzer : DiagnosticAnalyzer
{
    internal static readonly DiagnosticDescriptor NoFormOnTheWire = new(
        "EQ3108", "A theme's value that has no form on the wire",
        "'{0}' cannot be a theme's value: {1}. A theme's value is a record of data, which crosses to the browser "
        + "with the theme: tokens, type styles, families, distances, insets, shadows, motion, numbers, flags, "
        + "strings, enums, and lists and records of them.",
        "eQuantic.UI", DiagnosticSeverity.Error, isEnabledByDefault: true);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(NoFormOnTheWire);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var values = start.Compilation.GetTypeByMetadataName("eQuantic.UI.Primitives.ThemeValues");
            var extensions = start.Compilation.GetTypeByMetadataName("eQuantic.UI.Primitives.AppThemeExtensions");
            if (values is null || extensions is null) return;
            var calls = new ThemeValueCalls(values, extensions);
            start.RegisterOperationAction(operation => Check(operation, calls), OperationKind.Invocation);
        });
    }

    private static void Check(OperationAnalysisContext context, ThemeValueCalls calls)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;
        if (calls.Reads(method))
        {
            // A type parameter is a read the analyzer cannot judge here: the type is the caller's, and eqc refuses the
            // read where it crosses (EQ2020).
            if (method.TypeArguments[0] is not ITypeParameterSymbol)
                Report(context, method.TypeArguments[0], TypeArgumentLocation(invocation));
            return;
        }
        if (!calls.Takes(method)) return;
        foreach (var argument in invocation.Arguments)
        {
            if (!calls.TakesRecords(argument.Parameter)) continue;
            foreach (var element in Elements(argument.Value))
            {
                // A record handed as an object is one only the run knows.
                if (element.Type is { SpecialType: not SpecialType.System_Object } type)
                    Report(context, type, element.Syntax.GetLocation());
            }
        }
    }

    private static void Report(OperationAnalysisContext context, ITypeSymbol record, Location location)
    {
        if (ThemeRecordShape.Refusal(record) is not { } refused) return;
        var why = refused.Member.Length == 0 ? refused.Why : $"its member '{refused.Member}' is {refused.Why}";
        context.ReportDiagnostic(Diagnostic.Create(NoFormOnTheWire, location, record.ToDisplayString(), why));
    }

    /// <summary>The records a <c>params</c> array, an array or a collection expression hands, each as the call wrote
    /// it, out of the conversion to <c>object</c>; nothing for a value the run builds.</summary>
    private static IEnumerable<IOperation> Elements(IOperation value)
    {
        var elements = value switch
        {
            IArrayCreationOperation { Initializer: { } initializer } => initializer.ElementValues,
            ICollectionExpressionOperation collection => collection.Elements,
            IConversionOperation { Operand: ICollectionExpressionOperation collection } => collection.Elements,
            _ => ImmutableArray<IOperation>.Empty,
        };
        foreach (var element in elements)
            yield return element is IConversionOperation { IsImplicit: true } conversion ? conversion.Operand : element;
    }

    /// <summary>Where a read names its record: the type argument as written, or the call where it was inferred.</summary>
    private static Location TypeArgumentLocation(IInvocationOperation invocation)
    {
        var name = invocation.Syntax is InvocationExpressionSyntax call
            ? call.Expression switch
            {
                MemberAccessExpressionSyntax access => access.Name,
                MemberBindingExpressionSyntax binding => binding.Name,
                SimpleNameSyntax simple => simple,
                _ => null,
            }
            : null;
        return name is GenericNameSyntax generic ? generic.TypeArgumentList.GetLocation() : invocation.Syntax.GetLocation();
    }
}
