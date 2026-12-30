using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The delegate a method group is. .NET compares two delegates by their target and their method, so <c>x.M</c> written
/// twice is one delegate to <c>==</c>, to a set and to <c>-=</c>; the browser compares functions by identity, so the
/// runtime makes ONE function for a target and a method (<c>utils/delegates.ts</c>), and every group is written through
/// here. A method a twin carries is told by its function (<see cref="Bound"/>). Any other, .NET's, an extension's or a
/// record's own <c>ToString</c>, has no function that stands for it, only the code its call is written as, so it is told
/// by its .NET signature (<see cref="Signature"/>, #3329).
/// <para>
/// A VALUE is boxed each time a delegate is made over it, so each of those is a delegate of its own, in .NET and here.
/// </para>
/// </summary>
internal static class DelegateIdentity
{
    /// <summary>The name the target has where the delegate is made: one no C# name can take.</summary>
    internal const string Target = "$target";

    /// <summary>The delegate of the method <paramref name="receiver"/>'s twin carries as <paramref name="name"/>, over it.</summary>
    /// <param name="type">The receiver's type, or null where no model says it.</param>
    /// <param name="receiver">The target, read once, where the delegate is made, a mutable value's copy already made
    /// (<see cref="ValueCopies"/>).</param>
    /// <param name="name">The method's name on its twin.</param>
    /// <param name="context">The conversion.</param>
    internal static JsExpr Bound(ITypeSymbol? type, JsExpr receiver, string name, ConversionContext context)
    {
        if (type is { IsValueType: true })
            return JsExpr.Template($"{{0}}.{name}.bind({{0}})", receiver);
        context.UsedHelpers.Add(Eq.Import);
        // The receiver is read ONCE, as C# reads it when the delegate is made: written twice, a receiver that is a call
        // ran twice (`make().value.bind(make())`, #619). The template binds a part used twice and inlines a plain name.
        return JsExpr.Template($"{Eq.DelegateBound}({{0}}, {{0}}.{name}{(MayBeAStruct(type) ? ", true" : "")})", receiver);
    }

    /// <summary>
    /// The delegate <paramref name="make"/> writes over <paramref name="receiver"/>, one for the receiver and
    /// <paramref name="method"/>, or a delegate of its own where the receiver is a value and where no
    /// <see cref="Signature"/> tells the method. Null where <paramref name="make"/> answers null.
    /// </summary>
    internal static JsExpr? Over(ITypeSymbol? type, IMethodSymbol method, JsExpr receiver, Func<JsExpr, JsExpr?> make,
        ConversionContext context)
    {
        if (type is null or { IsValueType: true } || Signature(method, type) is not { } signature) return make(receiver);
        return make(JsExpr.Identifier(Target)) is { } made ? Over(type, receiver, signature, Target, made, context) : null;
    }

    /// <summary>The delegate <paramref name="made"/> is, over <paramref name="receiver"/>, which it names
    /// <paramref name="holder"/>: one for the receiver and <paramref name="signature"/>.</summary>
    internal static JsExpr Over(ITypeSymbol? type, JsExpr receiver, string signature, string holder, JsExpr made, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        var arguments = new List<JsExpr> { receiver, JsExpr.Literal(JsStringLiteral.Quote(signature)), JsExpr.Arrow(holder, made) };
        if (MayBeAStruct(type)) arguments.Add(JsExpr.Literal("true"));
        return JsExpr.Call(JsExpr.Identifier(Eq.DelegateOf), arguments);
    }

    /// <summary>
    /// The delegate of <c>base.M</c>, <paramref name="made"/>, whose code runs the base's own method over this object: one for
    /// the object and the method, told apart from the group of the virtual one, reached through a name of the base's type. A
    /// struct's base is ValueType, and a struct is boxed each time.
    /// </summary>
    internal static JsExpr OfTheBase(ITypeSymbol? type, IMethodSymbol method, JsExpr made, ConversionContext context) =>
        type is not { SpecialType: SpecialType.System_ValueType } && Signature(method, type) is { } signature
            ? Over(type, JsExpr.This, "base " + signature, "", made, context)
            : made;

    /// <summary>Whether the receiver may be a struct though its type does not say so, which the runtime then asks its twin:
    /// one known by a type parameter no constraint makes a reference (<c>T item</c> where <c>T : IDisposable</c>).</summary>
    private static bool MayBeAStruct(ITypeSymbol? type) => type is ITypeParameterSymbol { IsReferenceType: false };

    /// <summary>The delegate <paramref name="made"/> is of a method with no target: one for <paramref name="signature"/>,
    /// whose code reads nothing of the place that names it.</summary>
    internal static JsExpr OfStatic(string signature, JsExpr made, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.DelegateOfStatic), JsExpr.Literal(JsStringLiteral.Quote(signature)), made);
    }

    /// <summary>
    /// The text that tells <paramref name="method"/> from every other a delegate over one target can be of, or null where
    /// the text cannot: a method of a type argument no text names, <c>Enumerable.Empty&lt;T&gt;</c> in generic code, and one
    /// of an interface's over such a type, <c>IEquatable&lt;T&gt;.Equals</c>, since an object may implement it for two. The
    /// delegate of either is one of its own each time.
    /// <para>
    /// A method's answer, name, type arguments and parameters, an instance's as its closed type declares them:
    /// <c>List&lt;int&gt;.Contains</c> and <c>ICollection&lt;int&gt;.Contains</c> over one list are one method in .NET, which
    /// looks the interface's up on the instance, so the type that declares an instance method is no part of it, and
    /// <c>IEquatable&lt;int&gt;.Equals</c> and <c>IEquatable&lt;string&gt;.Equals</c> over one object are two. It is part of a static method's and an
    /// extension's, which nothing else tells apart, of a record's own <c>Deconstruct</c>, which no other overrides, and of a
    /// member of <c>object</c>'s, whose code the browser writes by the type the receiver is known by.
    /// </para>
    /// </summary>
    /// <param name="method">The method the group names.</param>
    /// <param name="receiver">The type the receiver is known by, or null for a method that has none.</param>
    /// <param name="named">Whether the declaring type is part of it though the method is an instance's: one of a target
    /// the browser holds no value of.</param>
    internal static string? Signature(IMethodSymbol method, ITypeSymbol? receiver = null, bool named = false)
    {
        var written = method.ReducedFrom ?? method;
        var owner = method.IsObjects() ? receiver ?? method.ContainingType
            : written.IsStatic || named ? written.ContainingType
            : written.ExtensionBlockHome();
        if (method.TypeArguments.Any(argument => argument.MentionsTypeParameter()) || owner?.MentionsTypeParameter() == true)
            return null;
        var declared = written.IsStatic ? written.OriginalDefinition : written.ConstructedFrom;
        if (written is { IsStatic: false, ContainingType: { TypeKind: TypeKind.Interface } face } && face.MentionsTypeParameter()
            && declared.Parameters.Select(parameter => parameter.Type).Append(declared.ReturnType).Any(type => type.MentionsTypeParameter()))
            return null;
        // A record's own Deconstruct is not virtual, and a derived record's hides its base's: two methods over one object, which
        // the record each is declared in tells apart. One object is one closed type of it, so its arguments say nothing more.
        if (DeconstructionPattern.IsTheCompilers(written)) owner = written.ContainingType.OriginalDefinition;
        var arguments = method.TypeArguments.Length == 0 ? "" : $"<{string.Join(", ", method.TypeArguments.Select(Name))}>";
        return $"{Name(declared.ReturnType)} {(owner is null ? "" : Name(owner) + ".")}{method.Name}{arguments}"
            + $"({string.Join(", ", declared.Parameters.Select(Passed))})";
    }

    /// <summary>Whether the method is one <c>object</c> declares, or overrides it.</summary>
    private static bool IsObjects(this IMethodSymbol method)
    {
        for (var at = method.OriginalDefinition; at is not null; at = at.OverriddenMethod)
            if (at.ContainingType.SpecialType == SpecialType.System_Object) return true;
        return false;
    }

    private static string Passed(IParameterSymbol parameter) =>
        (parameter.RefKind == RefKind.None ? "" : "ref ") + Name(parameter.Type);

    /// <summary>A type by the name .NET tells it by (<see cref="ObjectCreationStrategy.RuntimeName"/>).</summary>
    private static string Name(ITypeSymbol type) => ObjectCreationStrategy.RuntimeName(type).Replace("global::", "");
}
