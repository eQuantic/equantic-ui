using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Code.CSharp;

/// <summary>The arguments of a call as they are written so far, and which of them a caret is on.</summary>
/// <param name="Values">Each argument, with the name it is given by, or null for one given by its place. The expression of one not
/// written yet is missing. Handed is the <c>ref</c>, <c>out</c> or <c>in</c> it is written with, or none.</param>
/// <param name="Current">The argument the caret is on, an index into <paramref name="Values"/>.</param>
internal sealed record WrittenArguments(IReadOnlyList<(string? Name, ExpressionSyntax Value, SyntaxKind Handed)> Values, int Current)
{
    public static WrittenArguments Of(SyntaxNode list, int at) => list switch
    {
        BaseArgumentListSyntax { Arguments: var given } =>
            new([.. given.Select(each => (each.NameColon?.Name.Identifier.ValueText, each.Expression, each.RefKindKeyword.Kind()))], Before(given, at)),
        AttributeArgumentListSyntax { Arguments: var given } =>
            new([.. given.Select(each => (each.NameColon?.Name.Identifier.ValueText ?? each.NameEquals?.Name.Identifier.ValueText, each.Expression, SyntaxKind.None))], Before(given, at)),
        TypeArgumentListSyntax { Arguments: var given } => new([.. given.Select(each => ((string?)null, (ExpressionSyntax)each, SyntaxKind.None))], Before(given, at)),
        _ => new([], 0),
    };

    /// <summary>The arguments of a list C# does not read as one yet, the caret on the last of them.</summary>
    /// <param name="commas">The commas before the caret.</param>
    public static WrittenArguments Unwritten(int commas) => new([.. Enumerable.Repeat(((string?)null, Missing, SyntaxKind.None), commas + 1)], commas);

    private static ExpressionSyntax Missing => SyntaxFactory.IdentifierName(SyntaxFactory.MissingToken(SyntaxKind.IdentifierToken));

    private static int Before<T>(SeparatedSyntaxList<T> given, int at) where T : SyntaxNode => given.GetSeparators().Count(comma => comma.Span.End <= at);

    /// <summary>The parameter the argument at <paramref name="index"/> is for, an index into <paramref name="parameters"/>, or -1 for
    /// one there is no parameter for.</summary>
    public int ParameterOf(int index, ImmutableArray<IParameterSymbol> parameters)
    {
        var taken = new HashSet<int>();
        for (var i = 0; ; i++)
        {
            var name = i < Values.Count ? Values[i].Name : null;
            var parameter = name is null ? 0 : IndexOf(parameters, name);
            while (name is null && taken.Contains(parameter)) parameter++;
            // An array the call may write out takes every argument from its place on.
            if (name is null && parameter >= parameters.Length) parameter = parameters is [.., { IsParams: true }] ? parameters.Length - 1 : -1;
            if (i == index) return parameter;
            taken.Add(parameter);
        }
    }

    private static int IndexOf(ImmutableArray<IParameterSymbol> parameters, string name)
    {
        for (var i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].Name == name) return i;
        }
        return -1;
    }
}
