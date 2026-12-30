using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Tests.Coverage;

/// <summary>
/// A pass that writes or judges a type reads every declaration of it (#3287). A <c>partial</c> type is one type in several
/// declarations, and <c>declaration.Members</c> or <c>declaration.BaseList</c> is what ONE of them holds: read alone, the other half's
/// members are in no twin, and the build says nothing. So the compiler reads them through <c>DividedTypeExtensions</c> and
/// <c>TwinMembers</c>, and a file that reads one declaration's is listed here with how many times and why.
/// </summary>
public class ATypeIsReadWholeTests
{
    /// <summary>The reads of one declaration's members or bases, by file: how many, and what makes each right.</summary>
    private static readonly Dictionary<string, (int Reads, string Why)> OfOneDeclaration = new(StringComparer.Ordinal)
    {
        ["src/Shared/ConstructionReads.cs"] = (1, "asks each declaration of the symbol in turn"),
        ["src/Shared/ServerValueAnalysis.cs"] = (2, "asks each declaration of the symbol in turn"),
        ["CodeGen/BrowserCode.cs"] = (3, "asks each declaration of the symbol in turn"),
        ["CodeGen/Construction.cs"] = (2, "asks each declaration of the symbol in turn"),
        ["CodeGen/Extensions/DividedTypeExtensions.cs"] = (2, "is where the declarations are read as one"),
        ["CodeGen/Extensions/PartialMemberExtensions.cs"] = (1, "reads the members of every half"),
        ["CodeGen/InterfaceStatics.cs"] = (1, "asks which half its module is written from"),
        ["CodeGen/InterfaceTwin.cs"] = (2, "takes an interface of one declaration alone, and a divided one keeps no twin"),
        ["CodeGen/MadeInPlace.cs"] = (1, "asks each declaration of the symbol in turn"),
        ["CodeGen/TwinBase.cs"] = (1, "asks only whether there is a base to look for, and looks in a partial type whatever this half says"),
        ["CodeGen/TypeScriptEmitter.cs"] = (2, "reads an extension block's members, and those of an interface that keeps a twin, which has one declaration"),
        ["CodeGen/Strategies/LocalFunctionName.cs"] = (1, "reads a file's top-level statements"),
        ["ComponentCompiler.cs"] = (1, "asks whether a union has a body, which its alias module leaves out"),
        ["Services/ComponentDependencyResolver.cs"] = (1, "names a base by its spelling where no compilation holds the file"),
        ["Services/ComponentRule.cs"] = (1, "reads the members of every half"),
        ["Services/MembersOnOneName.cs"] = (1, "reads an extension block's members"),
        ["Services/OverloadedMethods.cs"] = (1, "reads an extension block's members"),
        ["Services/ResourceCatalogIds.cs"] = (1, "asks each class a file declares whether it is the one a generator wrote for a catalogue"),
        ["Services/ServerContractsAnsweredElsewhere.cs"] = (1, "asks each declaration of the symbol in turn"),
        ["Services/ServerMarksOnAccessors.cs"] = (1, "reads an extension block's members"),
        ["Services/TakenMembers.cs"] = (1, "asks each declaration of the symbol in turn"),
    };

    /// <summary>What answers <c>Members</c> and is no syntax: a table of the emitter's, a builder's list, a description.</summary>
    private static readonly string[] NoSyntax = ["TypeInitializer", "JsonContract", "HydrationSpec", "members", "jsClass", "component"];

    [Fact]
    public void ADeclarationsOwnMembersAndBases_AreReadOnlyWhereItIsRight()
    {
        var reads = CompilerSources.Trees()
            .Select(source => (source.File, Reads: source.Tree.GetRoot().DescendantNodes().Count(ReadsOneDeclaration)))
            .Where(source => source.Reads > 0)
            .ToDictionary(source => source.File, source => source.Reads, StringComparer.Ordinal);

        var listed = OfOneDeclaration.ToDictionary(entry => entry.Key.StartsWith("src/", StringComparison.Ordinal)
            ? entry.Key : "src/eQuantic.UI.Compiler/" + entry.Key, entry => entry.Value.Reads, StringComparer.Ordinal);
        reads.Select(read => $"{read.Key}: {read.Value}").Should().BeEquivalentTo(listed.Select(entry => $"{entry.Key}: {entry.Value}"),
            "a type is read through Halves, AllMembers, AllBases or TwinMembers, which know every declaration of a partial one. "
            + "A read of one declaration is listed above, with its reason");
    }

    private static bool ReadsOneDeclaration(SyntaxNode node) => node switch
    {
        MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Members" or "BaseList" } read =>
            !(read.Expression is IdentifierNameSyntax { Identifier.ValueText: var named } && NoSyntax.Contains(named)),
        MemberBindingExpressionSyntax { Name.Identifier.ValueText: "Members" or "BaseList" } => true,
        _ => false,
    };
}
