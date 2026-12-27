using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// Inlines a reference to an external <c>static readonly</c>/<c>const</c> constant whose value is a
/// pure literal or constructor — the write-once ICON PACK contract: <c>LucideIcons.Camera</c> (a
/// <c>IconGlyph</c> field in a pack assembly) transpiles to
/// <c>new IconGlyph('camera', 'M…', 'stroke')</c> AT THE USE SITE. That tree-shakes each pack to the
/// glyphs actually referenced (no giant per-pack JS module) and needs no runtime pack registry —
/// the only import is IconGlyph itself, which the runtime already provides.
///
/// The initializer lives in the PACK's syntax tree (added to the app's compilation as a reference source),
/// so it is converted with the pack tree's own semantic model. A project the app references reads the pack
/// from its assembly, and its glyph's initializer is found in the app's compilation by the member's name
/// (#2594), and is data there: one that names anything but constants would run code of the pack, which has
/// no module. Triggers ONLY when the field's initializer is reachable and side-effect-free; otherwise the
/// fallback member-access applies.
/// <para>
/// A <c>const</c> is written as its value in its C# type (<see cref="ConstantLiteral"/>), reached
/// through its type (<c>decimal.MaxValue</c>) or, for one no twin holds (its type has no source here, or
/// is <c>[ServerOnly]</c>), by its bare name under a <c>using static</c>.
/// </para>
/// </summary>
public class InlinedConstantStrategy : IConversionStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context) => node switch
    {
        MemberAccessExpressionSyntax =>
            TryResolveConstant(node, context, out _) || NativeLimit(node, context) is not null
            || TryResolveInlinable(node, context, out _, out _),
        // `using static LucideIcons;` then a bare `Hand` is the glyph `LucideIcons.Hand` is, of a pack no module is written
        // for (#2688).
        IdentifierNameSyntax name => TryResolveConstant(node, context, out _)
            || name.StandsAlone() && !IsOfTheClassAround(name, context) && TryResolveInlinable(node, context, out _, out _),
        _ => false,
    };

    public string Convert(SyntaxNode node, ConversionContext context)
    {
        // A `const` is a COMPILE-TIME value by definition — inlining it is always faithful, and it
        // is what lets a page default to a constant from an assembly the client bundle never sees
        // (a server-side domain's `PackageStats.LastVerifiedDownloads`, say: emitting the reference
        // would be "PackageStats is not defined" the moment the page renders).
        if (TryResolveConstant(node, context, out var field))
            return ConstantLiteral.Write(field.ConstantValue, field.Type, context)!;

        if (NativeLimit(node, context) is { } limit) return limit;

        if (!TryResolveInlinable(node, context, out var initializer, out var glyphTypeName))
            throw new InvalidOperationException($"'{node}' is neither a constant nor a glyph: CanConvert says which are.");

        var outer = context.InlinedInitializer;
        context.InlinedInitializer = initializer;
        string inlined;
        try
        {
            inlined = context.Converter.ConvertExpressionWithModel(initializer, ModelOf(initializer, context));
        }
        finally
        {
            context.InlinedInitializer = outer;
        }

        // The inlined `new IconGlyph(...)` references a runtime-provided type the COMPONENT never
        // named itself — register it so the emitter adds the import (the same channel UsedHelpers
        // uses for runtime symbols).
        context.UsedHelpers.Add(glyphTypeName);
        return inlined;
    }

    /// <summary>
    /// The `const` field this node reads, when its value has a JavaScript spelling in its C# type
    /// (<see cref="ConstantLiteral"/>). ENUM members are excluded: their member-name string
    /// representation is the wire contract (EnumStrategy owns it), not their ordinal.
    /// </summary>
    private static bool TryResolveConstant(SyntaxNode node, ConversionContext context,
        [NotNullWhen(true)] out IFieldSymbol? field)
    {
        field = context.SemanticModel is null
            ? null
            : ConstantWrittenAsItsValue(node, context.SemanticHelper.GetSymbol(node),
                awayFromItsClass: context.InlinedInitializer?.Contains(node) == true);
        return field is not null;
    }

    /// <summary>
    /// The `const` a read is written as the VALUE of, given the symbol the node binds to: null for
    /// a read that is written as a reference, or as something else.
    /// <para>
    /// This is the whole rule, asked by this strategy and by whoever reads what a declaration names
    /// (<see cref="NamedSourceTypes"/>), so the two cannot disagree: a read written as its value
    /// writes no reference to the type that declares the constant, and names nothing a module has
    /// to import.
    /// </para>
    /// </summary>
    /// <param name="node">The read.</param>
    /// <param name="symbol">What it binds to.</param>
    /// <param name="awayFromItsClass">Whether the read is written outside the class it is in, as a glyph's initializer is
    /// where the glyph is named (<see cref="ConversionContext.InlinedInitializer"/>).</param>
    internal static IFieldSymbol? ConstantWrittenAsItsValue(SyntaxNode node, ISymbol? symbol, bool awayFromItsClass = false)
    {
        if (symbol is not IFieldSymbol
            {
                IsConst: true, HasConstantValue: true, ContainingType: { } owner,
            } constant)
        {
            return null;
        }
        switch (node)
        {
            case MemberAccessExpressionSyntax:
                break;
            // `using static System.Math;` then a bare `PI` reads the constant `Math.PI` reads, so it
            // inlines as that one does: it fell to the rule for the app's own statics and read
            // `Math.pI` (#485). Only a constant no twin holds, since no source here declares it or
            // since its class is `[ServerOnly]`: an app's own, reached by its simple name, stays its
            // twin's static. In a glyph written away from its class it is
            // its value whoever declares it: `new("wave", WavePath)` was a pack's `AcmeIcons.wavePath`,
            // of a class no module declares (#2594).
            case IdentifierNameSyntax name when name.StandsAlone()
                && (awayFromItsClass || !owner.Locations.Any(location => location.IsInSource) || owner.IsKeptOut()):
                break;
            default:
                return null;
        }
        // Track L D2: nothing that lives on a resource-shaped class may inline — the value is
        // per-culture data, and a baked literal is the build machine's language in production.
        // (The generated accessors are PROPERTIES and never reach this field-only path; this
        // guard is the belt for a hand-written const inside a Designer-shaped class, and for
        // whoever widens this strategy to properties one day.)
        if (Services.ResourceClasses.IsResourceClass(owner)) return null;
        if (owner.TypeKind == TypeKind.Enum) return null;

        // EXACTNESS FIRST, in the value's own type: a decimal and a long reach JavaScript as the
        // runtime's Decimal and a BigInt, never as a number. A decimal had no writer at all, so
        // `decimal.MaxValue` emitted `decimal.maxValue` and met a ReferenceError, and a long in a
        // number's range was written as a number (`TimeSpan.TicksPerSecond`), which the first long
        // it met threw on. A FLOAT is the double it is: `float.E` printed as "2.7182817" is read back
        // as 2.7182817000000001, not 2.7182817459106445 (SinglePrecision). A const whose TYPE is an
        // enum is that enum's representation, never the ordinal its value arrives as.
        return ConstantLiteral.Write(constant.ConstantValue, constant.Type) is null ? null : constant;
    }

    /// <summary>Whether a bare name is a member of a class it is written in, or of a base of one, which its twin's static
    /// answers there.</summary>
    private static bool IsOfTheClassAround(SimpleNameSyntax name, ConversionContext context)
    {
        var owner = context.SemanticHelper.GetSymbol(name)?.ContainingType?.OriginalDefinition;
        return context.SemanticHelper.Original(name).Ancestors().OfType<TypeDeclarationSyntax>()
            .Select(declaration => context.SemanticHelper.GetDeclaredSymbol(declaration) as INamedTypeSymbol)
            .Any(around =>
            {
                for (var type = around; type is not null; type = type.BaseType)
                    if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, owner)) return true;
                return false;
            });
    }

    /// <summary>A native integer's limits and size, which are no constants in C# since they depend on the
    /// process, as the 64 bits it has on every target this SDK ships to (#649).</summary>
    private static string? NativeLimit(SyntaxNode node, ConversionContext context) =>
        context.SemanticHelper.GetSymbol(node) is { IsStatic: true, ContainingType.SpecialType: var type, Name: var name }
            ? (type, name) switch
            {
                (SpecialType.System_IntPtr, "MaxValue") => "9223372036854775807n",
                (SpecialType.System_IntPtr, "MinValue") => "(-9223372036854775808n)",
                (SpecialType.System_UIntPtr, "MaxValue") => "18446744073709551615n",
                (SpecialType.System_UIntPtr, "MinValue") or (SpecialType.System_IntPtr or SpecialType.System_UIntPtr, "Zero") => "0n",
                (SpecialType.System_IntPtr or SpecialType.System_UIntPtr, "Size") => "8",
                _ => null,
            }
            : null;

    /// <summary>Whether <paramref name="access"/> is written as the glyph it names, so that it names no class:
    /// what the fence on a package's statics lets through (<see cref="PlatformMemberRead.ReportIfPackageStatic"/>).</summary>
    internal static bool IsInlinedGlyph(MemberAccessExpressionSyntax access, ConversionContext context) =>
        TryResolveInlinable(access, context, out _, out _);

    /// <summary>
    /// Where the app's compilation declares a member this one reads from an assembly. The icon packs' sources are
    /// among the app's trees and in no other compilation, and a project the app references is a compilation of its
    /// own (#624), so the glyph it names has no declaration there. They stay out of it: a type declared in a
    /// compilation's source is one eqc writes a module for, and a pack has none (#2594).
    /// </summary>
    private static SyntaxReference? DeclaredInTheApp(ISymbol member, ConversionContext context) =>
        context.ProjectCompilation?.Assembly.GetTypeByMetadataName(NamedSourceTypes.ClrName(member.ContainingType))
            ?.GetMembers(member.Name).FirstOrDefault(declared => declared.Kind == member.Kind)
            ?.ReadDeclarations().FirstOrDefault();

    /// <summary>The model of <paramref name="initializer"/>'s own file, which a pack's or a referenced project's file has in
    /// the compilation that holds it: the app's, where a referenced project's code names the glyph.</summary>
    private static SemanticModel ModelOf(ExpressionSyntax initializer, ConversionContext context) =>
        context.SemanticModel!.Compilation.ModelOf(initializer.SyntaxTree)
        ?? context.ProjectCompilation?.ModelOf(initializer.SyntaxTree) ?? context.SemanticModel;

    /// <summary>Whether <paramref name="value"/> is a glyph of constants alone, which C# computed when it compiled it.</summary>
    private static bool IsData(ExpressionSyntax value, SemanticModel model)
    {
        if (value is not BaseObjectCreationExpressionSyntax creation) return true;
        var arguments = creation.ArgumentList?.Arguments.Select(argument => argument.Expression) ?? [];
        var set = creation.Initializer?.Expressions.Select(part => (part as AssignmentExpressionSyntax)?.Right ?? part) ?? [];
        return arguments.Concat(set).All(part => model.GetConstantValue(part).HasValue);
    }

    /// <summary>The inlinable initializer for the accessed field, when this is an external constant
    /// of the write-once icon-glyph type with a reachable, side-effect-free value.</summary>
    private static bool TryResolveInlinable(SyntaxNode node, ConversionContext context,
        out ExpressionSyntax initializer, out string glyphTypeName)
    {
        initializer = null!;
        glyphTypeName = null!;

        if (context.SemanticModel is null) return false;
        // A FIELD or a PROPERTY — the rule was always about the VALUE, not about which kind of
        // member holds it, and the distinction turned out to matter for a reason far from here: a
        // pack of 16,284 `static readonly` fields is one static constructor, so the IL trimmer
        // cannot drop the 16,279 an app never names and a native bundle carries 14.5 MB to draw
        // five glyphs (measured). Expression-bodied properties are 16,284 separate method bodies,
        // which the trimmer removes one by one — the whole pack assembly disappears from the
        // publish. That shape only works if inlining follows it here.
        var member = context.SemanticHelper.GetSymbol(node);
        ITypeSymbol? memberType = member switch
        {
            // One the app may assign holds what it was last given, not what it was declared with.
            IFieldSymbol { IsStatic: true, IsReadOnly: true } f => f.Type,
            IPropertySymbol { IsStatic: true, GetMethod: not null } p => p.Type,
            _ => null,
        };
        if (memberType is not INamedTypeSymbol fieldType || member is null) return false;

        // Track L D2: same belt as TryResolveConstant — resource-shaped owners never inline.
        if (Services.ResourceClasses.IsResourceClass(member.ContainingType)) return false;

        // Scoped to the write-once IconGlyph contract (the concrete, safe case). The type check is
        // by fully-qualified name so only the real Primitives type triggers.
        if (fieldType.Name != "IconGlyph"
            || fieldType.ContainingNamespace?.ToDisplayString() != "eQuantic.UI.Primitives")
        {
            return false;
        }

        // The value must be reachable AS C# SYNTAX, which is why a pack has to enter the
        // compilation as SOURCE (a reference-source tree) rather than as a plain assembly
        // reference. Metadata is not empty here — the IL of a field initializer and of a property
        // getter are both in it — but this strategy converts a syntax node, and
        // DeclaringSyntaxReferences has nothing to give for a type that arrived compiled.
        var here = member.ReadDeclarations().FirstOrDefault();
        var declaration = (here ?? DeclaredInTheApp(member, context))?.GetSyntax();
        var value = declaration switch
        {
            VariableDeclaratorSyntax { Initializer.Value: { } initialized } => initialized,
            // `public static IconGlyph X => new("x", "M…");` — one expression, no accessor body,
            // which is exactly as side-effect-free as the field initializer it replaces.
            PropertyDeclarationSyntax { ExpressionBody.Expression: { } bodied } => bodied,
            _ => null,
        };
        if (value is null) return false;

        // Side-effect-free values only: a constructor of the glyph, or a literal.
        if (value is not (ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax
            or LiteralExpressionSyntax))
        {
            return false;
        }

        // A pack read from its assembly has no module here for the rest of what a value may call, so its glyph is
        // its data or it is the pack's to compute, which the fence refuses as any member of a package (#2594).
        if (here is null && !IsData(value, ModelOf(value, context))) return false;

        initializer = value;
        glyphTypeName = fieldType.Name;
        return true;
    }

    public int Priority => 25; // Above MemberAccessStrategy (0) and the value-type member specializers.
}
