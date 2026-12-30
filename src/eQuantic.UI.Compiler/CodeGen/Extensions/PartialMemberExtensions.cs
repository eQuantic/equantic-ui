using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// The two halves of a partial member are ONE member, and the twin is written from the half that
/// implements it (#1172). C# 13 and 14 let a property, an indexer, an event and a constructor be <c>partial</c>, as a
/// method already was: a defining half with no body and an implementing half with one, in one type. A method's defining
/// half has nothing to write, and it still holds the name: a component's parser took the half with the body for an
/// overload of it and left it out, so the page called a method its twin did not have (#2969). The defining half of a
/// property, an indexer or an event reads like a member of its own, an auto-property's <c>{ get; set; }</c>, a field-like
/// event, so each emitter wrote it beside the implementation: a class held <c>level</c> on each instance over
/// the accessors its implementing half wrote, whose setter then never ran (<c>g.Level = 3</c> read back
/// 3 where C# reads 6), a record's constructor ran that setter and its equality counted the state twice,
/// and two indexers of one signature were refused (EQ1007).
/// <para>
/// So every pass that writes or judges a twin's members reads <see cref="TwinMembers"/>, which leaves out
/// a defining half whose implementing half the type holds, in whichever of its declarations (#3287). The syntax decides, with no model:
/// C# refuses a defining half with a body and an implementing half without one, so a <c>partial</c>
/// property or indexer whose accessors have no body is the defining one, a <c>partial</c> method with none is, and a
/// <c>partial</c> field-like event is too, an implementing half being an event with accessors.
/// </para>
/// </summary>
internal static class PartialMemberExtensions
{
    /// <summary>Whether <paramref name="member"/> is a defining half its type's twin is not written from: that of a partial
    /// property, indexer or event whose implementing half its own declaration holds, and that of any partial method or
    /// constructor. Those have nothing to write, whether the other half is beside them, in another declaration, or nowhere,
    /// where C# drops the method.</summary>
    internal static bool IsLeftToItsImplementation(this MemberDeclarationSyntax member, SemanticModel? model) =>
        Defines(member) && (member is BaseMethodDeclarationSyntax || OtherHalf(member, model) is not null);

    /// <summary>What the store of <paramref name="property"/> starts as: its initializer, which C# 14 takes on either half
    /// of a partial property, and which was dropped with the defining one.</summary>
    internal static EqualsValueClauseSyntax? StartValue(this PropertyDeclarationSyntax property, SemanticModel? model) =>
        property.Initializer ?? (Defines(property) ? null : (OtherHalf(property, model) as PropertyDeclarationSyntax)?.Initializer);

    /// <summary>The default an argument left out of a call takes for <paramref name="parameter"/>, or null for one that has
    /// none. A partial method's or constructor's are its definition's, since C# reads none the half with the body states.</summary>
    internal static EqualsValueClauseSyntax? DefaultGiven(this ParameterSyntax parameter, SemanticModel? model) =>
        parameter is { Parent: ParameterListSyntax { Parent: BaseMethodDeclarationSyntax { Modifiers: var modifiers } } list }
        && modifiers.Any(SyntaxKind.PartialKeyword)
        && (model?.SyntaxTree == parameter.SyntaxTree ? model : model?.Compilation.ModelOf(parameter.SyntaxTree))
            ?.GetDeclaredSymbol(parameter) is { ContainingSymbol: IMethodSymbol { PartialDefinitionPart: { } defined } }
            ? defined.Parameters[list.Parameters.IndexOf(parameter)].ReadDeclarations().Select(part => part.GetSyntax())
                .OfType<ParameterSyntax>().FirstOrDefault()?.Default
            : parameter.Default;

    /// <summary>The half its type holds beside <paramref name="member"/>, or null for a member with no other.</summary>
    private static MemberDeclarationSyntax? OtherHalf(MemberDeclarationSyntax member, SemanticModel? model) =>
        member.Modifiers.Any(SyntaxKind.PartialKeyword) && Key(member) is { } key && member.Parent is TypeDeclarationSyntax type
            ? type.AllMembers(model).FirstOrDefault(other => other != member && other.Modifiers.Any(SyntaxKind.PartialKeyword)
                && Defines(other) != Defines(member) && Key(other) == key)
            : null;

    /// <summary>The members <paramref name="type"/>'s twin is written from: every member it declares, in whichever of its
    /// halves, but a defining half its implementation is written for (<see cref="IsLeftToItsImplementation"/>), but
    /// one .NET's own generator writes (<see cref="GeneratedImplementations"/>), and of an interface whose statics are written, those statics alone (<see cref="InterfaceStatics"/>). They come in the order C#
    /// starts them, which is the order of its halves, then of the file, and puts a partial property where its initializer
    /// stands.</summary>
    internal static IEnumerable<MemberDeclarationSyntax> TwinMembers(this TypeDeclarationSyntax type, SemanticModel? model)
    {
        var halves = type.Halves(model);
        var staticsAlone = halves.OfType<InterfaceDeclarationSyntax>().Any(InterfaceStatics.AreWritten);
        return halves.SelectMany(half => half.Members)
            .Where(member => !member.IsLeftToItsImplementation(model) && !member.IsWrittenByDotNet(model) && (!staticsAlone || InterfaceStatics.Holds(member)))
            .Select(member => (Member: member, Starts: (member as PropertyDeclarationSyntax)?.StartValue(model) ?? (SyntaxNode)member))
            .OrderBy(each => halves.PlaceOf(each.Starts)).ThenBy(each => each.Starts.SpanStart)
            .Select(each => each.Member);
    }

    /// <summary>Whether <paramref name="member"/> is a partial member's defining half.</summary>
    private static bool Defines(MemberDeclarationSyntax member) =>
        member.Modifiers.Any(SyntaxKind.PartialKeyword) && member switch
        {
            // An expression-bodied one has no accessor list, and an implementing event's accessors have bodies.
            BasePropertyDeclarationSyntax { AccessorList: { } accessors } =>
                accessors.Accessors.All(accessor => accessor.Body is null && accessor.ExpressionBody is null),
            EventFieldDeclarationSyntax => true,
            BaseMethodDeclarationSyntax method => method is { Body: null, ExpressionBody: null },
            _ => false,
        };

    /// <summary>What the two halves of one partial member share: a property's or an event's name, and an
    /// indexer's parameter types, read without the whitespace C# ignores, so <c>Dictionary&lt;int, string&gt;</c>
    /// and <c>Dictionary&lt;int,string&gt;</c> are one signature, as C# reads them.</summary>
    private static string? Key(MemberDeclarationSyntax member) => member switch
    {
        PropertyDeclarationSyntax property => "property " + property.Identifier.ValueText,
        IndexerDeclarationSyntax indexer =>
            "indexer " + string.Join(",", indexer.ParameterList.Parameters.Select(parameter =>
                string.Concat(parameter.Type?.DescendantTokens().Select(token => token.Text) ?? []))),
        EventDeclarationSyntax handler => "event " + handler.Identifier.ValueText,
        EventFieldDeclarationSyntax { Declaration.Variables: [var variable] } => "event " + variable.Identifier.ValueText,
        _ => null,
    };
}
