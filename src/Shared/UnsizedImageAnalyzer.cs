using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI;

/// <summary>
/// An image built from a constant address with a size left out and no <c>aspectRatio</c>, or with both sizes left out
/// whatever the ratio says (EQ3109, #682). A string states no size, so no layout could know the image's box before its
/// file is read, and the constructor refuses it where it is built: on the server and in the browser alike, a page nothing
/// in the build looked at.
/// <para>
/// Read from the bound call, so named arguments, a constant declared elsewhere and a factory are all seen. The call is
/// the constructor of <c>Image</c>, or a method that mirrors it: one that answers an <c>Image</c> and takes every
/// parameter the constructor takes, by name and type, as a factory does. What only the run knows, a variable, a source
/// that is not a string constant, a ratio that is not a constant, is left to the constructor's own check.
/// </para>
/// <para>One file, linked into the web SDK's generator and the native SDK's, since the node refuses it on Photon too.</para>
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnsizedImageAnalyzer : DiagnosticAnalyzer
{
    internal static readonly DiagnosticDescriptor NoBox = new(
        "EQ3109", "An image from a constant address states no box",
        "\"{0}\" states no size, and this image leaves its {1} out: write {2}, or a source that states its size "
        + "(a member of Images, or new ImageSource(location, width, height))",
        "eQuantic.UI", DiagnosticSeverity.Error, isEnabledByDefault: true);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(NoBox);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var image = start.Compilation.GetTypeByMetadataName("eQuantic.UI.Primitives.Image");
            var source = start.Compilation.GetTypeByMetadataName("eQuantic.UI.Primitives.ImageSource");
            var size = start.Compilation.GetTypeByMetadataName("eQuantic.UI.Primitives.SizeValue");
            var constructor = image?.InstanceConstructors
                .FirstOrDefault(candidate => candidate.DeclaredAccessibility == Accessibility.Public);
            if (image is null || source is null || size is null || constructor is null) return;
            var hug = size.GetMembers("Hug").OfType<IFieldSymbol>().FirstOrDefault();

            start.RegisterOperationAction(operation =>
            {
                var arguments = operation.Operation switch
                {
                    IObjectCreationOperation creation when Same(creation.Type, image) => creation.Arguments,
                    IInvocationOperation call when Mirrors(call.TargetMethod, image, constructor) => call.Arguments,
                    _ => default,
                };
                if (!arguments.IsDefault) Check(operation, arguments, source, hug);
            }, OperationKind.ObjectCreation, OperationKind.Invocation);
        });
    }

    private static bool Same(ITypeSymbol? left, ITypeSymbol right) => SymbolEqualityComparer.Default.Equals(left, right);

    private static bool Mirrors(IMethodSymbol method, INamedTypeSymbol image, IMethodSymbol constructor) =>
        Same(method.ReturnType, image)
        && constructor.Parameters.All(taken => method.Parameters.Any(
            parameter => parameter.Name == taken.Name && Same(parameter.Type, taken.Type)));

    private static void Check(OperationAnalysisContext context, ImmutableArray<IArgumentOperation> arguments,
        INamedTypeSymbol source, IFieldSymbol? hug)
    {
        IArgumentOperation? Handed(string name) => arguments.FirstOrDefault(argument => argument.Parameter?.Name == name);

        // A string written where the source goes is the conversion that states no size.
        if (Handed("source")?.Value is not IConversionOperation
            {
                OperatorMethod: { } conversion,
                Operand.ConstantValue: { HasValue: true, Value: string address },
            }
            || !Same(conversion.ContainingType, source))
            return;
        var noWidth = LeftOut(Handed("width"), hug);
        var noHeight = LeftOut(Handed("height"), hug);
        if (!noWidth && !noHeight) return;
        // With one size given, a declared ratio states the other. With neither, a ratio has nothing to start from.
        if (!(noWidth && noHeight) && (Handed("aspectRatio") is not { } ratio || !IsNone(ratio))) return;

        var (left, write) = (noWidth, noHeight) switch
        {
            (true, false) => ("width", "an aspectRatio, the width"),
            (false, true) => ("height", "an aspectRatio, the height"),
            _ => ("width and height", "one size and an aspectRatio, both sizes"),
        };
        context.ReportDiagnostic(Diagnostic.Create(NoBox, context.Operation.Syntax.GetLocation(), address, left, write));
    }

    /// <summary>No ratio: the parameter's own default, or a constant 0.</summary>
    private static bool IsNone(IArgumentOperation argument) =>
        argument.ArgumentKind == ArgumentKind.DefaultValue
        || (argument.Value.ConstantValue is { HasValue: true, Value: { } value }
            && System.Convert.ToDouble(value, CultureInfo.InvariantCulture) == 0);

    /// <summary>A size not given: the parameter's default, <c>default</c>, or <c>SizeValue.Hug</c> written out.</summary>
    private static bool LeftOut(IArgumentOperation? argument, IFieldSymbol? hug) =>
        argument is null
        || argument.ArgumentKind == ArgumentKind.DefaultValue
        // A `default` literal reaches the model as a conversion, one with no operator, over the default it writes.
        || argument.Value is IDefaultValueOperation or IConversionOperation { OperatorMethod: null, Operand: IDefaultValueOperation }
        || (argument.Value is IFieldReferenceOperation reference && SymbolEqualityComparer.Default.Equals(reference.Field, hug));
}
