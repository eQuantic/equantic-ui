using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A read of a property or a field of a .NET type that every strategy has passed by, which the
/// member-access fallback writes as the member's camelCase name on its receiver. That name answers
/// only where the value the browser holds carries it, and the few members it does are listed here. Any
/// other is EQ2004, as a call of a .NET method that reaches the invocation fallback is: a read and a
/// call name a member alike, and a fence that guards calls and not reads is none.
/// <c>CultureInfo.CurrentCulture.Name</c> went out as <c>CultureInfo.currentCulture.name</c>, and
/// <c>Environment.NewLine</c>, <c>TimeZoneInfo.Local</c> or <c>typeof(T).Name</c> as names nothing
/// defines, each built with no diagnostic and threw or read undefined in the browser (#847).
/// <para>
/// A member a .NET interface declares is not asked: the value read through one may be a type of the
/// app's own, whose twin carries the member by that name.
/// </para>
/// <para>
/// A STATIC of a package's type is the same refusal (#822): the build has no source for the type and the
/// runtime no twin of it, so <c>Status.Label</c> named a class nothing defines, where a call of the same
/// type was refused already.
/// </para>
/// </summary>
internal static class PlatformMemberRead
{
    /// <summary>The scalar members of <c>NumberFormatInfo</c> the culture's data carries by their names.
    /// Only read: a write would change the culture every formatter of the page reads. Declared before
    /// <see cref="CarriedByName"/>, which reads it as the type is initialized.</summary>
    private static readonly string[] NumberFormatMembers =
    [
        "NumberDecimalSeparator", "NumberGroupSeparator", "NumberDecimalDigits", "NumberNegativePattern",
        "NegativeSign", "PositiveSign",
        "CurrencySymbol", "CurrencyDecimalSeparator", "CurrencyGroupSeparator", "CurrencyDecimalDigits",
        "CurrencyPositivePattern", "CurrencyNegativePattern",
        "PercentSymbol", "PercentDecimalSeparator", "PercentGroupSeparator", "PercentDecimalDigits",
        "PercentPositivePattern", "PercentNegativePattern", "PerMilleSymbol",
        "PositiveInfinitySymbol", "NegativeInfinitySymbol",
    ];

    /// <summary>The members of <c>DateTimeFormatInfo</c> the culture's data carries by their names, read only, as the
    /// number format's are. Declared before <see cref="CarriedByName"/>, which reads it as the type is initialized.</summary>
    private static readonly string[] DateTimeFormatMembers = ["DateSeparator", "TimeSeparator"];

    /// <summary>The members of <c>TextInfo</c> the culture's data carries by their names, read only: the list
    /// separator, which is the culture's own answer and not its decimal separator's. Declared before
    /// <see cref="CarriedByName"/>, which reads it as the type is initialized.</summary>
    private static readonly string[] TextInfoMembers = ["ListSeparator"];

    /// <summary>
    /// The members the browser reads by their own name, each by the type that declares it first (an
    /// override is its root's), with what carries it.
    /// </summary>
    private static readonly HashSet<(string Type, string Member)> CarriedByName =
    [
        // JavaScript's own length: a string, and an array, which a span is too.
        ("System.String", "Length"),
        ("System.Array", "Length"),
        ("System.Span`1", "Length"),
        ("System.ReadOnlySpan`1", "Length"),
        // What an exception's twin was handed, which utils/exceptions.ts carries by these names (#558).
        ("System.Exception", "Message"),
        ("System.Exception", "InnerException"),
        ("System.ArgumentException", "ParamName"),
        ("System.ArgumentOutOfRangeException", "ActualValue"),
        ("System.ObjectDisposedException", "ObjectName"),
        ("System.TypeInitializationException", "TypeName"),
        ("System.AggregateException", "InnerExceptions"),
        // The runtime's Decimal, whose scale is the one .NET keeps (DecimalConformanceTests).
        ("System.Decimal", "Scale"),
        // The pair a dictionary yields, which $eq.collections.pair makes.
        ("System.Collections.Generic.KeyValuePair`2", "Key"),
        ("System.Collections.Generic.KeyValuePair`2", "Value"),
        // A culture's number format, which travels under .NET's names (utils/culture.ts, #1765): its
        // scalars. Not its group sizes, which .NET hands out as a copy and the browser would hand out as
        // the culture's own array, nor NaNSymbol, whose twin name is not the one the data carries.
        .. NumberFormatMembers.Select(member => ("System.Globalization.NumberFormatInfo", member)),
        // And its date and time format's separators, which a mask's `/` and `:` stand for (#1969). Its patterns and
        // names travel too, under other shapes than .NET's (an array where .NET hands out a copy), and are not read.
        .. DateTimeFormatMembers.Select(member => ("System.Globalization.DateTimeFormatInfo", member)),
        // And its text info's list separator, which a formula's arguments are typed with.
        .. TextInfoMembers.Select(member => ("System.Globalization.TextInfo", member)),
    ];


    /// <summary>
    /// Reports EQ2004 and answers true when <paramref name="symbol"/>, read at <paramref name="node"/>,
    /// is a property or a field of a .NET type that no value in the browser carries by its name. A chain
    /// is refused once, at its first such member (<c>CultureInfo.CurrentCulture</c> in
    /// <c>CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator</c>), through <c>?.</c> as
    /// through <c>.</c>: what is read from a refused read is the same refusal. A receiver is converted
    /// before what is read from it, so it has been refused, or not, by then; one a strategy translated
    /// (an indexer, <c>Nullable&lt;T&gt;.Value</c>) was not, and a read made on it is asked as any
    /// other. The report is placed at the in-tree read, which a <c>?.</c> tail stands for after it is
    /// rebuilt.
    /// </summary>
    internal static bool ReportIfUntranslated(ISymbol? symbol, SyntaxNode node, ConversionContext context)
    {
        if (IsFromRefusedRead(node, context)) return false;
        var written = !NothingCarries(symbol);
        if (written && !(IsWritten(node) && IsReadOnlyCarried(symbol))) return false;

        var read = context.SemanticHelper.Original(node);
        context.RefusedReads.Add(read);
        if (written)
        {
            context.Report(read, ConversionSeverity.Error, "EQ2004",
                $"'{symbol!.ContainingType.ToDisplayString()}.{symbol.Name}' is read in the browser and never written: "
                + "the culture's format is the object every formatter of the page reads.");
            return true;
        }
        context.Report(read, ConversionSeverity.Error, "EQ2004", symbol!.ContainingType.IsPackages()
            ? $"'{symbol.ContainingType.ToDisplayString()}.{symbol.Name}' has no JavaScript translation: "
                + $"{symbol.ContainingType.PackageReason()}, so the read would name a class nothing defines. "
                + TwinlessTypeExtensions.PackageRemedy
            : $"'{symbol.ContainingType.ToDisplayString()}.{symbol.Name}' has no JavaScript translation: no value the "
            + "browser holds carries it, so the read would name a member nothing defines. Read it in a "
            + "[ServerAction] and hand the browser its answer, or — if the class this read sits in only "
            + "ever runs on the server — mark THAT class [ServerOnly] so no module is emitted for it.");
        return true;
    }

    /// <summary>
    /// Reports EQ2004 and answers true where <paramref name="node"/> reads or calls a STATIC of a package's type:
    /// a property, a field or an ordinary method, through its type's name, an alias or <c>using static</c>. The
    /// dispatcher asks it before any strategy (<c>CSharpToJsConverter.ConvertIr</c>), so it is the one place
    /// deciding: a strategy that claims a node by its spelling (the numeric constants, an instant's statics,
    /// <c>string.Empty</c>, the member access's <c>Guid.Empty</c>) wrote a package's static reached through an
    /// alias named like the platform type as that type's member (#964). The model alone is asked. A constant and
    /// an enum's member are their values, which the strategies write, an icon pack's glyph is its data (#2594),
    /// the class builder's functions are the runtime's (#2552), and an extension is the call fence's.
    /// A refusal is recorded where it is told, a call's here and a read's by <see cref="ReportIfUntranslated"/>,
    /// so a chain rooted in it is told once, at its root: <c>Status.Make().GetType()</c> told
    /// <c>object.GetType</c> again (Copilot's third review of #964).
    /// </summary>
    internal static bool ReportIfPackageStatic(ExpressionSyntax node, ConversionContext context)
    {
        if (node is InvocationExpressionSyntax call)
        {
            if (context.SemanticHelper.GetSymbol(call) is not IMethodSymbol
                {
                    IsStatic: true, MethodKind: MethodKind.Ordinary, IsExtensionMethod: false, ContainingType: { } owner,
                } method
                || !owner.IsPackages() || UI.RuntimeUtilityStrategy.Writes(method))
                return false;
            RecordRefused(call, context);
            context.Report(call, ConversionSeverity.Error, "EQ2004",
                $"'{owner.ToDisplayString()}.{method.Name}' has no JavaScript translation: {owner.PackageReason()}. "
                + TwinlessTypeExtensions.PackageRemedy);
            return true;
        }
        if (node is not (MemberAccessExpressionSyntax or IdentifierNameSyntax)) return false;
        // The name a member access, a call or a ?. binding stands on is part of that node.
        if (node.Parent is MemberAccessExpressionSyntax access && access.Name == node) return false;
        if (node.Parent is InvocationExpressionSyntax invocation && invocation.Expression == node) return false;
        if (node.Parent is MemberBindingExpressionSyntax) return false;
        var symbol = context.SemanticHelper.GetSymbol(node);
        return symbol is IPropertySymbol { IsStatic: true } or IFieldSymbol { IsStatic: true, HasConstantValue: false }
            && symbol.ContainingType.IsPackages()
            && !(node is MemberAccessExpressionSyntax glyph && Expressions.InlinedConstantStrategy.IsInlinedGlyph(glyph, context))
            && ReportIfUntranslated(symbol, node, context);
    }

    /// <summary>Whether a member carried by its name is carried for reading only: a culture's number
    /// format, its date and time format and its text info, whose objects every reader of the page shares.</summary>
    private static bool IsReadOnlyCarried(ISymbol? symbol) =>
        symbol is IPropertySymbol
        && Root(symbol).Type is "System.Globalization.NumberFormatInfo" or "System.Globalization.DateTimeFormatInfo" or "System.Globalization.TextInfo";

    /// <summary>Whether <paramref name="node"/> is written: the left of an assignment, simple or compound,
    /// the operand of an increment or a decrement, or an argument passed by <c>ref</c> or <c>out</c>, never by
    /// <c>in</c>.</summary>
    private static bool IsWritten(SyntaxNode node)
    {
        var place = node;
        while (place.Parent is ParenthesizedExpressionSyntax) place = place.Parent;
        return place.Parent switch
        {
            AssignmentExpressionSyntax assignment => assignment.Left == place,
            PrefixUnaryExpressionSyntax unary => unary.IsKind(SyntaxKind.PreIncrementExpression)
                || unary.IsKind(SyntaxKind.PreDecrementExpression),
            PostfixUnaryExpressionSyntax unary => unary.IsKind(SyntaxKind.PostIncrementExpression)
                || unary.IsKind(SyntaxKind.PostDecrementExpression),
            // `in` passes a read-only reference: a read.
            ArgumentSyntax argument => argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword)
                || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword),
            _ => false,
        };
    }

    internal static bool IsFromRefusedRead(SyntaxNode node, ConversionContext context)
    {
        var read = context.SemanticHelper.Original(node);
        if (ReceiverOf(read) is not { } receiver || !context.RefusedReads.Contains(receiver))
            return false;
        // Read or called from a refused read, and so refused with it, whatever it is: what is read or
        // called from it next is too.
        context.RefusedReads.Add(read);
        return true;
    }

    internal static void RecordRefused(SyntaxNode node, ConversionContext context) =>
        context.RefusedReads.Add(context.SemanticHelper.Original(node));

    /// <summary>Whether <paramref name="symbol"/> is a property or a field of a .NET class or struct
    /// that the browser does not carry by its name, or a static one of a package's type, whatever kind of
    /// type declares it, which has no twin and no module to carry it (#822), or an untranslated method group
    /// of <c>object</c> (<c>GetType</c>, <c>MemberwiseClone</c>). A member a .NET interface declares is not
    /// asked (above), and a package interface's static was let through with it, written as `IStatus.label`
    /// (Copilot's second review of #958). A value of a package's type reaches the browser only as the data
    /// the server sends, whose members it reads by name.</summary>
    private static bool NothingCarries(ISymbol? symbol) =>
        symbol switch
        {
            IPropertySymbol or IFieldSymbol =>
                symbol.ContainingType is { } declaring
                && !symbol.Locations.Any(location => location.IsInSource)
                && (BoundaryShape.IsPlatform(declaring)
                    ? declaring.TypeKind != TypeKind.Interface && !CarriedByName.Contains(Root(symbol))
                    : symbol.IsStatic && declaring.IsPackages()),
            IMethodSymbol { Name: "GetType" or "MemberwiseClone", ContainingType.SpecialType: SpecialType.System_Object } => true,
            _ => false,
        };

    /// <summary>
    /// What a read or a call is made on, its parentheses and a <c>!</c> looked through: the left of a
    /// <c>.</c>, and for a <c>?.</c> binding the receiver of the conditional access whose tail holds it.
    /// Not the nearest conditional access: <c>a?.B?.C</c> is <c>a?.(.B?.C)</c>, and <c>.B</c> is the inner
    /// one's receiver, not part of its tail.
    /// </summary>
    private static SyntaxNode? ReceiverOf(SyntaxNode read) => Bare(read switch
    {
        InvocationExpressionSyntax invocation => ReceiverOf(invocation.Expression) as ExpressionSyntax,
        MemberAccessExpressionSyntax access => access.Expression,
        MemberBindingExpressionSyntax binding => binding.Ancestors().OfType<ConditionalAccessExpressionSyntax>()
            .FirstOrDefault(conditional => conditional.WhenNotNull.Span.Contains(binding.Span))?.Expression,
        _ => null,
    });

    private static ExpressionSyntax? Bare(ExpressionSyntax? expression) => expression switch
    {
        ParenthesizedExpressionSyntax parenthesized => Bare(parenthesized.Expression),
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed => Bare(suppressed.Operand),
        _ => expression,
    };

    /// <summary>The type that declares the member first, by its metadata name, and the member's name.</summary>
    private static (string Type, string Member) Root(ISymbol symbol)
    {
        var root = symbol;
        while (root is IPropertySymbol { OverriddenProperty: { } overridden }) root = overridden;
        var type = root.ContainingType.OriginalDefinition;
        return ($"{type.ContainingNamespace.ToDisplayString()}.{type.MetadataName}", root.Name);
    }
}
