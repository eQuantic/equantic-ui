using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// The scope of a <c>switch</c> statement. C# has one for all of its sections, so what a section declares every other one
/// can name: <c>case 1: int n = 1; … case 2: n = 5; …</c> is one variable. In JavaScript a section's declaration is out of
/// the scope of a chain's other branches, and in its temporal dead zone for a native switch's other sections. The switch
/// declares here, in front of its sections, what belongs to the block:
/// <list type="bullet">
/// <item>what the sections' expressions declare: an <c>out var</c>, a pattern's variable, a <c>var (a, b) = …</c>;</item>
/// <item>a local that another section names, or that a function of the block does, holding its type's zero until its
/// section assigns it. Any other local stays in the section that declares it;</item>
/// <item>a constant, and a local function, which C# lets a section use wherever the block declares it.</item>
/// </list>
/// </summary>
internal static class SwitchBlock
{
    /// <summary>What the statements of the sections declare into their block (<c>case 1: Parse(s, out var n);</c>), which
    /// those statements leave to the switch (<see cref="ExpressionVariableScanner.InFrontOf"/>).</summary>
    public static IReadOnlyList<string> Names(SwitchStatementSyntax block) =>
        Statements(block).SelectMany(ExpressionVariableScanner.BlockNames).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>The block's declarations, in front of its sections: <paramref name="names"/>, what its expressions declare as
    /// the switch's own form writes it, the locals its sections share, its constants and its functions.</summary>
    public static List<JsStatement> Declarations(SwitchStatementSyntax block, string names, ConversionContext context)
    {
        var declarations = new List<JsStatement>();
        if (names.Length > 0) declarations.Add(JsStatement.Raw(names));
        var any = context.TypeAnnotations ? ": any" : "";
        var shared = Statements(block).OfType<LocalDeclarationStatementSyntax>()
            .SelectMany(statement => statement.Declaration.Variables)
            .Where(local => IsShared(local, context))
            .Select(local => $"{Name(local)}{any} = {DefaultValue.Of((context.SemanticHelper.GetDeclaredSymbol(local) as ILocalSymbol)?.Type, context)}")
            .ToList();
        if (shared.Count > 0) declarations.Add(JsStatement.Raw($"let {string.Join(", ", shared)};"));
        context.Depth++;
        try
        {
            declarations.AddRange(Statements(block).Where(IsTheBlocks).OrderBy(statement => statement is LocalFunctionStatementSyntax)
                .Select(context.Converter.ConvertStatementIr));
        }
        finally
        {
            context.Depth--;
        }
        return declarations;
    }

    /// <summary>Whether the value <paramref name="block"/> reads names what its block declares in front of the sections, which in
    /// C# is a variable of another scope: what its expressions and its labels declare, a local its sections share, a constant
    /// or a function.</summary>
    public static bool HidesWhatIsRead(SwitchStatementSyntax block, ConversionContext context) =>
        OuterNames.AreHidden(block.Expression, Names(block)
            .Concat(block.Sections.SelectMany(section => section.Labels).SelectMany(label => label.DescendantNodes())
                .OfType<SingleVariableDesignationSyntax>().Select(bound => bound.Identifier.ValueText))
            .Concat(Statements(block).OfType<LocalFunctionStatementSyntax>().Select(function => function.Identifier.ValueText))
            .Concat(Statements(block).OfType<LocalDeclarationStatementSyntax>().SelectMany(statement => statement.Declaration.Variables
                .Where(local => statement.IsConst || IsShared(local, context)).Select(local => local.Identifier.ValueText))), context);

    /// <summary>The statements a section writes: all of its own but the constants and the functions the block declares.</summary>
    public static IEnumerable<StatementSyntax> Written(SwitchSectionSyntax section) =>
        section.Statements.Where(statement => !IsTheBlocks(statement));

    /// <summary>
    /// Whether <paramref name="local"/>, which a section declares, is a variable the block declares: another section names
    /// it, or a function of the block does, which stands in front of every section. The section that wrote the declaration
    /// then assigns it.
    /// </summary>
    public static bool IsShared(VariableDeclaratorSyntax local, ConversionContext context)
    {
        if (local.Parent?.Parent is not LocalDeclarationStatementSyntax { IsConst: false, Parent: SwitchSectionSyntax { Parent: SwitchStatementSyntax block } section }
            || context.SemanticHelper.GetDeclaredSymbol(local) is not { } declared)
            return false;
        return block.Sections.SelectMany(other => other == section
                ? other.Statements.Where(statement => statement is LocalFunctionStatementSyntax)
                : other.ChildNodes())
            .SelectMany(node => node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
            .Any(name => name.Identifier.ValueText == local.Identifier.ValueText
                && SymbolEqualityComparer.Default.Equals(context.SemanticHelper.GetSymbol(name), declared));
    }

    private static bool IsTheBlocks(StatementSyntax statement) =>
        statement is LocalFunctionStatementSyntax or LocalDeclarationStatementSyntax { IsConst: true };

    private static IEnumerable<StatementSyntax> Statements(SwitchStatementSyntax block) =>
        block.Sections.SelectMany(section => section.Statements);

    /// <summary>The expressions the names come from, and the guards' conditions: what an <c>out var</c> among them is typed
    /// from (#1865).</summary>
    public static IEnumerable<ExpressionSyntax?> Declaring(SwitchStatementSyntax block) =>
        Statements(block)
            .SelectMany(ExpressionVariableScanner.BlockExpressions)
            .Concat(block.Sections
                .SelectMany(section => section.Labels)
                .OfType<CasePatternSwitchLabelSyntax>()
                .Select(label => label.WhenClause?.Condition));

    private static string Name(VariableDeclaratorSyntax local) => local.Identifier.ValueText.ToJsIdentifier();
}
