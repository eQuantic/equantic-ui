using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// An explicit conversion to a reference type, <c>(Dog)animal</c>, <c>(string)o</c>, a <c>foreach</c> that names the type of
/// its items and <c>Cast&lt;Dog&gt;()</c>, checked as .NET checks it (#3050): a value of another type throws its
/// <c>InvalidCastException</c>, and null passes. The twin wrote the value alone, so the C# after the cast went on with a value
/// of a type C# had promised it was not.
/// <para>
/// It asks what <c>x is T</c> asks (<see cref="PatternConverter.TypeTest"/>), and lets through what the
/// browser cannot tell: an object with no class of its own, to which <c>x is T</c> says no. Where nothing the
/// browser holds says a value is of the type, an interface with no twin, a class of .NET's the runtime has nothing of or a type
/// parameter, the value passes as it did: the C# tested nothing, so there is nothing to refuse the build for.
/// </para>
/// <para>
/// The runtime's own twins write no check. Their casts are the SDK's, proved under .NET by its suites, and nearly all of them
/// stand under a switch over the node's kind (<c>ChildSlots</c>), which has already asked. A check there would name every class
/// of the vocabulary from the core, which every page downloads.
/// </para>
/// </summary>
internal static class ReferenceCast
{
    /// <summary><paramref name="value"/> checked to be a <paramref name="target"/>, or null where nothing is written.</summary>
    public static JsExpr? Checked(ITypeSymbol? target, JsExpr value, ConversionContext context)
    {
        if (target is null || IsWrittenInTheRuntime(context)) return null;
        // Its type arguments are erased, so an exception over a type parameter has no name of its own to be asked by (EQ2014).
        if (ExceptionTypes.Is(target) && target.MentionsTypeParameter()) return null;
        var name = JsExpr.Literal(JsStringLiteral.Quote(ExceptionTypes.NameOf(target)));
        if (target.SpecialType == SpecialType.System_String)
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.Unbox), value, name, JsExpr.Literal("true"));
        }
        if (PatternConverter.TypeTest(target, ElementFunction.Name, context) is not { } test) return null;
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.CastTo), value, ElementFunction.Of(JsExpr.Opaque(test), context), name);
    }

    /// <summary>Whether the C# being converted is a type's the runtime carries, whose twin is part of what it serves.</summary>
    private static bool IsWrittenInTheRuntime(ConversionContext context) =>
        context.Converting is { } at && context.SemanticHelper.EnclosingType(at) is { } type && type.IsRuntimeProvided();
}
