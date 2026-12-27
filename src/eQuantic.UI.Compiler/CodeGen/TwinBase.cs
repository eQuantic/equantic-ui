using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The class a twin extends, which has to be one the browser has. A package's has no twin (EQ2004), nor has one only a host
/// uses (EQ2010): the module said <c>extends LottiePlayer</c>, a name nothing in it defines, so the page that is the class
/// stopped at a ReferenceError where it loaded (#2552, #2958). .NET's own have none either: a list is a JavaScript array and
/// a set a JavaScript Set, translated member by member, so a class over <c>List&lt;int&gt;</c> imported <c>./List</c>, a module
/// nobody writes, and only the bundler said so, naming a generated file (#3099). Nothing else tells it: the base's name is in
/// no expression, where the fences of such a type stand.
/// <para>
/// And what it answers .NET with has to be there too: a type that has <c>IDisposable.Dispose</c>, or the walk of a sequence,
/// only from an interface that stays on the server is refused as one over a base that does (#3190).
/// </para>
/// </summary>
internal static class TwinBase
{
    /// <summary>
    /// Refuses the class <paramref name="type"/> derives from where the browser has nothing of it, for a component, a
    /// record and a struct, where it is declared: a component is there to be drawn, and a record's value and a struct's are
    /// rebuilt by their class in the browser wherever one crosses, where no code names it. A plain class is asked where it is named (<see cref="RefusalOf"/>), and a class of
    /// source the build keeps out is refused by its own rule where an expression names it: a component's, and a record's that
    /// is handed arguments. A record's that is handed none is refused here, and so is a contract either leaves on the server.
    /// </summary>
    internal static void RefuseOneWithNoTwin(TypeDeclarationSyntax type, SemanticModel? model, CSharpToJsConverter converter)
    {
        if (type is InterfaceDeclarationSyntax || type.BaseList is null && !type.Modifiers.Any(SyntaxKind.PartialKeyword)) return;
        if (model?.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared || IsAskedWhereItIsNamed(declared))
            return;
        // A partial type says what it stands on in any of its declarations, one that holds nothing else among them, which is
        // converted for none. So the type is asked, and what is wrong is said where this declaration names it, or at the type.
        void Report(Func<INamedTypeSymbol, bool> isIt, (string Code, string Message) refusal) =>
            converter.Report(type.BaseList?.Types.FirstOrDefault(listed => model.GetSymbolInfo(listed.Type).Symbol is INamedTypeSymbol named && isIt(named))?.Type
                ?? (SyntaxNode)type, ConversionSeverity.Error, refusal.Code, refusal.Message);

        if (declared.BaseType is { TypeKind: TypeKind.Class } of)
        {
            // A record that hands its base no arguments names it in no expression, and crossed with nothing of it (#3190).
            var keptOut = declared.IsRecord && of.IsKeptOut() && type.BaseList is not { Types: [PrimaryConstructorBaseTypeSyntax, ..] };
            if (keptOut || HasNone(of))
            {
                Report(named => named.TypeKind == TypeKind.Class, keptOut ? StandsOnAKeptOut(declared, of) : Refusal(declared, of));
                return;
            }
            // One a base leaves there is refused at the base.
            if (ServerOnlyContracts.LeftOnTheServer(of) is not null) return;
        }
        if (ServerOnlyContracts.LeftOnTheServer(declared) is var (contract, kept))
            Report(named => named.TypeKind == TypeKind.Interface
                && named.AllInterfaces.Prepend(named).Contains(kept.ContainingType, SymbolEqualityComparer.Default), Leaves(declared, contract, kept));
    }

    /// <summary>
    /// What refuses the name of a plain class that stands on a class the browser has nothing of, itself or through a base of
    /// the app's, or null where nothing does: a package's, a host's, or one of source declared inside a type that stays on the
    /// server, which has no module for the class to extend (#3190). So is one that leaves there what the browser asks it for
    /// (<see cref="ServerOnlyContracts.LeftOnTheServer"/>). It is asked where code that crosses names the class
    /// (<see cref="HostOnlySymbolExtensions.ReportIfKeptOut"/>), never where it is declared: a database context over a
    /// package's, which a page holds for its <c>[ServerAction]</c>, is a type the browser's code only annotates, and its
    /// module is never loaded.
    /// </summary>
    internal static (string Code, string Message)? RefusalOf(INamedTypeSymbol type)
    {
        if (!IsAskedWhereItIsNamed(type)) return null;
        for (var at = type; at.BaseType is { } of && at.Locations.Any(location => location.IsInSource); at = of)
        {
            if (HasNone(of)) return Refusal(at, of);
            if (of.IsKeptOut()) return StandsOnAKeptOut(type, of);
        }
        return ServerOnlyContracts.LeftOnTheServer(type) is var (contract, kept) ? Leaves(type, contract, kept) : null;
    }

    private static (string Code, string Message) Leaves(INamedTypeSymbol type, ISymbol contract, ISymbol kept) =>
        ("EQ2010", $"'{type.ToDisplayString()}' has '{ServerOnlyContracts.NameOf(contract)}' only from '{kept.ContainingType.ToDisplayString()}', "
            + "declared in a type that stays on the server, so no module holds it, and the browser calls that contract for itself. "
            + $"Declare `{contract.Name}` in `{type.Name}`, or use `{type.Name}` from server code, a [ServerAction] or a [ServerOnly] member.");

    private static (string Code, string Message) StandsOnAKeptOut(INamedTypeSymbol type, INamedTypeSymbol of) =>
        ("EQ2010", $"'{type.ToDisplayString()}' stands on '{of.ToDisplayString()}', which never reaches the browser: it, or "
            + "a type it is declared in, is [ServerOnly] or an attribute, which the build writes no module for. Move the base out of "
            + $"the type that keeps it, or use `{type.Name}` from server code, a [ServerAction] or a [ServerOnly] member.");

    /// <summary>
    /// Whether a component, which crosses whatever it is marked, stays on the server all the same: it says
    /// <c>[ServerOnly]</c>, and the class it derives from has nothing in the browser, a package's or another of the app's
    /// that stays there for the same reason, so no module of it could load.
    /// </summary>
    internal static bool KeepsOnTheServer(INamedTypeSymbol component) =>
        component.BaseType is { } of && Services.PlainClassModule.IsServerOnly(component) && (HasNone(of) || KeepsOnTheServer(of));

    /// <summary>Whether what <paramref name="type"/> lacks is said where client code names it, and where the browser makes one again
    /// on what the server sent. A record, a struct and a component say it where they are declared.</summary>
    internal static bool IsAskedWhereItIsNamed(INamedTypeSymbol type) => !type.IsRecord && !type.IsValueType && !type.IsUiComponent();

    /// <summary>
    /// Whether <paramref name="of"/>, a class of .NET's, gives the class that derives from it nothing but what every object has:
    /// no member of an instance, no interface, and a constructor that takes nothing. <c>EventArgs</c> is one, the base .NET asks
    /// of what an event carries, so its heir is a class with no base in the browser and loses nothing. It is read from the
    /// class, so no name is written here.
    /// </summary>
    internal static bool GivesNothing(INamedTypeSymbol of)
    {
        if (IsTheRootOfItsKind(of) || of.Locations.Any(location => location.IsInSource) || !BoundaryShape.IsPlatform(of) || of.HasARuntimeTwin()) return false;
        for (var at = of; at is not null && !IsTheRootOfItsKind(at); at = at.BaseType)
            if (at.Interfaces.Length > 0 || at.GetMembers().Any(IsGiven)) return false;
        return true;

        static bool IsGiven(ISymbol member) => member is { IsStatic: false, DeclaredAccessibility: not Accessibility.Private }
            and (IFieldSymbol or IPropertySymbol or IEventSymbol or IMethodSymbol)
            and not IMethodSymbol { MethodKind: MethodKind.Constructor, Parameters.Length: 0 };
    }

    /// <summary>Whether the browser has nothing of <paramref name="of"/>, a class read from an assembly. An exception over a
    /// package's or over one of .NET's extends the runtime's (<see cref="Eq.ExceptionBase"/>), which carries the .NET types it
    /// is.</summary>
    private static bool HasNone(INamedTypeSymbol of) =>
        !ExceptionTypes.Is(of) && !IsTheRootOfItsKind(of) && !of.Locations.Any(location => location.IsInSource)
        && (of.IsTwinless() || of.IsHostOnly()) && !GivesNothing(of);

    /// <summary>Whether <paramref name="of"/> is the class C# puts under a type that writes none: an object's, a struct's, an
    /// enum's and a delegate's.</summary>
    private static bool IsTheRootOfItsKind(INamedTypeSymbol of) => of.SpecialType is SpecialType.System_Object
        or SpecialType.System_ValueType or SpecialType.System_Enum or SpecialType.System_Delegate or SpecialType.System_MulticastDelegate;

    private static (string Code, string Message) Refusal(INamedTypeSymbol type, INamedTypeSymbol of) =>
        of.IsPackages() ? ("EQ2004", $"'{of.ToDisplayString()}' has no JavaScript translation: {of.PackageReason()}, so `{type.Name}` would "
            + $"extend a class nothing defines. {of.PackageRemedy()} Where only the server uses `{type.Name}`, mark it [ServerOnly].")
        : of.IsHostOnly() ? ("EQ2010", HostOnlySymbolExtensions.Message(of.ToDisplayString()))
        : of.ServerPlatformReason() is var (code, reason) ? (code, $"`{type.Name}` derives from '{of.ToDisplayString()}' ({reason}), which is "
            + $"not available in a client component. Use it in a [ServerAction], and mark `{type.Name}` [ServerOnly].")
        : ("EQ2004", $"'{of.ToDisplayString()}' has no JavaScript translation as a base: the browser has no class of it, so `{type.Name}` "
            + $"would extend one nothing defines. Keep a value of it in a member of `{type.Name}` and derive from a class of your own, "
            + $"or from none. Where only the server uses `{type.Name}`, mark it [ServerOnly].");
}
