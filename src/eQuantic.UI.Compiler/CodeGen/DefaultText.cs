using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The text .NET writes for a value whose type never says what its text is: <c>Object.ToString</c>
/// and <c>ValueType.ToString</c> both write the type's full name, its namespace and the types it is
/// nested in joined by <c>+</c> (<c>My.App.Outer+In</c>). A twin is a JavaScript object, whose own
/// text is <c>[object Object]</c>, and a plain struct's twin printed a record's text, which only a
/// record writes (#570). So a twin whose type declares no <c>ToString</c>, and derives none from a
/// base the browser carries, writes its full name.
/// </summary>
internal static class DefaultText
{
    /// <summary>
    /// The full name a value of <paramref name="type"/> writes as its text, or null where the type
    /// writes something else: a record, whose text is synthesized; a type that declares
    /// <c>ToString</c> or derives it from a base that does; an exception, whose text is its message's;
    /// a class over a base the app does not declare, whose twin the browser does not build, unless that base
    /// gives it nothing, its text included, as <c>EventArgs</c> does (<see cref="TwinBase.GivesNothing"/>); and
    /// a generic type, whose name carries type arguments its twin does not hold (<see cref="IsNamedByItsArguments"/>).
    /// </summary>
    public static string? Of(INamedTypeSymbol type) => IsNameable(type) && WritesItsName(type) ? FullName(type) : null;

    /// <summary>
    /// Whether an object of <paramref name="type"/> writes a name that carries type arguments, <c>Box`1[System.Int32]</c>: a generic
    /// type, or one inside a generic one, that says no text of its own. One twin stands for every closing of it, so the name is
    /// written where the arguments are known, where the object is printed and where it goes into a type that says less of it, and
    /// the twin answers the name it was given (#3313). An abstract one is never what an object is.
    /// </summary>
    internal static bool IsNamedByItsArguments(ITypeSymbol? type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct, IsAbstract: false, IsTupleType: false, IsAnonymousType: false } named
        && !IsNameable(named) && WritesItsName(named);

    /// <summary>What the twin of <paramref name="type"/> answers its <c>toString</c> with: its full name, or the name the object was
    /// given where that carries type arguments. Null where the type writes another text.</summary>
    internal static JsExpr? Answered(INamedTypeSymbol type, ISet<string> usedHelpers)
    {
        if (Of(type) is { } name) return JsExpr.Literal(JsStringLiteral.Quote(name));
        if (!IsNamedByItsArguments(type)) return null;
        usedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.NameOf), JsExpr.This);
    }

    private static bool WritesItsName(INamedTypeSymbol type)
    {
        if (type.IsRecord || ExceptionTypes.Is(type)) return false;
        for (var at = type; at is not null && !SaysItsName(at); at = at.BaseType)
        {
            if (TwinBase.GivesNothing(at)) break;
            if (!at.Locations.Any(location => location.IsInSource)) return false;
            if (DeclaresToString(at)) return false;
        }
        return true;
    }

    /// <summary>
    /// The name an object of <paramref name="type"/> writes, one of <see cref="IsNamedByItsArguments"/>, or null where an argument is
    /// itself unknown here: a type parameter of the code around it, whose argument the browser does not carry, or an anonymous type,
    /// whose name C# makes up.
    /// </summary>
    internal static string? NameWithItsArguments(ITypeSymbol type) => ReflectionName.IsKnown(type) ? ReflectionName.Of(type) : null;

    /// <summary>
    /// The name an object keeps as it goes from <paramref name="from"/> into <paramref name="to"/>, a base, an interface or
    /// <c>object</c>, which no longer says the arguments: what prints it there asks the object (#3313). Null for any other conversion,
    /// and where the arguments are not known here either.
    /// </summary>
    internal static string? NameKept(ITypeSymbol? from, ITypeSymbol? to) =>
        IsNamedByItsArguments(from) && !SymbolEqualityComparer.Default.Equals(from, to)
        && to is { SpecialType: SpecialType.System_Object or SpecialType.System_ValueType } or { TypeKind: TypeKind.Interface or TypeKind.Dynamic } or INamedTypeSymbol { TypeKind: TypeKind.Class }
        && (to.TypeKind != TypeKind.Class || to.SpecialType != SpecialType.None || IsABase(to, from!))
            ? NameWithItsArguments(from!)
            : null;

    /// <summary>
    /// The text of an object held as <paramref name="type"/>, one of <see cref="IsNamedByItsArguments"/>: <c>$eq.text.named(value, name)</c>.
    /// Refused where the C# asks it with arguments it does not know, as inside the generic code itself. The text C# writes for a
    /// record asks nothing: null there, and the member says the name it was given.
    /// </summary>
    internal static JsExpr? Written(ITypeSymbol type, JsExpr value, ConversionContext context)
    {
        if (NameWithItsArguments(type) is { } name)
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.NamedText), value, JsExpr.Literal(JsStringLiteral.Quote(name)));
        }
        if (context.Converting is { } at)
            context.Report(at, ConversionSeverity.Error, "EQ1004",
                $"'{type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}' says no text of its own, so .NET writes the name of its type, "
                + $"whose arguments the browser does not carry here. Write a ToString in '{type.Name}' that says its text.");
        return null;
    }

    /// <summary><c>$eq.named(value, name)</c>: an object on its way into a type that no longer says its arguments, which keeps its name.
    /// A struct is given it on the copy C# makes of one it boxes.</summary>
    internal static JsExpr Keeping(string name, ITypeSymbol type, JsExpr value, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.Named), type.IsValueType && ValueCopies.IsMutableValue(type) ? ValueCopies.Copy(type, value, context) : value,
            JsExpr.Literal(JsStringLiteral.Quote(name)));
    }

    /// <summary>Whether a conversion hands a sequence of the app's own to a method of .NET's that walks it, as <c>new List&lt;int&gt;(page)</c>
    /// does: nothing there prints the sequence itself, so it is given no name.</summary>
    internal static bool IsOnlyWalked(IOperation? conversion) =>
        conversion is IConversionOperation { IsImplicit: true, Parent: IArgumentOperation { Parameter: { } parameter } }
        && !parameter.Locations.Any(location => location.IsInSource)
        && parameter.OriginalDefinition.Type is INamedTypeSymbol { TypeKind: TypeKind.Interface } face
        && (face.SpecialType == SpecialType.System_Collections_IEnumerable
            || face.AllInterfaces.Any(each => each.SpecialType == SpecialType.System_Collections_IEnumerable));

    private static bool IsABase(ITypeSymbol of, ITypeSymbol type)
    {
        for (var at = type.BaseType; at is not null; at = at.BaseType)
            if (SymbolEqualityComparer.Default.Equals(at, of)) return true;
        return false;
    }

    /// <summary>The member a twin answers its own type's name by, for a <c>base.ToString()</c> that reaches
    /// <c>Object</c>'s: .NET writes the name of what the object is, a class derived from the one that asks included.</summary>
    internal const string NameMember = "$typeName";

    /// <summary>
    /// The name <paramref name="type"/> answers by <see cref="NameMember"/>, or null where nothing asks it: neither the type
    /// nor a class of the app's it derives from writes a <c>base.ToString()</c> that reaches <c>Object</c>'s. One whose name
    /// carries type arguments has none to answer, and is refused where it is declared (<see cref="RefuseANameNotHeld"/>).
    /// </summary>
    internal static string? NameAsked(INamedTypeSymbol type)
    {
        if (!IsNameable(type)) return null;
        for (var at = type; at is not null; at = at.BaseType)
            if (NamesItself(at).Any()) return FullName(type);
        return null;
    }

    /// <summary>
    /// Refuses, where it is declared, a generic type that inherits a text which is its name: <c>Over&lt;T&gt; : Quoted</c>, where
    /// <c>Quoted</c> writes <c>"[" + base.ToString() + "]"</c>. .NET writes the type arguments there, which the browser does not hold, and
    /// the twin answered its base's name. A type that writes a text of its own over that one asks for no name, and an abstract one is
    /// never what an object is: each class derived from it answers for itself.
    /// </summary>
    internal static void RefuseANameNotHeld(TypeDeclarationSyntax type, SemanticModel? model, CSharpToJsConverter converter)
    {
        if (model?.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol { IsAbstract: false } declared || IsNameable(declared)) return;
        var written = false;
        for (var at = declared; at is not null; at = at.BaseType)
        {
            var asked = SymbolEqualityComparer.Default.Equals(at, declared) ? [] : NamesItself(at).Where(access => !written || !IsInTheText(access)).ToList();
            if (asked.Count > 0)
            {
                converter.Report(type, ConversionSeverity.Error, "EQ1004",
                    $"'{declared.Name}' derives from '{at.Name}', whose base.ToString() answers the name of what the object is, and the name of a "
                    + "generic type carries type arguments the browser does not hold. "
                    + (asked.All(IsInTheText) && !IsSealedInABase(declared)
                        ? $"Write a ToString in '{declared.Name}' that says its text."
                        : $"Answer that text in '{at.Name}' without base.ToString()."));
                return;
            }
            written |= DeclaresToString(at) && !BaseCalls.Of(at, nameof(ToString)).Any(IsInTheText);
        }
    }

    /// <summary>Each <c>base.ToString()</c> of <paramref name="type"/> that reaches <c>Object</c>'s or <c>ValueType</c>'s, no type
    /// between them writing a text.</summary>
    private static IEnumerable<MemberAccessExpressionSyntax> NamesItself(INamedTypeSymbol type)
    {
        for (var above = type.BaseType; above is not null && !SaysItsName(above); above = above.BaseType)
            if (DeclaresToString(above)) return [];
        return BaseCalls.Of(type, nameof(ToString));
    }

    /// <summary>Whether <paramref name="type"/> is one of the two whose <c>ToString</c> answers the name of what the object is.</summary>
    internal static bool SaysItsName(INamedTypeSymbol type) => type.SpecialType is SpecialType.System_Object or SpecialType.System_ValueType;

    private static bool IsInTheText(SyntaxNode access) =>
        access.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault() is { Identifier.ValueText: nameof(ToString), ParameterList.Parameters.Count: 0 };

    /// <summary>The member a record's twin answers its text by under the name it is handed, for a <c>base.ToString()</c> that
    /// reaches the text C# writes for a record: that text is the base's name over what the record prints, by a
    /// <c>PrintMembers</c> of the app's where it has one (<see cref="OwnPrintMembers"/>), since the one it calls is virtual.</summary>
    internal const string PrintedMember = "$printed";

    /// <summary>Whether something asks <paramref name="type"/> for <see cref="PrintedMember"/>: it, or a record it derives
    /// from, stands on another of the app's and writes <c>base.ToString()</c>.</summary>
    internal static bool ArePrintedAsked(INamedTypeSymbol type)
    {
        for (var at = type; at is { IsRecord: true, BaseType.IsRecord: true }; at = at.BaseType)
            if (BaseCalls.Of(at, nameof(ToString)).Any()) return true;
        return false;
    }

    /// <summary>Whether a base of <paramref name="type"/> seals its <c>ToString</c>: C# writes a record none over it, and refuses one a type
    /// writes (CS0239).</summary>
    internal static bool IsSealedInABase(INamedTypeSymbol? type)
    {
        for (var at = type?.BaseType; at is not null; at = at.BaseType)
            if (at.GetMembers(nameof(ToString)).OfType<IMethodSymbol>().Any(method => method is { IsOverride: true, IsSealed: true, Parameters.Length: 0 })) return true;
        return false;
    }

    /// <summary>Whether <paramref name="type"/> has a name that says all of it: neither it nor a type around it is generic.</summary>
    internal static bool IsNameable(INamedTypeSymbol type)
    {
        for (var at = type; at is not null; at = at.ContainingType)
            if (at.IsGenericType) return false;
        return true;
    }

    internal static bool DeclaresToString(INamedTypeSymbol type) =>
        type.GetMembers(nameof(object.ToString)).OfType<IMethodSymbol>()
            .Any(method => !method.IsStatic && method.Parameters.Length == 0);

    /// <summary><c>Type.ToString()</c> of a type that is not generic: its namespace, and a nested type's owners
    /// joined by <c>+</c>, as .NET's <c>FullName</c> writes them.</summary>
    internal static string FullName(INamedTypeSymbol type)
    {
        var name = type.MetadataName;
        for (var owner = type.ContainingType; owner is not null; owner = owner.ContainingType)
            name = owner.MetadataName + "+" + name;
        return type.ContainingNamespace is { IsGlobalNamespace: false } space
            ? space.ToDisplayString() + "." + name
            : name;
    }
}
