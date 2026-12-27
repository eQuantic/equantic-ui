using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;
using eQuantic.UI.Compiler.CodeGen.Strategies.Types;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The zero of a type parameter (#2961). C# decides <c>default(T)</c>, a slot of <c>new T[n]</c> and a field nobody assigned
/// by the type argument, which JavaScript carries no trace of: <c>Make&lt;int&gt;(3)</c> answered three nulls, and an
/// <c>out T</c> set to <c>default</c> handed back a struct that was not there. Whoever knows the argument gives its zero:
/// <list type="bullet">
/// <item>a FUNCTION takes it from its caller, in front of its parameters, as a function that makes one, since a struct's zero is
/// an object and each slot has its own: <c>Zeros.make(() => 0, 3)</c>. Only one whose body asks for it, itself or through a
/// function it calls, takes one, except where a call cannot know which body runs (a virtual method, an interface's): each of
/// those takes every one it could ask for, so they all agree;</item>
/// <item>an INSTANCE of a generic type answers its own, <c>this.$zeroOfRingT()</c>, as its closed type's class was made with
/// (<c>$eq.closed</c>), where its constructor, its initializers and its methods all reach it. A type derived from a closed one
/// answers for its base;</item>
/// <item>a STATIC of a type that keeps its statics per closed type (<see cref="ClosedStatics"/>) reads the closed type's.</item>
/// </list>
/// <para>
/// A static field or property of a generic type that is not static is one for every closed type on the twin, so nothing says
/// whose zero it asks for. It holds null, as every reference type's zero is, and is refused where it is reached through a
/// type argument that is a value (<see cref="Refuse"/>).
/// </para>
/// </summary>
internal static class TypeParameterZeros
{
    private static readonly ConditionalWeakTable<Compilation, Zeros> Read = new();

    /// <summary>What the browser's code of a type parameter known only at run time holds where C# tells no zero apart: null,
    /// which every reference type's is.</summary>
    public const string Null = "null";

    /// <summary>The type parameters <paramref name="member"/>, a method or a property of an extension block, takes the zero of from
    /// the code that reaches it, in the order it takes them.</summary>
    public static IReadOnlyList<ITypeParameterSymbol> TakenBy(ISymbol? member, Compilation? compilation)
    {
        if (member is null || compilation is null) return [];
        var declared = Declared(member);
        if (declared.DeclaringSyntaxReferences.Length == 0) return [];
        var given = GivenTo(declared).Where(MayBeAValue).ToList();
        if (given.Count == 0) return [];
        var zeros = Read.GetValue(compilation, static c => new Zeros(c));
        if (declared is IMethodSymbol function && zeros.AnswersForOutside(function)) return [];
        return [.. given.Where(parameter => zeros.Asks(declared, parameter))];
    }

    /// <summary>The type parameters of <paramref name="type"/>, and of the types it is declared in, whose zero its instances ask
    /// for, or its statics where each closed type has its own.</summary>
    public static IReadOnlyList<ITypeParameterSymbol> AskedBy(INamedTypeSymbol? type, Compilation? compilation)
    {
        if (type is not { IsGenericType: true } || compilation is null || type.OriginalDefinition.DeclaringSyntaxReferences.Length == 0) return [];
        var declared = type.OriginalDefinition;
        var zeros = Read.GetValue(compilation, static c => new Zeros(c));
        return [.. ParametersOf(declared).Where(parameter => MayBeAValue(parameter) && zeros.Asks(declared, parameter))];
    }

    /// <summary>The zero of <paramref name="parameter"/> where the code being converted reads it, or null where it holds none
    /// but null.</summary>
    public static string? At(ITypeParameterSymbol parameter, ConversionContext context)
    {
        if (!MayBeAValue(parameter)) return null;
        var asked = parameter.OriginalDefinition;
        // Whoever asks says where. One that did not would answer a null in silence.
        if (context.Converting is not { } converting)
            return asked.ReadDeclarations() is [var declared, ..] ? Unforeseen(asked, declared.GetSyntax(), context) : null;
        var at = context.SemanticHelper.Original(converting);
        if (asked.DeclaringMethod is { } method) return Taken(method, asked, at, context);
        if (Around(at, context) is not { } around) return null;
        if (GivenTo(around.Member).Contains(asked, SymbolEqualityComparer.Default))
            return Taken(around.Member, asked, at, context);
        var type = around.Member as INamedTypeSymbol ?? around.Member.ContainingType;
        if (around.Member.IsStatic && around.Member is not INamedTypeSymbol && !type.KeepsPerClosure()) return null;
        if (!Foreseen(AskedBy(type.OriginalDefinition, context.Converter.Compilation), asked, at, context)) return null;
        // What a constructor hands its base, what a member starts from over one, and a parameter's default run before there is a `this`.
        var before = context.Constructing switch { ConstructorPhase.BeforeTheBase => true, ConstructorPhase.OnTheInstance => false, _ => around.BeforeThis };
        return $"{(before ? "new.target.prototype" : "this")}.{NameOn(asked)}()";
    }

    /// <summary>What a call of <paramref name="called"/>, or a read of an extension block's property, hands in front of its receiver
    /// and its arguments: the zero of each type argument it takes.</summary>
    public static IReadOnlyList<JsExpr> Handed(ISymbol? called, ConversionContext context) =>
        [.. TakenBy(called, context.Converter.Compilation).Select(parameter =>
        {
            Refused(Declared(called!), parameter, ArgumentOf(called!, parameter), context);
            return Maker(ArgumentOf(called!, parameter), DefaultValue.Of(ArgumentOf(called!, parameter), context));
        })];

    /// <summary>What <paramref name="member"/> takes in front of its parameters, as its declaration writes them.</summary>
    public static string Parameters(ISymbol? member, Compilation? compilation, bool typeAnnotations, string parameters) =>
        string.Join(", ", TakenBy(member, compilation).Select(parameter => NameOf(parameter) + (typeAnnotations ? ": () => any" : ""))
            .Concat(parameters.Length == 0 ? [] : [parameters]));

    /// <summary><paramref name="translated"/>, the function a method group is, handed the zeros its method takes: what the delegate
    /// is made over is decided where it is made, as its type arguments are, and is one for those arguments, since .NET finds two
    /// delegates of a method equal. One that binds a receiver binds them with it.</summary>
    public static JsExpr Bound(ExpressionSyntax group, JsExpr translated, ConversionContext context)
    {
        // The bound tree names an extension in its static form whichever way it is written, and the symbol as it is written.
        if (group is ParenthesizedExpressionSyntax || context.SemanticHelper.GetOperation(group) is not IMethodReferenceOperation
            || context.SemanticHelper.GetSymbol(group) is not IMethodSymbol { ReducedFrom: null } method || method.ExtensionBlockReceiver() is not null)
            return translated;
        var zeros = Handed(method, context);
        if (zeros.Count == 0) return translated;
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.DelegateClosed), [translated, Quoted(NamesOf(method)), .. zeros]);
    }

    /// <summary>The type arguments <paramref name="method"/> is closed over, those of the types it is declared in first, as the
    /// runtime names them, or null where one is a type parameter.</summary>
    private static string? NamesOf(IMethodSymbol method)
    {
        var all = (method.ContainingType is { } type ? ArgumentsOf(type) : []).Concat(method.TypeArguments).ToList();
        return all.Any(ObjectCreationStrategy.ContainsTypeParameter) ? null : string.Join(", ", all.Select(ObjectCreationStrategy.RuntimeName));
    }

    /// <summary>
    /// The class <paramref name="twin"/>, or the class of its closed type where <paramref name="type"/> asks the zero of an
    /// argument that may be a value: what <c>new</c> constructs, and what a struct's zero is one of.
    /// </summary>
    public static JsExpr Closed(ITypeSymbol? type, JsExpr twin, ConversionContext context, Func<ITypeSymbol, string>? zero = null)
    {
        if (type is not INamedTypeSymbol named || Zeroes(named, context, zero) is not { } zeros) return twin;
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.Closed), twin, ClosureOf(named), zeros);
    }

    /// <summary>The zeros <paramref name="type"/> asks for, by the name each is read by, or null where it asks for none that may
    /// be a value's.</summary>
    public static JsExpr? Zeroes(INamedTypeSymbol type, ConversionContext context, Func<ITypeSymbol, string>? zero = null)
    {
        var asked = AskedBy(type, context.Converter.Compilation).Select(parameter =>
        {
            var argument = ArgumentOf(type, parameter);
            Refused(type.OriginalDefinition, parameter, argument, context);
            return (Name: NameOn(parameter), Argument: argument, Zero: zero?.Invoke(argument) ?? DefaultValue.Of(argument, context));
        }).ToList();
        return asked.All(each => each.Zero == Null)
            ? null
            : JsExpr.Opaque($"{{ {string.Join(", ", asked.Select(each => $"{each.Name}: {JsExprWriter.Write(Maker(each.Argument, each.Zero))}"))} }}");
    }

    /// <summary>
    /// The methods the twin of <paramref name="type"/> answers its zeros by, static where its statics are what each closed type
    /// has (<see cref="ClosedStatics"/>): each it asks for of its own parameters, null until its closed type says another, and
    /// each its base or an interface whose default it takes asks for, which the arguments it hands them decide.
    /// </summary>
    public static IEnumerable<(string Name, string Zero)> Answered(INamedTypeSymbol type, SyntaxNode at, CSharpToJsConverter converter)
    {
        var own = AskedBy(type, converter.Compilation);
        foreach (var parameter in own) yield return (NameOn(parameter), Null);
        foreach (var inherited in Inherited(type))
        foreach (var parameter in AskedBy(inherited, converter.Compilation))
            if (!Refused(inherited.OriginalDefinition, parameter, ArgumentOf(inherited, parameter), at, converter) && converter.DefaultAt(ArgumentOf(inherited, parameter), at,
                    mine => own.Contains(mine, SymbolEqualityComparer.Default) ? $"this.{NameOn(mine)}()" : null) is var zero && zero != Null)
                yield return (NameOn(parameter), zero);
    }

    /// <summary>
    /// Refuses, at <paramref name="at"/>, a generic method <paramref name="type"/> implements an interface's with where the two take
    /// different zeros (EQ2024), which the interface's callers would hand it for its first argument: one a type of another assembly
    /// declares, whose own build wrote it and knew nothing of the interface, and one that answers for an interface no source
    /// declares too, whose callers hand none.
    /// </summary>
    public static void RefuseMismatch(INamedTypeSymbol type, SyntaxNode at, CSharpToJsConverter converter)
    {
        IEnumerable<int> Taken(IMethodSymbol method) => TakenBy(method, converter.Compilation).Select(parameter => parameter.Ordinal);
        foreach (var member in type.AllInterfaces.SelectMany(each => each.GetMembers().OfType<IMethodSymbol>()).Where(method => method is { Arity: > 0, IsStatic: false }))
            if (type.FindImplementationForInterfaceMember(member) is IMethodSymbol implementation && !Taken(member).SequenceEqual(Taken(implementation)))
                converter.Report(at, ConversionSeverity.Error, "EQ2024",
                    $"'{type.Name}' implements '{member.ToDisplayString()}' with '{implementation.ToDisplayString()}', "
                    + (SymbolEqualityComparer.Default.Equals(implementation.ContainingAssembly, type.ContainingAssembly)
                        ? "which answers for a method of a referenced assembly too. A call through one tells the browser the default of its type "
                            + $"argument, and a call through the other does not. Give '{member.Name}' of '{member.ContainingType.Name}' a name of its own, or have another type implement it."
                        : "which it has from another assembly. A call through the interface tells the browser the default of its type argument, "
                            + $"and that method was built without it. Implement the method in '{type.Name}', or have the type that declares it implement the interface."));
    }

    /// <summary>The generic types whose code runs on an instance of <paramref name="type"/>: its base, and the interfaces whose
    /// defaults its twin holds. What a base takes, the base answers for.</summary>
    private static IEnumerable<INamedTypeSymbol> Inherited(INamedTypeSymbol type) =>
        (type.BaseType is { IsGenericType: true } above ? [above] : Enumerable.Empty<INamedTypeSymbol>())
            .Concat(type.TypeKind == TypeKind.Interface ? [] : type.AllInterfaces.Where(each => each.IsGenericType));

    /// <summary>
    /// Refuses <paramref name="expression"/> where it reads or writes a static of a generic type that starts from a type argument's
    /// zero, through an argument that is a value (EQ2024): the static is one for every closed type on the twin, and it read null
    /// where C# has the value's zero.
    /// </summary>
    public static bool Refuse(ExpressionSyntax expression, ConversionContext context) =>
        expression is MemberAccessExpressionSyntax or IdentifierNameSyntax
        && context.SemanticHelper.GetSymbol(expression) is { IsStatic: true, ContainingType: { IsGenericType: true, IsExtension: false } holder } member
            and (IFieldSymbol { IsConst: false } or IPropertySymbol)
        && !holder.KeepsPerClosure()
        && ParametersOf(holder.OriginalDefinition).Any(parameter => Refused(member.OriginalDefinition, parameter, ArgumentOf(holder, parameter), context));

    private static bool Refused(ISymbol asker, ITypeParameterSymbol parameter, ITypeSymbol argument, ConversionContext context) =>
        context.Converting is { } at && Refused(asker, parameter, argument, context.SemanticHelper.Original(at), context.Converter);

    /// <summary>Whether <paramref name="asker"/>, given <paramref name="argument"/>, a value, for <paramref name="parameter"/>, reaches a static
    /// that starts from its zero, which the build then refuses at <paramref name="at"/>.</summary>
    private static bool Refused(ISymbol asker, ITypeParameterSymbol parameter, ITypeSymbol argument, SyntaxNode at, CSharpToJsConverter converter)
    {
        if (!MayBeAValue(parameter) || argument is not { IsValueType: true } or ITypeParameterSymbol
            || argument.IsNullableValue() || converter.Compilation is not { } compilation
            || Read.GetValue(compilation, static c => new Zeros(c)).StaticBehind(asker, parameter) is not { } held)
            return false;
        converter.Report(at, ConversionSeverity.Error, "EQ2024",
            (held is IMethodSymbol ? $"The static constructor of '{held.ContainingType.ToDisplayString()}' asks for" : $"'{held.ToDisplayString()}' starts from")
            + $" the default of its type parameter, which here is '{argument.ToDisplayString()}'. A static of a "
            + "generic type is one for every closed type in the browser, so it cannot start from this one's. Make it a static method, "
            + "which is told the type argument by its call, or a static of a static generic class, which has one for each closed type.");
        return true;
    }

    /// <summary>A function that makes <paramref name="zero"/>, the zero of <paramref name="argument"/>: the one this code was given,
    /// where the argument is a type parameter of its own.</summary>
    private static JsExpr Maker(ITypeSymbol argument, string zero) =>
        argument is ITypeParameterSymbol && zero.StartsWith("$zeroOf", StringComparison.Ordinal)
            ? JsExpr.Identifier(zero[..^2])
            : RectangularArrayStrategy.Zero(zero);

    private static JsExpr ClosureOf(INamedTypeSymbol type) =>
        Strategies.Expressions.ObjectCreationStrategy.ClosureOf(type) is { } closure
            && type.ContainingType is not { IsGenericType: true }
            ? Quoted(closure)
            : JsExpr.Literal(Null);

    /// <summary>The names of type arguments, or null where one is known only at run time.</summary>
    private static JsExpr Quoted(string? closure) => JsExpr.Literal(closure is null ? Null : $"'{closure}'");

    private static string? Taken(ISymbol member, ITypeParameterSymbol parameter, SyntaxNode at, ConversionContext context)
    {
        var taken = TakenBy(member, context.Converter.Compilation);
        // A partial method's two halves each declare its type parameters: the one that runs is asked.
        var own = taken.FirstOrDefault(given => given.Ordinal == parameter.Ordinal && given.TypeParameterKind == parameter.TypeParameterKind);
        if (own is null && member is IMethodSymbol function && !CarriesArguments(function)) return null;
        if (own is null && member is IMethodSymbol outside && context.Converter.Compilation is { } compilation
            && Read.GetValue(compilation, static c => new Zeros(c)).AnswersForOutside(outside))
        {
            context.Report(at, ConversionSeverity.Error, "EQ2024",
                $"The default of the type parameter '{parameter.Name}' is asked for in '{member.ToDisplayString()}', which answers for a method of a "
                + "referenced assembly. That assembly's calls do not say the type argument, which the browser carries no trace of. "
                + "Pass the default in, or ask for it where the type is known.");
            return null;
        }
        return Foreseen(own is null ? [] : [parameter], parameter, at, context) ? NameOf(parameter) + "()" : null;
    }

    /// <summary>Whether <paramref name="parameter"/> is one of <paramref name="asked"/>. One the analysis did not foresee would be a
    /// null in silence, so the build says so.</summary>
    private static bool Foreseen(IReadOnlyList<ITypeParameterSymbol> asked, ITypeParameterSymbol parameter, SyntaxNode at, ConversionContext context)
    {
        if (asked.Contains(parameter, Declarations.Same)) return true;
        Unforeseen(parameter, at, context);
        return false;
    }

    private static string? Unforeseen(ITypeParameterSymbol parameter, SyntaxNode at, ConversionContext context)
    {
        context.Report(at, ConversionSeverity.Error, "EQ2024",
            $"The default of the type parameter '{parameter.Name}' is asked for here, and the compiler did not foresee it, so nothing hands it to "
            + "this code. Write the default with `default`, or pass it in, and report this: it is a defect of the compiler.");
        return null;
    }

    /// <summary>The name a function takes the zero of <paramref name="parameter"/> by: with its type's where a type declares it, since a
    /// static method may have a <c>T</c> of its own beside its type's.</summary>
    private static string NameOf(ITypeParameterSymbol parameter) =>
        parameter is { TypeParameterKind: TypeParameterKind.Type, DeclaringType: { IsExtension: false } type }
            ? $"$zeroOf{type.TwinReference()}${parameter.Name}"
            : $"$zeroOf{parameter.Name}";

    /// <summary>The name an instance answers the zero of <paramref name="parameter"/> by: with its type's, since a type and its base
    /// may each have a <c>T</c>.</summary>
    private static string NameOn(ITypeParameterSymbol parameter) => $"$zeroOf{parameter.DeclaringType!.TwinReference()}{parameter.Name}";

    /// <summary>Whether <paramref name="parameter"/> may stand for a value type, whose zero is no null.</summary>
    private static bool MayBeAValue(ITypeParameterSymbol parameter) => !parameter.IsReferenceType;

    /// <summary>The function as its declaration that runs names it: the method an extension's call was reduced from, open, a
    /// partial one's half with the body, and the member of an extension block its static form is another name of.</summary>
    private static ISymbol Declared(ISymbol member)
    {
        if (member is not IMethodSymbol function) return member.OriginalDefinition;
        var declared = (function.ReducedFrom ?? function).OriginalDefinition;
        return declared.PartialImplementationPart ?? InItsBlock(declared) ?? declared;
    }

    /// <summary>The member of an extension block <paramref name="function"/> is the static form of, <c>Kit.Head(list)</c> of
    /// <c>list.Head()</c>, which C# writes beside the block and which no declaration of its own is, or null.</summary>
    private static IMethodSymbol? InItsBlock(IMethodSymbol function) =>
        function is { IsStatic: true, IsImplicitlyDeclared: true, ContainingType: { IsStatic: true, IsExtension: false } home }
            ? home.GetTypeMembers().Where(nested => nested.IsExtension).SelectMany(block => block.GetMembers(function.Name)).OfType<IMethodSymbol>()
                .FirstOrDefault(member => SymbolEqualityComparer.Default.Equals(member.AssociatedExtensionImplementation?.OriginalDefinition, function))
            : null;

    /// <summary>
    /// The type parameters whose arguments a call of <paramref name="member"/> knows and its body cannot read off an instance: the
    /// method's own, an extension block's, whose properties are calls too, and those of the generic type a static method is
    /// declared in, unless each closed type has its own statics.
    /// </summary>
    private static IEnumerable<ITypeParameterSymbol> GivenTo(ISymbol member)
    {
        if (member is IPropertySymbol { ContainingType: { IsExtension: true } block }) return block.TypeParameters;
        if (member is not IMethodSymbol function || !CarriesArguments(function)) return [];
        var own = function.TypeParameters.AsEnumerable();
        if (function.MethodKind == MethodKind.LocalFunction || function.ContainingType is not { } type) return own;
        if (type.IsExtension) return type.TypeParameters.Concat(own);
        return function.IsStatic && type.IsGenericType && !type.KeepsPerClosure() ? ParametersOf(type).Concat(own) : own;
    }

    /// <summary>Whether a call names <paramref name="function"/>, so that it can be handed more than its arguments: an accessor and a
    /// constructor are reached another way.</summary>
    private static bool CarriesArguments(IMethodSymbol function) => function.MethodKind is MethodKind.Ordinary or MethodKind.LocalFunction
        or MethodKind.ExplicitInterfaceImplementation or MethodKind.DeclareMethod or MethodKind.ReducedExtension
        or MethodKind.UserDefinedOperator or MethodKind.Conversion;

    /// <summary>The type parameters of <paramref name="type"/> and of the types it is declared in, the outer ones first.</summary>
    public static IEnumerable<ITypeParameterSymbol> ParametersOf(INamedTypeSymbol type) =>
        (type.ContainingType is { } owner ? ParametersOf(owner) : []).Concat(type.TypeParameters);

    /// <summary>What <paramref name="type"/> is closed over, for each of <see cref="ParametersOf"/>.</summary>
    public static IEnumerable<ITypeSymbol> ArgumentsOf(INamedTypeSymbol type) =>
        (type.ContainingType is { } owner ? ArgumentsOf(owner) : []).Concat(type.TypeArguments);

    /// <summary>What <paramref name="reached"/>, a function or a type as code names it, is given for <paramref name="parameter"/>.</summary>
    private static ITypeSymbol ArgumentOf(ISymbol reached, ITypeParameterSymbol parameter)
    {
        // The static form of a block's member takes the block's type arguments in front of the member's own.
        if (reached is IMethodSymbol { IsStatic: true } form && InItsBlock(form.OriginalDefinition) is { } member)
            return form.TypeArguments[parameter.Ordinal + (parameter.TypeParameterKind == TypeParameterKind.Method ? member.ContainingType.Arity : 0)];
        if (parameter.TypeParameterKind == TypeParameterKind.Method) return ((IMethodSymbol)reached).TypeArguments[parameter.Ordinal];
        for (var type = reached as INamedTypeSymbol ?? reached.ContainingType; type is not null; type = type.ContainingType)
            if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, parameter.DeclaringType))
                return type.TypeArguments[parameter.Ordinal];
        return parameter;
    }

    /// <summary>The member whose code <paramref name="at"/> is, a local function's being its member's and a type's header its
    /// type's, and whether it runs before the instance is there: what a constructor hands its base or another constructor, and
    /// what its parameters default to.</summary>
    private static (ISymbol Member, bool BeforeThis)? Around(SyntaxNode at, ConversionContext context)
    {
        var before = false;
        for (var node = at; node is not null; node = node.Parent)
        {
            var declared = node switch
            {
                VariableDeclaratorSyntax { Parent.Parent: BaseFieldDeclarationSyntax } => node,
                BaseFieldDeclarationSyntax { Declaration.Variables: [var first, ..] } => first,
                MemberDeclarationSyntax => node,
                _ => null,
            };
            if (declared is not null)
                return context.SemanticHelper.GetDeclaredSymbol(declared) is { } member ? (member, before || member is INamedTypeSymbol) : null;
            before |= node is ConstructorInitializerSyntax or ParameterListSyntax { Parent: ConstructorDeclarationSyntax };
        }
        return null;
    }

    /// <summary>Whether the zero of <paramref name="type"/> is made from a type parameter's.</summary>
    public static bool Makes(ITypeSymbol? type) => MadeFrom(type).Any();

    /// <summary>The type parameters the zero of <paramref name="type"/> is made from: itself, a tuple's elements' and a generic
    /// struct's arguments', those of the types it is declared in included. A class's is null whatever it is closed over.</summary>
    private static IEnumerable<ITypeParameterSymbol> MadeFrom(ITypeSymbol? type) => type switch
    {
        ITypeParameterSymbol parameter => MayBeAValue(parameter) ? [parameter.OriginalDefinition] : [],
        INamedTypeSymbol { IsTupleType: true } tuple => tuple.TupleElements.SelectMany(element => MadeFrom(element.Type)),
        INamedTypeSymbol { IsValueType: true, IsGenericType: true } value when !value.IsNullableValue() => ArgumentsOf(value).SelectMany(MadeFrom),
        _ => [],
    };

    /// <summary>One type parameter's zero, as one function, type or static asks for it.</summary>
    private readonly record struct Question(ISymbol Asker, ITypeParameterSymbol Parameter)
    {
        public bool Equals(Question other) => Declarations.Same.Equals(Asker, other.Asker) && Declarations.Same.Equals(Parameter, other.Parameter);

        public override int GetHashCode() => HashCode.Combine(Declarations.Same.GetHashCode(Asker), Declarations.Same.GetHashCode(Parameter));
    }

    /// <summary>Two symbols that are one declaration. A local function, and a type parameter of one, is another symbol in each
    /// semantic model that binds the body around it, so it is told by where it is written.</summary>
    private sealed class Declarations : IEqualityComparer<ISymbol>
    {
        public static readonly Declarations Same = new();

        public bool Equals(ISymbol? one, ISymbol? other) => SymbolEqualityComparer.Default.Equals(one, other)
            || one is not null && other is not null && one.Kind == other.Kind && WrittenAt(one) is { } at && at.Equals(WrittenAt(other));

        public int GetHashCode(ISymbol symbol) => WrittenAt(symbol)?.GetHashCode() ?? SymbolEqualityComparer.Default.GetHashCode(symbol);

        private static (SyntaxTree Tree, TextSpan Span)? WrittenAt(ISymbol symbol) =>
            (symbol as IMethodSymbol ?? (symbol as ITypeParameterSymbol)?.DeclaringMethod) is { MethodKind: MethodKind.LocalFunction }
            && symbol.ReadDeclarations() is [var written, ..] ? (written.SyntaxTree, written.Span) : null;
    }

    /// <summary>What the code of one asker asks: the parameters whose zero it <paramref name="Writes"/>, those of them a value it
    /// makes <paramref name="Holds"/>, the questions its calls put to others, and the files reading it read.</summary>
    private sealed record Code(HashSet<ISymbol> Writes, HashSet<ISymbol> Holds, List<(ITypeParameterSymbol Own, Question Theirs)> Passes, string[] Files);

    /// <summary>The zeros the functions and types of one compilation ask for, each read once.</summary>
    private sealed class Zeros(Compilation compilation)
    {
        private readonly ConcurrentDictionary<ISymbol, Code> _code = new(Declarations.Same);
        private readonly Lazy<Answers> _answers = new(() => AnswersOf(compilation));

        /// <summary>Whether <paramref name="asker"/> writes the zero of <paramref name="parameter"/>, or hands it to a function or a
        /// type that does.</summary>
        public bool Asks(ISymbol asker, ITypeParameterSymbol parameter) =>
            From(asker, parameter).Any(question => question.Asker is IMethodSymbol function && AnswersForAnother(function)
                || CodeOf(question.Asker).Writes.Contains(question.Parameter));

        /// <summary>Whether what <paramref name="asker"/> starts from is another value for another <paramref name="parameter"/>. A
        /// struct's zero is written from each of its arguments' and may hold none of them, and a call that may run any body may
        /// answer one.</summary>
        private bool StartsFrom(ISymbol asker, ITypeParameterSymbol parameter) =>
            From(asker, parameter).Any(question => question.Asker is IMethodSymbol function && AnswersForAnother(function)
                || CodeOf(question.Asker).Holds.Contains(question.Parameter));

        /// <summary>The static that starts from the zero of <paramref name="parameter"/> and that <paramref name="asker"/> is or reaches,
        /// one for every closed type on its twin, or the static constructor that gives its type's one, or null. A call may run any
        /// method that answers for the one it is bound to.</summary>
        public ISymbol? StaticBehind(ISymbol asker, ITypeParameterSymbol parameter) =>
            From(asker, parameter, whicheverRuns: true).FirstOrDefault(question => question.Asker switch
            {
                IFieldSymbol or IPropertySymbol => question.Asker.ContainingType is { IsExtension: false } holder && !holder.KeepsPerClosure()
                    && !question.Asker.ContainingType.StaticConstructors.Any(first => StartsFrom(first, question.Parameter)) && StartsFrom(question.Asker, question.Parameter),
                IMethodSymbol { MethodKind: MethodKind.StaticConstructor } first => StartsFrom(first, question.Parameter),
                _ => false,
            }).Asker;

        /// <summary>What <paramref name="asker"/> asks of <paramref name="parameter"/> and every question that puts to another, each once:
        /// to the methods that answer for one it calls too, where <paramref name="whicheverRuns"/> asks.</summary>
        private IEnumerable<Question> From(ISymbol asker, ITypeParameterSymbol parameter, bool whicheverRuns = false)
        {
            var seen = new HashSet<Question>();
            var pending = new Stack<Question>([new Question(asker, parameter.OriginalDefinition)]);
            while (pending.TryPop(out var question))
            {
                if (!seen.Add(question)) continue;
                yield return question;
                foreach (var (own, theirs) in CodeOf(question.Asker).Passes)
                    if (Declarations.Same.Equals(own, question.Parameter)) pending.Push(theirs);
                if (whicheverRuns && question is { Asker: IMethodSymbol called, Parameter.TypeParameterKind: TypeParameterKind.Method }
                    && _answers.Value.For.TryGetValue(called, out var answering))
                    foreach (var answer in answering) pending.Push(new Question(answer, answer.TypeParameters[question.Parameter.Ordinal]));
            }
        }

        private Code CodeOf(ISymbol asker)
        {
            var code = _code.GetOrAdd(asker, ReadCode);
            SourceReads.Note(code.Files);
            return code;
        }

        /// <summary>
        /// Whether a call bound to <paramref name="function"/>, or one that reaches it, may run another body: a virtual method, an
        /// override, an interface's method and what implements one. Each takes the zero of every type parameter of its own that
        /// may be a value, whether its body asks for it or not, so that whichever runs takes what the call hands.
        /// </summary>
        public bool AnswersForAnother(IMethodSymbol function) =>
            function.TypeParameters.Length > 0 && function.ContainingType is { } type && function.MethodKind != MethodKind.LocalFunction
            && (type.TypeKind == TypeKind.Interface && !function.IsStatic || function.IsVirtual || function.IsAbstract || function.IsOverride
                || _answers.Value.Implements.ContainsKey(function));

        /// <summary>Whether <paramref name="function"/> overrides or implements a method no source declares, whose callers hand no
        /// zero, so that it takes none.</summary>
        public bool AnswersForOutside(IMethodSymbol function)
        {
            if (function.TypeParameters.Length == 0) return false;
            // What it overrides may be what implements an interface's, and a call of the one runs the other.
            for (var above = function; above is not null; above = above.OverriddenMethod?.OriginalDefinition)
                if (above.DeclaringSyntaxReferences.Length == 0 || _answers.Value.Implements.TryGetValue(above, out var outside) && outside) return true;
            return false;
        }

        /// <summary>Which generic methods answer for which, over one compilation: every one that <paramref name="Implements"/> an
        /// interface's, and whether one of those is declared by no source, and those that answer <paramref name="For"/> a virtual
        /// method or an interface's.</summary>
        private sealed record Answers(Dictionary<ISymbol, bool> Implements, Dictionary<ISymbol, List<IMethodSymbol>> For);

        /// <summary>Read off the declarations, never a body. The type that says a method implements an interface's is of the method's
        /// own assembly: what another says of it, the build that writes the method cannot see (<see cref="RefuseMismatch"/>).</summary>
        private static Answers AnswersOf(Compilation compilation)
        {
            var found = new Answers(new(SymbolEqualityComparer.Default), new(SymbolEqualityComparer.Default));
            void Answering(IMethodSymbol answer, IMethodSymbol asked)
            {
                if (!found.For.TryGetValue(asked.OriginalDefinition, out var answers)) found.For.Add(asked.OriginalDefinition, answers = []);
                answers.Add((IMethodSymbol)Declared(answer));
            }
            void Of(INamedTypeSymbol type)
            {
                foreach (var nested in type.GetTypeMembers()) Of(nested);
                if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct)) return;
                foreach (var own in type.GetMembers().OfType<IMethodSymbol>())
                    if (own is { Arity: > 0, OverriddenMethod: { } overridden }) Answering(own, overridden);
                foreach (var member in type.AllInterfaces.SelectMany(implemented => implemented.GetMembers().OfType<IMethodSymbol>()).Where(method => method.Arity > 0))
                {
                    if (type.FindImplementationForInterfaceMember(member) is not IMethodSymbol implementation) continue;
                    Answering(implementation, member);
                    if (SymbolEqualityComparer.Default.Equals(implementation.ContainingAssembly, type.ContainingAssembly))
                        found.Implements[Declared(implementation)] = member.OriginalDefinition.DeclaringSyntaxReferences.Length == 0
                            || found.Implements.GetValueOrDefault(Declared(implementation));
                }
            }
            void In(INamespaceSymbol space)
            {
                foreach (var type in space.GetTypeMembers()) Of(type);
                foreach (var inner in space.GetNamespaceMembers()) In(inner);
            }
            foreach (var source in compilation.ReferencedCompilations().Prepend(compilation)) In(source.Assembly.GlobalNamespace);
            return found;
        }

        private Code ReadCode(ISymbol asker)
        {
            using var reads = SourceReads.Begin();
            var writes = new HashSet<ISymbol>(Declarations.Same);
            var holds = new HashSet<ISymbol>(Declarations.Same);
            var passes = new List<(ITypeParameterSymbol, Question)>();
            void Pass(ISymbol to, ISymbol reached, IEnumerable<ITypeParameterSymbol> taken)
            {
                foreach (var parameter in taken.Where(MayBeAValue))
                foreach (var own in MadeFrom(ArgumentOf(reached, parameter)))
                    passes.Add((own, new Question(to, parameter)));
            }
            void Write(ITypeSymbol? type)
            {
                writes.UnionWith(MadeFrom(type));
                Hold(type);
            }
            // The zero of a struct a source declares is the zero of each field, in an instance whose own code may ask for one: a
            // struct that holds its T in a list alone, and never asks for it, starts the same whatever it is closed over.
            void Hold(ITypeSymbol? type)
            {
                if (type is INamedTypeSymbol { IsTupleType: true } tuple) foreach (var element in tuple.TupleElements) Hold(element.Type);
                else if (type is INamedTypeSymbol { IsValueType: true, IsGenericType: true, DeclaringSyntaxReferences.Length: > 0 } value)
                {
                    foreach (var field in value.GetMembers().OfType<IFieldSymbol>().Where(field => !field.IsStatic)) Hold(field.Type);
                    Pass(value.OriginalDefinition, value, ParametersOf(value.OriginalDefinition));
                }
                else holds.UnionWith(MadeFrom(type));
            }
            // A variable declared with no value holds a struct whose fields are filled one by one. C# proves a T is assigned before it is read.
            void Unset(ITypeSymbol? type) => Write(type is ITypeParameterSymbol ? null : type);
            void Walk(IOperation operation, SemanticModel model)
            {
                foreach (var each in operation.DescendantsAndSelf())
                    switch (each)
                    {
                        case IDefaultValueOperation: Write(each.Type); break;
                        case IVariableDeclaratorOperation { Parent: IVariableDeclarationOperation { Initializer: null }, Initializer: null } held: Unset(held.Symbol.Type); break;
                        case IArgumentOperation { Parameter.RefKind: RefKind.Out } filled: Unset(filled.Value.Type); break;
                        case IArrayCreationOperation { Initializer: null, Type: IArrayTypeSymbol made } empty when !HoldsNothing(empty): Write(made.ElementType); break;
                        case IInvocationOperation call:
                            Called(call.TargetMethod);
                            // `Array.Clear(all)` takes any array, so what it empties is told by what it is handed.
                            if (call.TargetMethod.DeclaringSyntaxReferences.Length == 0 && AnswersAZero(call.TargetMethod.Name))
                                foreach (var argument in call.Arguments)
                                    Write((argument.Value is IConversionOperation { IsImplicit: true } widened ? widened.Operand : argument.Value).Type is IArrayTypeSymbol array ? array.ElementType : null);
                            break;
                        case IMethodReferenceOperation group: Called(group.Method); break;
                        case IBinaryOperation { OperatorMethod: { } applied } both:
                            Called(applied);
                            // The bound tree keeps the test `a && b` asks of `a` to itself.
                            if (both.OperatorKind is BinaryOperatorKind.ConditionalAnd or BinaryOperatorKind.ConditionalOr
                                && UserDefinedOperators.TestOf(applied, both.OperatorKind == BinaryOperatorKind.ConditionalAnd) is { } test) Called(test);
                            break;
                        // And the `==` it asks of each element.
                        case ITupleBinaryOperation { LeftOperand.Type: var left, RightOperand.Type: var right }:
                            foreach (var applied in Strategies.Expressions.TupleEquality.Operators(left, right)) Called(applied);
                            break;
                        case IUnaryOperation { OperatorMethod: { } applied }: Called(applied); break;
                        case IIncrementOrDecrementOperation { OperatorMethod: { } applied }: Called(applied); break;
                        case ICompoundAssignmentOperation { OperatorMethod: { } applied }: Called(applied); break;
                        case ISpreadOperation { ElementConversion.MethodSymbol: { } applied }: Called(applied); break;
                        case IConversionOperation { OperatorMethod: { } applied }: Called(applied); break;
                        // The bound tree names no method where a value is taken apart: the model does.
                        case IDeconstructionAssignmentOperation { Syntax: AssignmentExpressionSyntax parts }: TakenApart(model.GetDeconstructionInfo(parts)); break;
                        case IForEachLoopOperation { Syntax: CommonForEachStatementSyntax loop }:
                            // Nor the conversion of an element to the type its variable is written with.
                            if (model.GetForEachStatementInfo(loop).ElementConversion.MethodSymbol is { } converting) Called(converting);
                            if (loop is ForEachVariableStatementSyntax taken) TakenApart(model.GetDeconstructionInfo(taken));
                            break;
                        case IRecursivePatternOperation { DeconstructSymbol: IMethodSymbol applied }:
                            Called(applied);
                            foreach (var part in applied.Parameters.Where(part => part.RefKind == RefKind.Out)) Unset(part.Type);
                            break;
                        case IObjectCreationOperation { Type: INamedTypeSymbol { IsGenericType: true } made }:
                            // A struct's `new S()` is its zero, made from its arguments'.
                            Write(made);
                            Pass(made.OriginalDefinition, made, ParametersOf(made.OriginalDefinition));
                            break;
                        case IPropertyReferenceOperation { Property: { ContainingType.IsExtension: true } read }:
                            Pass(read.OriginalDefinition, read, GivenTo(read.OriginalDefinition));
                            break;
                        case IMemberReferenceOperation { Member: { IsStatic: true, ContainingType.IsGenericType: true } reached and not IMethodSymbol }:
                            Pass(reached.OriginalDefinition, reached, ParametersOf(reached.ContainingType.OriginalDefinition));
                            break;
                        // A `stackalloc` is no operation of its own to Roslyn.
                        case { Syntax: StackAllocArrayCreationExpressionSyntax { Initializer: null, Type: ArrayTypeSyntax stack } }:
                            Write(model.GetTypeInfo(stack.ElementType).Type);
                            break;
                    }
            }
            void TakenApart(DeconstructionInfo info)
            {
                if (info.Method is { } applied) Called(applied);
                if (info.Conversion?.MethodSymbol is { } converting) Called(converting);
                foreach (var part in info.Method?.Parameters.Where(part => part.RefKind == RefKind.Out) ?? []) Unset(part.Type);
                foreach (var part in info.Nested) TakenApart(part);
            }
            void Called(IMethodSymbol called)
            {
                var declared = Declared(called);
                if (declared.DeclaringSyntaxReferences.Length > 0)
                {
                    Pass(declared, called, GivenTo(declared));
                    return;
                }
                // What a miss of .NET's leaves in an out, whatever the method is named.
                foreach (var parameter in called.Parameters.Where(parameter => parameter.RefKind == RefKind.Out)) Write(parameter.Type);
                if (AnswersAZero(declared.Name))
                {
                    // And in the answer and in a slot of the array handed, by the methods whose lowering writes it.
                    Write(called.ReturnType);
                    foreach (var argument in called.TypeArguments.Concat(called.Parameters.Select(parameter => (parameter.Type as IArrayTypeSymbol)?.ElementType)))
                        Write(argument);
                }
            }

            foreach (var reference in asker.ReadDeclarations())
            {
                if (compilation.ModelOf(reference.SyntaxTree) is not { } model) continue;
                var declaration = reference.GetSyntax();
                void Visit(SyntaxNode node)
                {
                    if (node != declaration && node is BaseTypeDeclarationSyntax) return;
                    if (asker is INamedTypeSymbol type && node.Parent == declaration && node is MemberDeclarationSyntax member)
                    {
                        if (member.Modifiers.Any(SyntaxKind.StaticKeyword) && !type.KeepsPerClosure()) return;
                        Unassigned(member, model);
                    }
                    else if (asker is IFieldSymbol or IPropertySymbol && node == declaration && Declaring(node) is { } own) Unassigned(own, model);
                    if (model.GetOperation(node) is { } operation)
                    {
                        Walk(operation, model);
                        // A body's operation holds no default of a parameter, its own or a local function's.
                        foreach (var optional in node.DescendantNodes().OfType<ParameterSyntax>())
                            if (optional.Default is { } value && model.GetOperation(value) is { } initial) Walk(initial, model);
                    }
                    else foreach (var child in node.ChildNodes()) Visit(child);
                }
                Visit(declaration);
            }
            // `with` copies a record that declares a copy constructor, or whose base does, through a step of its own, which starts
            // every member at its zero whatever its initializer says.
            if (asker is INamedTypeSymbol copied && RecordTypeEmitter.ChainDeclaresCopy(copied))
                foreach (var held in copied.GetMembers().OfType<IFieldSymbol>().Where(held => !held.IsStatic)) Write(held.Type);
            // What a static constructor gives a static, the static starts from.
            if (asker is IFieldSymbol or IPropertySymbol && asker is { IsStatic: true, ContainingType: { IsGenericType: true } given } && !given.KeepsPerClosure())
                foreach (var first in given.StaticConstructors) Pass(first, given, ParametersOf(given));
            // What a base or a default asks of its own arguments, the type that closes it answers.
            foreach (var inherited in asker is INamedTypeSymbol closing ? Inherited(closing) : [])
                Pass(inherited.OriginalDefinition, inherited, ParametersOf(inherited.OriginalDefinition));
            return new Code(writes, holds, passes, [.. reads.Files]);

            // A field nobody gives a value starts at its type's zero, and so does an automatic property.
            void Unassigned(MemberDeclarationSyntax member, SemanticModel model)
            {
                if (member is FieldDeclarationSyntax field && field.Declaration.Variables.Any(variable => variable.Initializer is null))
                    Write(model.GetTypeInfo(field.Declaration.Type).Type);
                else if (member is PropertyDeclarationSyntax { Initializer: null } property && model.GetDeclaredSymbol(property)?.IsAutoProperty() == true)
                    Write(model.GetTypeInfo(property.Type).Type);
            }
        }

        private static MemberDeclarationSyntax? Declaring(SyntaxNode declaration) => declaration.FirstAncestorOrSelf<MemberDeclarationSyntax>();

        /// <summary>Whether <paramref name="made"/> is of a length C# knows is 0, <c>new T[0]</c>, which has no slot to start.</summary>
        private static bool HoldsNothing(IArrayCreationOperation made) => made.DimensionSizes is [{ ConstantValue: { HasValue: true, Value: 0 } }];

        /// <summary>Whether a method of .NET's named <paramref name="name"/> answers a type's zero where it has nothing to answer.</summary>
        private static bool AnswersAZero(string name) => name.Contains("Default", StringComparison.Ordinal)
            || name.StartsWith("Find", StringComparison.Ordinal) || name.StartsWith("Try", StringComparison.Ordinal) || name is "Resize" or "Clear";
    }
}
