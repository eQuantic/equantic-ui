using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A server mark on an accessor, refused where it is declared (EQ2019, #1512). C# takes <c>[ServerAction]</c>
/// and <c>[ServerOnly]</c>, a method's attributes, on any accessor, and neither means there what it means on a
/// method. A <c>[ServerAction]</c> accessor is no action: the server registers none (an event's handler and a
/// getter's answer cannot cross the wire, and no stub calls one), and the twin wrote its body all the same, or
/// left a component's out in silence. A <c>[ServerOnly]</c> getter or setter of a property or an indexer
/// would have to refuse every client read and write of the member; it crossed with its server code instead.
/// <c>[ServerOnly]</c> on an event's <c>add</c> or <c>remove</c> is what keeps that accessor on the server
/// (<see cref="Parser.ComponentParser.StaysOnTheServer"/>), and is not refused. The mark is read from the
/// accessor's SYMBOL, so an alias marks it too.
/// </summary>
internal static class ServerMarksOnAccessors
{
    /// <summary>
    /// The refusals of the accessors <paramref name="type"/>'s twin would hold, at each accessor, in source
    /// order: its own, an extension block's with them, a field-like event's that <c>[method: ServerAction]</c> marks, and
    /// those of the interfaces it takes, which no module of the interface's own checks, since an interface is written into
    /// no module but its implementers'. The type holds such an accessor's default or writes the body that answers it, and
    /// either crosses. A partial
    /// type's other declaration, and a nested type, are modules of their own, each checked as one. None where
    /// <paramref name="model"/> does not hold its tree, which the compiler never hands: the parser gives every
    /// definition its tree, and the provider a model of any tree.
    /// </summary>
    public static List<CompilationError> Check(TypeDeclarationSyntax type, string sourcePath, SemanticModel? model)
    {
        var errors = new List<CompilationError>();
        if (model is null || model.SyntaxTree != type.SyntaxTree) return errors;
        foreach (var member in Members(type, model))
        {
            var memberModel = member.SyntaxTree == model.SyntaxTree ? model : model.Compilation.ModelOf(member.SyntaxTree);
            if (memberModel is null) continue;
            var owner = member.Parent is BaseTypeDeclarationSyntax declaring and not ExtensionBlockDeclarationSyntax
                ? declaring.Identifier.ValueText : type.Identifier.ValueText;
            var path = member.SyntaxTree == type.SyntaxTree || member.SyntaxTree.FilePath.Length == 0 ? sourcePath : member.SyntaxTree.FilePath;
            void Refuse(SyntaxToken at, string name, string accessor, bool action)
            {
                var position = at.GetLocation().GetLineSpan().StartLinePosition;
                errors.Add(new CompilationError
                {
                    Code = "EQ2019",
                    Message = Message(owner, name, accessor, action),
                    SourcePath = path,
                    Line = position.Line + 1,
                    Column = position.Character + 1,
                    // Every type that takes an interface meets the mark in it, and it is one thing to mend.
                    Mistake = $"EQ2019 {path} {position}",
                });
            }

            switch (member)
            {
                case BasePropertyDeclarationSyntax property:
                    foreach (var accessor in property.AccessorList?.Accessors ?? default)
                    {
                        if (accessor.AttributeLists.Count == 0 || memberModel.GetDeclaredSymbol(accessor) is not { } symbol) continue;
                        if (ServerActionMark.WrittenOn(symbol) is not null)
                            Refuse(accessor.Keyword, MemberName(property), accessor.Keyword.ValueText, action: true);
                        else if (PlainClassModule.IsServerOnly(symbol) && property is not EventDeclarationSyntax)
                            Refuse(accessor.Keyword, MemberName(property), accessor.Keyword.ValueText, action: false);
                    }
                    break;
                // `[method: ServerAction]` marks both accessors the compiler writes for a field-like event.
                case EventFieldDeclarationSyntax { AttributeLists.Count: > 0 } field:
                    foreach (var variable in field.Declaration.Variables)
                        if (memberModel.GetDeclaredSymbol(variable) is IEventSymbol { AddMethod: { } add }
                            && ServerActionMark.WrittenOn(add) is not null)
                            Refuse(variable.Identifier, variable.Identifier.ValueText, "add", action: true);
                    break;
            }
        }
        return errors;
    }

    /// <summary>The members to ask of <paramref name="type"/>: its own, an extension block's with them, and what the
    /// interfaces it takes declare for it to hold or to write.</summary>
    private static IEnumerable<MemberDeclarationSyntax> Members(TypeDeclarationSyntax type, SemanticModel model)
    {
        // An interface's module holds its statics alone, and takes no default (#2655). Both halves of a partial one are
        // read: the twin is written from the half with the code, and the mark may stand on the other.
        if (type is InterfaceDeclarationSyntax) return type.Members.Where(CodeGen.InterfaceStatics.Holds);
        var taken = (model.GetDeclaredSymbol(type) as INamedTypeSymbol)?.AllInterfaces.SelectMany(face => face.OriginalDefinition.ReadDeclarations())
            .Select(reference => reference.GetSyntax()).OfType<TypeDeclarationSyntax>()
            .SelectMany(face => face.Members).Where(member => !CodeGen.InterfaceStatics.Holds(member));
        return type.Members.Concat(type.Members.OfType<ExtensionBlockDeclarationSyntax>().SelectMany(block => block.Members)).Concat(taken ?? []);
    }

    private static string MemberName(BasePropertyDeclarationSyntax member) => member switch
    {
        PropertyDeclarationSyntax property => property.Identifier.ValueText,
        EventDeclarationSyntax e => e.Identifier.ValueText,
        _ => "this[]",
    };

    private static string Message(string type, string member, string accessor, bool action) => action
        ? $"'{type}.{member}' marks its '{accessor}' accessor [ServerAction], and an accessor is no Server Action: the "
          + "server registers none, and no client stub can call one. Move the code into a [ServerAction] method and "
          + "call that, or take the mark off."
        : $"'{type}.{member}' marks its '{accessor}' accessor [ServerOnly], and only an event's accessor stays on the "
          + "server: a property's or an indexer's would cross with its server code. Move the code into a [ServerOnly] "
          + "method and call it from server code, or take the mark off.";
}
