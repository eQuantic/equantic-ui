using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using System.Text;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

public class WithExpressionStrategy : IConversionStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is WithExpressionSyntax;
    }

    public string Convert(SyntaxNode node, ConversionContext context)
    {
        var withExpr = (WithExpressionSyntax)node;
        var receiver = context.Converter.ConvertExpression(withExpr.Expression);

        // Build the changed members as `camelKey: value` entries from the initializer.
        var entries = new StringBuilder();
        if (withExpr.Initializer is InitializerExpressionSyntax initializer)
        {
            foreach (var expr in initializer.Expressions)
            {
                if (expr is AssignmentExpressionSyntax assignment)
                {
                    if (entries.Length > 0) entries.Append(", ");
                    // The left side is a property name (`X`) — emit it as a camelCased object key.
                    var key = assignment.Left.ToString().ToCamelCase();
                    var value = context.Converter.ConvertExpression(assignment.Right);
                    entries.Append($"{key}: {value}");
                }
            }
        }

        var type = context.SemanticHelper.GetType(withExpr.Expression);
        if (type is INamedTypeSymbol keptOut && !context.RefusedWithin(context.SemanticHelper.Original(withExpr.Expression))
            && keptOut.ReportIfKeptOut(withExpr, context))
            return "undefined";

        // The abstract VOCABULARY (BoxStyle, TransitionSpec, …) is a hand-written TS twin whose
        // CONSTRUCTOR normalizes what it is given (`SizeValue.from(height)`, defaults for the rest).
        // A raw spread bypasses it, so `style with { Height = 44 }` would leave a bare number where a
        // SizeValue belongs — SSR keeps the height, the hydrated client drops it. Rebuild through the
        // constructor instead: the config carries the copy plus the changes.
        if (type != null && IsRuntimeVocabulary(type))
        {
            // Two shapes of hand-written twin, and the difference matters. A type built from an
            // OBJECT INITIALIZER has a twin taking a trailing config, and it must be REBUILT through
            // that constructor: the constructor is where a raw `44` becomes `SizeValue.fixed(44)`,
            // and a copy that skips it silently loses the value. A twin built from ARGUMENTS takes
            // them in order and cannot be built from one object, so it gets a prototype-preserving
            // patch instead: a positional record, and a record with no parameterless constructor.
            // `topic with { }` rebuilt a ServerTopic from the copy as its name, and dropped the
            // spec it revives with; `palette with { }` threw in DataPalette's constructor (#647).
            if (type.TwinIsBuiltFromItsArguments())
            {
                context.UsedHelpers.Add(Eq.Import);
                return $"{Eq.With}({receiver}, {{ {entries} }})";
            }

            // A record of the vocabulary's namespace the compiler WRITES (the code engine's are written
            // whole) carries its own `with`: rebuilt through its parameterless constructor, the copy
            // handed to it as a config was dropped, and the patch with it (`CodeLanguageRules.Default
            // with { LineComment = "--" }` was a fresh default).
            if (ObjectCreationStrategy.TwinIsWritten(type)) return $"{receiver}.with({{ {entries} }})";

            return $"new {type.Name}({{ ...{receiver}, {entries} }})";
        }

        // Records and structs the compiler EMITS are JS classes — copy via their generated `with` so
        // the prototype (methods) survives: a plain struct was spread into an object with none of its
        // methods. Other value shapes (anonymous types) are plain objects — spread is fine.
        if (type is { IsRecord: true }
            || type is { TypeKind: TypeKind.Struct } && ObjectCreationStrategy.TwinIsWritten(type))
        {
            return $"{receiver}.with({{ {entries} }})";
        }
        // A copy of an anonymous object is one too, its mark kept where a spread drops it (#742).
        if (type is { IsAnonymousType: true })
        {
            context.UsedHelpers.Add(Eq.Import);
            return $"{Eq.Anonymous}({{ ...{receiver}, {entries} }})";
        }
        return $"{{ ...{receiver}, {entries} }}";
    }

    /// <summary>
    /// Types the RUNTIME provides a hand-written twin for — the shared vocabulary. Same rule the
    /// object-creation path uses to choose a trailing config object over positional arguments.
    /// </summary>
    private static bool IsRuntimeVocabulary(ITypeSymbol type) => type.IsVocabulary();

    public int Priority => 10;
}
