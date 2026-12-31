using System.Linq;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// A bare name. The symbol decides what it reaches: a local/parameter/range variable is the name
/// itself, an instance member is <c>this.member</c> (a method group additionally <c>.bind(this)</c>),
/// a static member goes through its class, a local function is the <c>const</c> beside the caller.
/// Without a symbol the shape decides — a leading underscore or a capital reads as a member — which
/// is legal exactly where guessing is (see <c>ConversionContext.CanGuess</c>).
/// <para>
/// A generic method's group written with its type arguments, <c>Func&lt;int, int&gt; f = Pick&lt;int&gt;</c>, is the
/// same group its plain name is, with the arguments erased: it goes where <c>f = Pick</c> goes. Read as a type's name
/// (<see cref="GenericNameStrategy"/>), it was written <c>Pick</c>, a name no module declares (#2563).
/// </para>
/// </summary>
public class IdentifierStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is IdentifierNameSyntax
            || node is GenericNameSyntax generic
                && context.SemanticHelper.GetSymbol(generic) is IMethodSymbol { MethodKind: not MethodKind.LocalFunction };
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var identifier = (SimpleNameSyntax)node;
        // ValueText strips the verbatim-identifier @ (C# `@checked` → JS `checked` — not reserved there).
        var name = identifier.Identifier.ValueText;

        // Priority: Semantic Check > String Check (Fallback)
        var symbol = context.SemanticHelper.GetSymbol(identifier);

        // A type the build writes no module for, named here: `Vault.Key()` reaches `Vault` through this
        // name, and a top-level [ServerOnly] class of the app's was written as a class nothing wrote
        // (#823), where a nested one was refused already (#584).
        if (symbol is INamedTypeSymbol keptOut && keptOut.ReportIfKeptOut(identifier, context))
            return JsExpr.Identifier("undefined");

        // `T.Zero`: a type parameter stands where an expression goes only to reach a static of its argument's (#2655).
        if (symbol is ITypeParameterSymbol && identifier.Parent is MemberAccessExpressionSyntax through && through.Expression == identifier
            && ClosedStatics.RefusedThrough(context.SemanticHelper.GetSymbol(through.Name), identifier, context))
            return JsExpr.Identifier("undefined");

        // A nested type of the app's is its twin, named by its owner (#584): `Ops` inside Calc is
        // `Calc$Ops`, which a top-level `Ops` can never be.
        if (symbol is INamedTypeSymbol nested && nested.RenamedTwin() is not null)
            return JsExpr.Identifier(nested.IntroduceTwin(context));

        // A type named through a using alias is written by its own name and imported by it, as through its
        // namespace (#625): `using F = Falei.Web.Portal.Fold;` then `F.Text(1)` wrote `F.text(1)`, a name
        // nothing defines. A name that differs from the type's own is only ever an alias, and so is a bare name
        // that binds a generic type (`using Cache = Shelf.Cache<int>;`), whose own spelling writes its arguments. An
        // interface is always asked, since the static it is named for may be a base interface's (#2655).
        if (symbol is INamedTypeSymbol aliased && (aliased.Name != name || aliased.IsGenericType || aliased.TypeKind == TypeKind.Interface)
            && TypeReceiver.Of(aliased, identifier, context) is { } written)
            return written;

        // If it's a type symbol, return as is (to allow EnumStrategy to work), a write of the type (#830).
        if (symbol is ITypeSymbol type)
        {
            context.WrittenTwins.Wrote(type, name);
            return JsExpr.Identifier(name);
        }

        if (context.SemanticHelper.IsSystemConsole(symbol)) return JsExpr.Identifier("console");
        if (context.SemanticModel == null && name == "Console") return JsExpr.Identifier("console");

        // Is this identifier the `.Name` side of `other.Member`? Then the receiver already
        // qualifies it, and only the member name is emitted.
        var isMemberName = identifier.Parent is MemberAccessExpressionSyntax access && access.Name == identifier;

        // Resolve member access prefix (this.) using semantic model
        if (symbol != null)
        {
            // A `ref` or an `out` parameter is a reference to the caller's variable, which its name stands for
            // (VariableReference). A primary constructor's is bound under the camel-cased name of its parameters.
            if (VariableReference.Is(symbol))
                return VariableReference.Variable((symbol.IsPrimaryConstructorParameter() ? name.ToCamelCase() : name).ToJsIdentifier());

            // A LOCAL is a local, whatever it is called. The heuristics at the bottom read a leading
            // underscore as a field — a fair guess with no model, and a WRONG answer with one: a
            // generated `var _password = form.Add(…)` came back as `this._password`, which inside a
            // static method is undefined and throws on the first use.
            // A primary-constructor PARAMETER is excluded on purpose: C# 12 lets an instance member
            // read one, and there it behaves like a field (handled below). The name still goes
            // through the JS-identifier rename, or a local called `new` would emit `new`.
            if (symbol.Kind is SymbolKind.Local or SymbolKind.RangeVariable
                || (symbol.Kind == SymbolKind.Parameter && !symbol.IsPrimaryConstructorParameter()))
                return JsExpr.Identifier(name.ToJsIdentifier());

            // A LOCAL FUNCTION is a function in SCOPE, not a member — whatever its containing type
            // says. It compiles to a `const` arrow beside the code that calls it, so a reference to
            // it is the name: `this.row` reads it off an object that never had it, and the `.bind`
            // below then throws on `undefined` where the C# ran perfectly. Only the browser sees it
            // (the server runs the C#), which is the worst place for a difference to live.
            // InvocationStrategy already excludes local functions on three paths; this is the fourth.
            // The name is the one its declaration takes, renamed where the member holds it already.
            // Handed on, it is one delegate for the place it is written at (WrittenFunction).
            if (symbol is IMethodSymbol { MethodKind: MethodKind.LocalFunction } localFunction)
                return WrittenFunction.Handed(identifier, localFunction, LocalFunctionName.Of(localFunction), context);

            // A static event is one of them: `Rang?.Invoke(n)` and `Rang += h` read the class, where an instance member and
            // a default of an interface read `this.rang`, which no subscription by the type's name reaches (#2701).
            if (symbol.Kind == SymbolKind.Field || symbol.Kind == SymbolKind.Property || symbol.Kind == SymbolKind.Method
                || symbol is IEventSymbol { IsStatic: true })
            {
                // A STATIC member is reached through the class, not the instance: a bare `Items` reference
                // to `static Items` on `Widget` must emit `Widget.items`, never `this.items` (which the
                // uppercase fallback below would otherwise produce, leaving the value undefined at runtime).
                // This holds for a static METHOD passed as a delegate too (`onPressed: Helper` → the method
                // group `Widget.helper`; no `.bind`, statics have no receiver).
                if (symbol.IsStatic && symbol.ContainingType != null)
                {
                    // A method GROUP names the symbol without calling it — `Func<…> f = Usable` emits
                    // `FaceName.usable` just as a call would, and fails at hydration just as hard.
                    // Refused, it is written as nothing more: a platform member reached bare would
                    // otherwise be told again as untranslatable (EQ2004) beside it (#816).
                    if (symbol.ReportIfHostOnly(identifier, context)) return JsExpr.Literal("undefined");

                    // An enum's member reached bare (`using static`) is the member, as its qualified
                    // spelling is: it was `Level.high`, a member of a class nothing defines (#485).
                    if (!isMemberName && symbol is IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum } enumMember)
                        return JsExpr.Literal(Types.EnumStrategy.MemberLiteral(enumMember));

                    // A .NET type's member reached bare goes where its qualified spelling goes (#556),
                    // and one that spelling does not translate either has no translation: the
                    // class-static rule below is for the types the transpiler EMITS (#485).
                    if (!isMemberName && symbol.AsQualified(identifier, context) is { } qualified) return qualified;
                    if (!isMemberName && symbol.ReportIfPlatformReachedBare(identifier, context))
                        return JsExpr.Literal("undefined");
                    // A method or a constant of a static class that crosses as functions is its function (#2196).
                    if (!isMemberName && symbol is IMethodSymbol { ReducedFrom: null } or IFieldSymbol && symbol.HasFunction(context))
                        return symbol.Reach(context);
                    var staticName = Named(symbol, name);
                    if (isMemberName) return JsExpr.Identifier(staticName);
                    // A static generic class's statics are its closed type's (#1855): `this` in its own code, a
                    // method group bound to it, since its body reads `this` too.
                    if (ClosedStatics.Home(symbol.ContainingType, symbol, identifier, context) is { } closed)
                    {
                        if (symbol is not IMethodSymbol) return JsExpr.Member(closed, staticName);
                        context.UsedHelpers.Add(Eq.Import);
                        return JsExpr.Template($"{Eq.DelegateBound}({{0}}, {{0}}.{staticName})", closed);
                    }
                    return JsExpr.Member(JsExpr.Identifier(StaticHome(symbol.ContainingType, context)), staticName);
                }

                // If it's a member of the current class and not static, add 'this.'. A field is read in
                // its slot, which moves a case apart from another member (FieldSlotExtensions, #396).
                if (!symbol.IsStatic && symbol.ContainingType != null)
                {
                    var slot = symbol is IFieldSymbol field ? field.TwinSlot()
                        : PropertyStore.WrittenWithNoSetter(symbol, identifier) ?? Named(symbol, name);
                    if (isMemberName) return JsExpr.Identifier(slot);

                    // A bare member is `this.` its name, and the fence answers it as it answers
                    // `this.name` (MemberAccessStrategy). A [ServerOnly] method's bare group was written
                    // as `this.read.bind(this)` on a twin that leaves `read` out, and a bare group of a
                    // virtual a subclass keeps on the server was never asked as the contract it is
                    // (Copilot's review of #944). Through the type `this` is, as the bound tree names it:
                    // a contract is asked of the types that can be it, and a member a host-only base
                    // declares stays free in a type that crosses, as `pressable.Child` does.
                    if (symbol.ReportIfHostOnly(identifier, context,
                            (context.SemanticHelper.GetOperation(identifier) as IMemberReferenceOperation)?.Instance?.Type))
                        return JsExpr.Literal("undefined");

                    var member = JsExpr.ThisMember(slot);

                    // A method REFERENCE (not being called) is a method group: bind it to the instance.
                    if (symbol is IMethodSymbol methodSymbol)
                    {
                        var isDirectInvocation = identifier.Parent is InvocationExpressionSyntax invocation &&
                                              invocation.Expression == identifier;
                        // Over a copy of a mutable value's `this`, as C# boxes the receiver when it makes
                        // the delegate (ValueCopies.Captured).
                        if (!isDirectInvocation)
                        {
                            if (PlatformMemberRead.ReportIfUntranslated(symbol, identifier, context))
                                return JsExpr.Literal("undefined");
                            var self = (context.SemanticHelper.GetOperation(identifier) as IMethodReferenceOperation)?.Instance?.Type;
                            if (methodSymbol is { Name: "Equals", Parameters.Length: 1, ContainingType.SpecialType: SpecialType.System_Object }
                                && !TwinMethodName.HoldsANameOfItsOwn(methodSymbol))
                            {
                                context.UsedHelpers.Add(Eq.Import);
                                return DelegateIdentity.Over(self, methodSymbol, JsExpr.This, held =>
                                    JsExpr.Call(JsExpr.Identifier(Eq.EqualsGroup), held, JsExpr.Identifier(Eq.SameItem)), context)!;
                            }
                            return DelegateIdentity.Bound(self, ValueCopies.Captured(self, JsExpr.This, context), slot, context);
                        }
                    }

                    // A getter that writes its value runs on a copy in a member that may not write it, as a method does (#2857).
                    return symbol is IPropertySymbol && ValueCopies.IsMutableValue(symbol.ContainingType)
                        ? ValueCopies.OnACopyOfThis(identifier, member, context)
                        : member;
                }
            }

            // C# 12 primary-constructor parameter captured in an instance member (e.g. referenced in Build):
            // it behaves like an instance field, so emit `this.<name>`. Where the constructor runs its
            // initializers and its base clause, it may be the parameter itself (ConstructorPhase), named as the
            // constructor names it: a legal JavaScript name too, since a parameter `class` does not parse where
            // `this.class` does.
            if (symbol.IsPrimaryConstructorParameter())
            {
                if (isMemberName) return JsExpr.Identifier(name.ToCamelCase());
                return ReadsTheParameterItself((IParameterSymbol)symbol, context)
                    ? JsExpr.Identifier(name.ToCamelCase().ToJsIdentifier())
                    : JsExpr.ThisMember(((IParameterSymbol)symbol).HeldSlot());
            }
        }

        // With no model to ask, a name can still be a local function a block around it declares,
        // which C# finds before any member: its declaration's name, not a guessed `this.<name>`.
        if (symbol == null && !isMemberName && LocalFunctionName.InScope(identifier, name) is { } local)
            return JsExpr.Identifier(LocalFunctionName.Of(local, context));

        // ...and so is a local or a parameter of a scope around it, which the heuristics below would
        // read as a member for its capital: `int Component = 4; return Component;` came out as
        // `this.component` (Copilot's review of #399).
        if (symbol == null && !isMemberName && LocalFunctionName.IsBoundAt(identifier, name))
            return JsExpr.Identifier(name.ToJsIdentifier());

        // A source-directory scan can prove that an otherwise-unbound PascalCase receiver is a
        // top-level static/runtime type. Preserve the type name so the emitter can route its import;
        // do not turn it into an instance member purely by casing.
        var isReceiver = (identifier.Parent as MemberAccessExpressionSyntax)?.Expression == identifier;
        if (isReceiver && context.CanGuess(identifier) && context.IsFallbackTypeReceiver(name))
            return JsExpr.Identifier(name);

        // Fallback Heuristics
        if (name.StartsWith("_"))
        {
            return JsExpr.ThisMember(name);
        }

        // If it starts with Uppercase and not obviously a local/param, it's likely a property
        if (char.IsUpper(name[0]))
        {
            return isMemberName
                ? JsExpr.Identifier(name.ToCamelCase())
                : JsExpr.ThisMember(name.ToCamelCase());
        }

        return JsExpr.Identifier(name.ToJsIdentifier());
    }

    /// <summary>Whether code the constructor runs reads a primary constructor's parameter itself rather than the
    /// state the instance holds it in (<see cref="ConstructorPhase"/>).</summary>
    private static bool ReadsTheParameterItself(IParameterSymbol parameter, ConversionContext context) => context.Constructing switch
    {
        ConstructorPhase.None => false,
        ConstructorPhase.BeforeTheBase => true,
        _ => !parameter.IsHeldByItsInstance(context.SemanticModel),
    };

    /// <summary>The name a member holds on its twin: a method's own, which one that hides a member has of
    /// its own (#563), a field's slot (<see cref="FieldSlotExtensions"/>), and any other member's
    /// camelCased.</summary>
    private static string Named(ISymbol symbol, string name) => symbol switch
    {
        IMethodSymbol method => TwinMethodName.Of(method, name),
        // A static field in its slot, which moves a case apart from a static member of its name (#1175).
        IFieldSymbol field => field.TwinSlot(),
        _ => name.ToCamelCase(),
    };

    public int Priority => 10;

    /// <summary>The twin a static member reached bare lives on: its type's, named by its owner where it is
    /// nested (#584), and imported where it is another type's, as an owner's static read from inside a
    /// nested type is.</summary>
    private static string StaticHome(INamedTypeSymbol type, ConversionContext context) =>
        type.Locations.Any(location => location.IsInSource) ? type.IntroduceTwin(context) : type.TwinReference();

}
