using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// What a <c>switch</c> block declares for all of its sections. C# gives the whole block one scope, so a local declared in one
/// section is assigned and read in another, and a local function of one is called from any, where a <c>let</c> or a
/// <c>const</c> written in its section was in its temporal dead zone for the others, or in a block of its own (#2687). Those
/// are declared in front of the sections, in the block the switch opens, so each run of the switch has its own and a lambda
/// that captured one in a loop keeps it. A local only its own section names stays where it is written.
/// </summary>
internal static class SwitchBlockScope
{
    /// <summary>Whether <paramref name="variable"/>, declared by a statement of a section, is named outside of that section, or
    /// in a local function of one, and so is declared in front of the sections.</summary>
    public static bool Shares(VariableDeclaratorSyntax variable, ConversionContext context)
    {
        if (variable.Parent?.Parent is not LocalDeclarationStatementSyntax
            {
                Declaration.Type: not RefTypeSyntax, Parent: SwitchSectionSyntax { Parent: SwitchStatementSyntax block } section,
            })
            return false;
        return IsNamedOutside(variable, variable.Identifier.ValueText, section, block, context);
    }

    /// <summary>As <see cref="Shares(VariableDeclaratorSyntax, ConversionContext)"/>, for <c>var (a, b) = …</c>, a statement of
    /// a section any of whose names is one: all of them are declared in front, and the statement assigns them.</summary>
    public static bool Shares(AssignmentExpressionSyntax deconstruction, ConversionContext context) =>
        deconstruction is
        {
            Left: DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax designation },
            Parent: ExpressionStatementSyntax { Parent: SwitchSectionSyntax { Parent: SwitchStatementSyntax block } section },
        }
        && designation.DescendantNodes().OfType<SingleVariableDesignationSyntax>()
            .Any(single => IsNamedOutside(single, single.Identifier.ValueText, section, block, context));

    private static bool IsNamedOutside(SyntaxNode declaration, string name, SwitchSectionSyntax section, SwitchStatementSyntax block,
        ConversionContext context)
    {
        var declared = context.SemanticHelper.GetDeclaredSymbol(declaration);
        return block.Sections.Where(other => other != section).Cast<SyntaxNode>()
            .Concat(section.Statements.OfType<LocalFunctionStatementSyntax>())
            .SelectMany(place => place.DescendantNodes().OfType<IdentifierNameSyntax>())
            .Any(named => named.Identifier.ValueText == name
                && (declared is null || SymbolEqualityComparer.Default.Equals(context.SemanticHelper.GetSymbol(named), declared)));
    }

    /// <summary>
    /// The declarations written in front of the sections. A constant is declared with its value, which a section reads
    /// whether or not the one that declares it ran, a struct declared with no value with the zero C# fills a member at a time,
    /// and any other local with nothing: C# refuses to read it before a section assigned it.
    /// </summary>
    public static IReadOnlyList<JsStatement> InFront(SwitchStatementSyntax block, ConversionContext context)
    {
        var declared = new List<JsStatement>();
        foreach (var statement in block.Sections.SelectMany(section => section.Statements).OfType<LocalDeclarationStatementSyntax>())
            foreach (var variable in statement.Declaration.Variables.Where(variable => Shares(variable, context)))
            {
                var name = variable.Identifier.ValueText.ToJsIdentifier();
                if (statement.IsConst)
                {
                    declared.Add(JsStatement.Const(name, context.Converter.ConvertIr(variable.Initializer!.Value)));
                    continue;
                }
                var type = context.TypeAnnotations ? Annotation(statement.Declaration, variable, context) : "";
                declared.Add(variable.Initializer is null
                    && ValueCopies.Unassigned(context.SemanticHelper.GetType(statement.Declaration.Type), context) is { } zero
                        ? JsStatement.Let(name, type.Replace("!:", ":", StringComparison.Ordinal), zero)
                        : JsStatement.Raw($"let {name}{type};"));
            }
        var deconstructed = block.Sections.SelectMany(section => section.Statements).OfType<ExpressionStatementSyntax>()
            .Select(statement => statement.Expression).OfType<AssignmentExpressionSyntax>().Where(assignment => Shares(assignment, context))
            .SelectMany(assignment => ExpressionVariableScanner.Designated(((DeclarationExpressionSyntax)assignment.Left).Designation));
        if (ExpressionVariableScanner.Declarations(deconstructed, context.TypeAnnotations) is { Length: > 0 } names)
            declared.Add(JsStatement.Raw(names.TrimEnd()));
        return declared;
    }

    /// <summary>The names <see cref="InFront"/> declares, and those of the local functions beside them.</summary>
    public static IEnumerable<string> Names(SwitchStatementSyntax block, ConversionContext context) =>
        block.Sections.SelectMany(section => section.Statements).SelectMany(statement => statement switch
        {
            LocalDeclarationStatementSyntax local => local.Declaration.Variables.Where(variable => Shares(variable, context))
                .Select(variable => variable.Identifier.ValueText),
            ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment } when Shares(assignment, context) =>
                assignment.Left.DescendantNodes().OfType<SingleVariableDesignationSyntax>().Select(single => single.Identifier.ValueText),
            LocalFunctionStatementSyntax function => [function.Identifier.ValueText],
            _ => Enumerable.Empty<string>(),
        });

    /// <summary>The local functions the sections declare, which C# lets any of them call, before its declaration too.</summary>
    public static IEnumerable<LocalFunctionStatementSyntax> Functions(SwitchStatementSyntax block) =>
        block.Sections.SelectMany(section => section.Statements).OfType<LocalFunctionStatementSyntax>();

    /// <summary>What a local declared apart from its value is in TypeScript: its type where C# wrote one a declaration can name,
    /// as an <c>out var</c> is declared, and <c>any</c> where nothing says whether it may hold a null.</summary>
    private static string Annotation(VariableDeclarationSyntax declaration, VariableDeclaratorSyntax variable, ConversionContext context) =>
        !declaration.Type.IsVar && context.SemanticHelper.GetDeclaredSymbol(variable) is ILocalSymbol local
        && ExpressionVariableScanner.TypeOf(local.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated),
            local.Type.NullableAnnotation == NullableAnnotation.Annotated, context) is { } type
            ? $"!: {type}"
            : ": any";
}
