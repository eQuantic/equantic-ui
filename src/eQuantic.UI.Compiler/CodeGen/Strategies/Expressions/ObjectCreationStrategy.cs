using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// Strategy for object creation (new T() or new()).
/// Handles:
/// - <c>List&lt;T&gt;</c> -> []
/// - HtmlNode -> {} (UI config)
/// - UI Components -> new Component(config) or just config
/// <para>
/// Built as IR, its arguments and its initializer's values each their own node, so a lambda a
/// construction holds (a node's handler, a rule's test) reaches the writer as an arrow whose block
/// maps line by line (#492). The arguments were spliced as text, and every line of such a lambda's
/// block went with them.
/// </para>
/// </summary>
public class ObjectCreationStrategy : IExpressionIrStrategy
{
    private static readonly JsExpr Undefined = JsExpr.Identifier("undefined");

    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is ObjectCreationExpressionSyntax || node is ImplicitObjectCreationExpressionSyntax;
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        // A constructor only .NET's serialization calls is no branch of a twin, so a `new` of it would run
        // another (TwinConstructor.IsSerializationConstructor).
        TwinConstructor.RefuseSerializationNew(node, context);
        var built = Build(node, context);
        // A generic type built as the closed type C# names carries its type arguments: one twin class
        // serves every one of them, and `Box<int>` equalled `Box<double>` holding the same 1 (#651). A
        // record's or a struct's `equals` compares the mark (Eq.SameClosure), and so does a comparison of
        // runtime types, a class's included (#1202).
        if (ClosureOf(context.SemanticHelper.GetType(node)) is not { } typeArguments) return built;
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.Closing), built, JsExpr.Literal($"'{typeArguments}'"));
    }

    /// <summary>
    /// The type arguments a value of <paramref name="type"/> is marked with: a generic class, record or
    /// struct the source declares or the runtime library twins, closed over types the build knows. A type
    /// argument that is a type parameter is known only at run time, and the value goes unmarked.
    /// <c>typeof</c> of a closed type is closed over the same text (<c>RuntimeTypeEqualityStrategy</c>).
    /// <para>
    /// The runtime's own generics count as the source's do (#1863): an app reads the framework from
    /// metadata, so its <c>new GestureRecognizerFactoryWithHandlers&lt;HoldThenDrag&gt;(…)</c> went
    /// unmarked though the build knew <c>HoldThenDrag</c>, and the browser took two factories over different
    /// types for one type. A generic the runtime maps to JavaScript's own types (the BCL's collections) is
    /// neither, and stays as it was.
    /// </para>
    /// </summary>
    internal static string? ClosureOf(ITypeSymbol? type) =>
        type is INamedTypeSymbol { IsGenericType: true, IsTupleType: false } named
        && named.TypeKind is TypeKind.Class or TypeKind.Struct
        && (named.Locations.Any(location => location.IsInSource) || named.IsRuntimeProvided())
            ? ArgumentsOf(named)
            : null;

    /// <summary>The type arguments <paramref name="type"/> is closed over, as the runtime names them, or null where one
    /// is a type parameter, known only at run time.</summary>
    internal static string? ArgumentsOf(INamedTypeSymbol type) =>
        type.TypeArguments.Any(ContainsTypeParameter) ? null : string.Join(", ", type.TypeArguments.Select(RuntimeName));

    /// <summary>
    /// A type as the runtime tells types apart, which is what .NET's closed type compares: a tuple's
    /// element names and <c>dynamic</c> are erased, so <c>Box&lt;(int A, int B)&gt;</c> and
    /// <c>Box&lt;(int, int)&gt;</c> are one type, as are <c>Box&lt;dynamic&gt;</c> and <c>Box&lt;object&gt;</c>.
    /// </summary>
    private static string RuntimeName(ITypeSymbol type) => type switch
    {
        { TypeKind: TypeKind.Dynamic } => "object",
        IArrayTypeSymbol array => $"{RuntimeName(array.ElementType)}[{new string(',', array.Rank - 1)}]",
        INamedTypeSymbol { IsTupleType: true, TupleUnderlyingType: { } underlying } => RuntimeName(underlying),
        INamedTypeSymbol { IsGenericType: true } generic =>
            $"{generic.ConstructedFrom.ToDisplayString(GenericDefinition)}<{string.Join(", ", generic.TypeArguments.Select(RuntimeName))}>",
        _ => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
    };

    private static readonly SymbolDisplayFormat GenericDefinition =
        SymbolDisplayFormat.FullyQualifiedFormat.WithGenericsOptions(SymbolDisplayGenericsOptions.None);

    internal static bool ContainsTypeParameter(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol => true,
        IArrayTypeSymbol array => ContainsTypeParameter(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.Any(ContainsTypeParameter),
        _ => false,
    };

    private JsExpr Build(SyntaxNode node, ConversionContext context)
    {
        // A DELEGATE built with `new` from a method group or a lambda is the function it is built from;
        // `new Func<int>(…)` named a class JavaScript does not have (#839). Built from another DELEGATE it
        // is .NET's new delegate over that one's Invoke, never the delegate itself, which
        // `new Func<int>(f) == f` found equal.
        if (context.SemanticHelper.GetType(node) is INamedTypeSymbol { TypeKind: TypeKind.Delegate } delegateType
            && node is BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [var made], Initializer: null } delegateCreation)
        {
            var from = made.Expression;
            while (from is ParenthesizedExpressionSyntax parenthesized) from = parenthesized.Expression;
            if (from is AnonymousFunctionExpressionSyntax
                || context.SemanticHelper.GetType(made.Expression) is not { TypeKind: TypeKind.Delegate }
                || delegateType.DelegateInvokeMethod is not { } invoke)
                return context.Converter.ConvertIr(made.Expression);
            // One whose parameters hand a value back has no function that can call its source and hand the
            // values on: it was the source itself, a null one accepted and the same delegate answered
            // (Copilot's review of #958).
            if (invoke.Parameters.Any(parameter => parameter.RefKind is RefKind.Ref or RefKind.Out))
            {
                context.Report(delegateCreation, ConversionSeverity.Error, "EQ2004",
                    $"'{delegateType.ToDisplayString()}' has no JavaScript translation as a delegate built from another: "
                    + "its parameters hand a value back through an out or a ref, and no function the browser calls can "
                    + "call its source and hand them on. Build it from the method or the lambda itself.");
                return Undefined;
            }
            return OverDelegate(invoke, context.Converter.ConvertIr(made.Expression), context);
        }

        // C# 13's `System.Threading.Lock` — single-threaded JS drops the lock STATEMENT's
        // semantics already (the body just runs); the gate object itself is inert, and emitting
        // `new Lock()` named a class no browser has.
        if (context.SemanticHelper.GetType(node)?.ToDisplayString() == "System.Threading.Lock")
            return JsExpr.Object([]);

        // `new object()` — a value with nothing but its identity, the gate a `lock` takes or a
        // sentinel: the runtime's, since a plain `{}` is an anonymous type here, compared by its
        // members, so two of them were Equal and one dictionary key. `new object()` named a class
        // JavaScript does not have, and threw where it ran (#478). An empty initializer, the only one
        // an object can take, changes nothing: `new object() { }` and `new() { }` are the same value.
        if (context.SemanticHelper.GetType(node) is { SpecialType: SpecialType.System_Object }
            && node is BaseObjectCreationExpressionSyntax { Initializer: null or { Expressions.Count: 0 } })
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.NewObject));
        }

        // `new string(chars)` and `new string(c, n)`: the text they build, where `new string(…)` named a
        // class JavaScript does not have (#524).
        if (context.SemanticHelper.GetType(node) is { SpecialType: SpecialType.System_String }
            && context.SemanticHelper.GetOperation(node) is Microsoft.CodeAnalysis.Operations.IObjectCreationOperation creation
            && NewString(creation, context) is { } built)
            return built;

        if (node is ObjectCreationExpressionSyntax objCreation)
        {
            return ConvertExplicit(objCreation, context);
        }
        else if (node is ImplicitObjectCreationExpressionSyntax implicitCreation)
        {
            return ConvertImplicit(implicitCreation, context);
        }
        throw new InvalidOperationException("Invalid node type");
    }

    /// <summary>
    /// The text a string constructor builds: its chars joined (none for a null array, as .NET's
    /// <c>new string((char[])null)</c> is empty), a char repeated, or a range of chars joined. Null
    /// for an overload with no such reading here (a span, a pointer). Each argument is placed by the
    /// parameter it binds to, so a named argument written out of order fills its own, and the parts
    /// keep their written order, the order C# evaluates them in, which the template writer preserves
    /// where the holes follow another.
    /// </summary>
    private static JsExpr? NewString(Microsoft.CodeAnalysis.Operations.IObjectCreationOperation creation,
        ConversionContext context)
    {
        if (creation.Constructor is not { } constructor) return null;
        var template = constructor.Parameters.Select(parameter => parameter.Type).ToArray() switch
        {
            [IArrayTypeSymbol] => "({0} ?? []).join('')",
            [{ SpecialType: SpecialType.System_Char }, { SpecialType: SpecialType.System_Int32 }] => "{0}.repeat({1})",
            // The range refused where it leaves the array, as .NET refuses it: `slice` clamped it. A null
            // array is refused by its parameter's name, `value`.
            [IArrayTypeSymbol, { SpecialType: SpecialType.System_Int32 }, { SpecialType: SpecialType.System_Int32 }]
                => $"{Eq.TextChars}({{0}}, {{1}}, {{2}}, 'value').join('')",
            _ => null,
        };
        if (template is null || creation.Arguments.Length != constructor.Parameters.Length) return null;
        if (template.Contains("$eq.")) context.UsedHelpers.Add(Eq.Import);
        var parts = new List<JsExpr>();
        var slots = new int[constructor.Parameters.Length];
        foreach (var argument in creation.Arguments)
        {
            if (argument.Parameter is not { } parameter || argument.Value.Syntax is not ExpressionSyntax value) return null;
            slots[parameter.Ordinal] = parts.Count;
            parts.Add(context.Converter.ConvertIr(value));
        }
        var placed = System.Text.RegularExpressions.Regex.Replace(template, @"\{(\d)\}",
            hole => $"{{{slots[hole.Groups[1].Value[0] - '0']}}}");
        return JsExpr.Template(placed, parts);
    }

    private JsExpr ConvertExplicit(ObjectCreationExpressionSyntax creation, ConversionContext context)
    {
        var typeName = creation.Type.ValueText();
        // TYPE ARGUMENTS are erased at runtime, and `new Bucket<string>()` is not even valid JS —
        // `<` parses as a comparison. The generic COLLECTIONS below still match on their full text,
        // so the erasure happens after they have had their say.
        var genericTypeName = creation.Type is GenericNameSyntax generic
            ? generic.Identifier.ValueText
            : null;
        // A qualified creation (`new eQuantic.UI.Primitives.Image(...)` — the disambiguation idiom
        // when a section class shares a name) must construct the IMPORTED simple name: module
        // bindings exist in JS, namespace chains do not. The List/Dictionary specials below keep
        // matching (they see the simple generic name).
        if (creation.Type is QualifiedNameSyntax qualifiedName)
            typeName = qualifiedName.Right.ValueText();
        else if (creation.Type is AliasQualifiedNameSyntax aliasQualified)
            typeName = aliasQualified.Name.ValueText();
        var createdType = context.SemanticHelper.GetType(creation);
        // A nested type, a component among them, is constructed by its twin's name and imported from
        // there, whichever branch below builds it (#584): `new Host.Page()` constructed `Page`.
        if (createdType is INamedTypeSymbol keptOut && keptOut.ReportIfKeptOut(creation, context)) return Undefined;
        // Whoever names the type records the write (#830): a name registered as introduced (a nested
        // type's twin, an alias's type) is recorded there, and every other where `new` writes it, below.
        var introduced = false;
        if (createdType is INamedTypeSymbol nestedType && nestedType.RenamedTwin() is not null)
        {
            typeName = nestedType.IntroduceTwin(context);
            genericTypeName = null;
            introduced = true;
        }

        // A type named through a using alias is built by its own name and imported by it, as a read of
        // its static is (#625): `using F = N.Fold;` then `new F()` wrote `new F()`, a name nothing defines.
        if (createdType is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct } aliased && !aliased.IsHostOnly()
            && aliased.HasTwin() && creation.Type is IdentifierNameSyntax { Identifier.ValueText: var written } && written != aliased.Name)
        {
            aliased.RegisterIntroduced(context);
            typeName = aliased.TwinReference();
            introduced = true;
        }

        // A HOST-ONLY type constructed from client code. `new Matrix2D(...)` compiled, emitted an
        // import of a name the runtime deliberately ships no export for, and took the page down at
        // hydration — while the static-member read beside it (`Matrix2D.Identity`) was already
        // fenced, through MemberAccessStrategy. The fence's doc counts the branches that owe it
        // this call; construction was one it did not name.
        if (createdType.ReportIfHostOnlyType(creation, context)) return Undefined;

        // An in-tree creation whose TYPE an authoritative model cannot bind is the same story as
        // an unbound call (EQ2006): missing references or code that doesn't compile — emitting
        // `new Whatever()` and inventing an import for it is how a typo shipped as a browser
        // ReferenceError. Guessing stays legal where it is honest.
        if (createdType is null or IErrorTypeSymbol && !context.CanGuess(creation.Type))
        {
            context.Report(creation, ConversionSeverity.Error, "EQ2006",
                $"'{typeName}' does not bind in the compiler's semantic model, so `new {typeName}(…)` "
                + "would be a guess. Either this code does not compile, or the compiler is missing "
                + "references/generated sources — the SDK passes them via --refs/--generated; a "
                + "custom host must do the same.");
        }

        // `new T()` where T is a generic type parameter cannot be transpiled: JS erases generic type
        // arguments, so the concrete constructor is unknown at runtime (emitting `new T()` would throw
        // "T is not defined"). Fail the build with guidance instead of shipping broken code.
        if (createdType is ITypeParameterSymbol)
        {
            context.Report(creation, ConversionSeverity.Error, "EQ2003",
                $"Cannot instantiate type parameter '{typeName}' with `new {typeName}()` — generic type " +
                "arguments are erased at runtime in JavaScript, so the concrete type is unknown. Pass a " +
                "factory (e.g. Func<T>) or the constructed value as a parameter instead.");
            return Undefined;
        }

        // A class with no module and no twin, no strategy before this one built (#822).
        if (createdType is INamedTypeSymbol twinless && ReportIfTwinless(twinless, creation, context)) return Undefined;

        // A value the browser holds as DATA (`[TwinIsData]`, `Color`) is built as its data:
        // `new Color(1, 2, 3, 4)` is `{ r: 1, g: 2, b: 3, a: 4 }`. Asked of the SYMBOL, so an app's
        // own type named `Color` is built as the app's (it was matched by name, #494).
        if (createdType is INamedTypeSymbol data && data.TwinIsData())
            return DataConstruction(creation, data, context);

        // Records and user structs are emitted as named JS classes (they carry instance methods) —
        // construct via `new` with the arguments the constructor binds, then apply any object
        // initializer to what it built (#413).
        if (createdType is { IsRecord: true }
            || (createdType is { TypeKind: TypeKind.Struct } && createdType.IsStructuralValueType()))
        {
            return BuildValueTypeConstruction(creation, createdType, context);
        }

        // A plain class eqc writes is built as a record is (#582, #583): the constructor the call binds,
        // with its arguments as the bound tree binds them, then its initializer applied to what it built.
        // It took an object initializer as a trailing config object, an argument of its constructor, so
        // the values were evaluated before the constructor ran and its initializers moved them.
        if (createdType is INamedTypeSymbol plain && IsBuiltAsCSharp(plain))
            return BuildClassConstruction(creation, plain, context);

        var arguments = new List<JsExpr>();
        var emittedSlots = 0;

        if (creation.ArgumentList != null && creation.ArgumentList.Arguments.Count > 0)
        {
            var ordered = OrderedArguments(creation, context);
            emittedSlots = ordered.Count;
            arguments.AddRange(ordered);
        }

        // A COLLECTION initializer (`new Column(gap) { a, b }`) is Add-per-element in C# — it must
        // go through the twin's add(), never ride the trailing CONFIG slot: an array Object.assigns
        // its INDICES onto the node, `children` stays empty, and nothing says so at build time.
        // Collections themselves (List/Dictionary/…) keep their literal lowering below.
        if (creation.Initializer?.Kind() == SyntaxKind.CollectionInitializerExpression
            && !IsCollectionLikeTypeName(typeName))
        {
            return AddPerElementConstruction(
                creation.Initializer, JsExpr.New(Constructed(createdType, genericTypeName ?? typeName, introduced, context), arguments), context);
        }

        // A list built with an element an EXTENSION adds (`new List<string> { 1 }` over
        // `Add(this List<string>, int)`) is applied as C# applies it, each element through its own
        // `Add` (ObjectInitializer), over the list the constructor built: as the list's literal, every
        // element was the list's own, 1 where .NET holds "#1".
        if (ListAddedByAnExtension(creation.Initializer, createdType, context) is { } listed)
            return ObjectInitializer.Apply(Listed(creation, arguments, [], context), listed, context);

        // A list is the array it holds: what its constructor copies, then its initializer's elements.
        if (IsList(createdType) || createdType is null or IErrorTypeSymbol && IsListTypeName(typeName))
            return ListLiteral(creation, arguments, context);

        // An object initializer that ADDS to what a member holds (`Items = { 1, 2 }`) or writes an
        // entry (`[k] = v`) is applied once the object exists (#462): a config object can only
        // replace a member, and the list the member was initialized with was gone. Only for a class
        // whose twin eqc writes; the vocabulary's hand-written twins take their config as they always did.
        if (creation.Initializer is { } applied && TwinIsWritten(createdType)
            && applied.IsKind(SyntaxKind.ObjectInitializerExpression) && !ObjectInitializer.OnlyAssigns(applied))
        {
            return ObjectInitializer.Apply(JsExpr.New(Constructed(createdType, genericTypeName ?? typeName, introduced, context), arguments), applied, context);
        }

        JsExpr? initializer = null;
        var assignInitializerAfterConstruction = false;
        if (creation.Initializer != null)
        {
            initializer = context.Converter.ConvertIr(creation.Initializer);
            // The config object lands in the constructor's TRAILING config slot — when the call
            // site supplied fewer positional arguments than the resolved constructor's arity, the
            // skipped parameters fill from their C# defaults first (`new Stack { Width = … }` must
            // emit `new Stack('topStart', {…})`, never the config in the align slot).
            if (context.SemanticHelper.GetSymbol(creation) is IMethodSymbol ctor)
            {
                FillToArity(arguments, ctor, context);
                arguments.Add(initializer);
            }
            else if (emittedSlots > 0)
            {
                // No resolvable constructor (standalone CompileSource, no references — the
                // playground's mode): the arity is unknowable, so the trailing slot is a trap —
                // `new Text(content, role) { Tabular = true }` landed the config in the COLOR
                // parameter. Object.assign after construction is the C# initializer's exact
                // semantics and needs no arity. (Constructor-side normalization of config values
                // does not run for these — acceptable next to a guaranteed mis-slot.)
                assignInitializerAfterConstruction = true;
            }
            else
            {
                // No positional arguments: the config as the sole argument is the dominant
                // constructor contract (`Component(props)`), and correct regardless of arity.
                arguments.Add(initializer);
            }
        }

        // `new string(c, count)` — the padding idiom (`new string(' ', indentWidth)`). There is no
        // String constructor in JS that means this; `repeat` is what it means.
        if (typeName == "string" && creation.ArgumentList?.Arguments.Count == 2)
        {
            var parts = OrderedArguments(creation, context);
            return JsExpr.Call(JsExpr.Member(parts[0], "repeat"), parts[1]);
        }

        // A node or a render's context: a plain object, by its name where no model holds its type.
        if (typeName is NodeShape or ContextShape) return Shape(typeName, arguments);

        // An exception the model cannot see: ExceptionCreationStrategy builds every one it can, from
        // its symbol, so here the name is all there is to go on, and it is rooted at System.Exception.
        if (createdType is null or IErrorTypeSymbol && typeName.EndsWith("Exception"))
        {
            IReadOnlyList<string> chain = typeName == "Exception" ? ["System.Exception"] : [typeName, "System.Exception"];
            return ExceptionTypes.Construction(chain, creation, context);
        }

        if (assignInitializerAfterConstruction)
            return JsExpr.Call(JsExpr.Identifier("Object.assign"),
                JsExpr.New(Constructed(createdType, genericTypeName ?? typeName, introduced, context), arguments), initializer!);
        return JsExpr.New(Constructed(createdType, genericTypeName ?? typeName, introduced, context), arguments);
    }

    /// <summary>
    /// A list's collection initializer one of whose elements the bound tree adds through an EXTENSION
    /// method or a C# 14 extension block's member, or null: such a list is applied element by element,
    /// where its literal could only hold every element as the list's own <c>Add</c> holds it.
    /// </summary>
    private static InitializerExpressionSyntax? ListAddedByAnExtension(InitializerExpressionSyntax? initializer, ITypeSymbol? type,
        ConversionContext context) =>
        initializer is { RawKind: (int)SyntaxKind.CollectionInitializerExpression }
        && type?.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>"
        && initializer.Expressions.Any(element => context.SemanticHelper.CollectionInitializerMethod(element)
            is { IsExtensionMethod: true } or { ContainingType.IsExtension: true })
            ? initializer
            : null;

    /// <summary>
    /// A delegate built from another, as .NET builds it over that one's <paramref name="invoke"/>: a new
    /// function over the delegate's own parameters that calls the source, held as it was where the new one
    /// is made, and a null source refused there with the ArgumentException .NET's delegate constructor
    /// throws (<see cref="Eq.DelegateTarget"/>), as a method group's receiver is
    /// (<see cref="MethodGroupStrategy"/>).
    /// </summary>
    private static JsExpr OverDelegate(IMethodSymbol invoke, JsExpr source, ConversionContext context)
    {
        // A name no C# parameter can take, so the delegate's own parameters never hide it: `__target` was
        // one, and `delegate int D(int __target)` called the number it was handed (Copilot's review of #958).
        const string Target = "$target";
        var names = invoke.Parameters.Select(parameter => parameter.Name.ToJsIdentifier()).ToList();
        var parameters = string.Join(", ", invoke.Parameters.Select((parameter, i) =>
            LambdaExpressionStrategy.Typed(names[i], parameter.Type, context)));
        var call = JsExpr.Call(JsExpr.Identifier(Target), names.Select(JsExpr.Identifier).ToArray());
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.DelegateOver), JsExpr.Call(JsExpr.Identifier(Eq.DelegateTarget), source),
            JsExpr.Arrow(Target, JsExpr.Arrow(parameters, call)));
    }

    /// <summary>
    /// Reports EQ2004 and answers true where <paramref name="type"/> has no module and no twin
    /// (<see cref="TwinlessTypeExtensions.IsTwinless"/>), and so no constructor the browser can call: a
    /// type of the platform's that no strategy builds, and a package's, which nothing translates. Each
    /// went out as <c>new Random()</c> or <c>new Gauge('a')</c>, a ReferenceError where the page first
    /// rendered (#822). A list is the array of its elements, built here. The refusal is recorded where it is
    /// told, so what is read or called from the construction is the same refusal, told once at its root:
    /// <c>new Stopwatch().Elapsed</c> told <c>Stopwatch.Elapsed</c> again (Copilot's third review of #964).
    /// </summary>
    private static bool ReportIfTwinless(INamedTypeSymbol type, SyntaxNode at, ConversionContext context)
    {
        if (!type.IsTwinless() || IsList(type)) return false;
        PlatformMemberRead.RecordRefused(at, context);
        context.Report(at, ConversionSeverity.Error, "EQ2004", type.IsPackages()
            ? $"'{type.ToDisplayString()}' has no JavaScript translation: {type.PackageReason()}, so `new {type.Name}(…)` "
                + $"would construct a class nothing defines. {type.PackageRemedy()}"
            : $"'{type.ToDisplayString()}' has no JavaScript translation: the runtime has no twin of it, so "
                + $"`new {type.Name}(…)` would construct a class nothing defines. Construct it in a [ServerAction] and "
                + "hand the browser what it needs of it.");
        return true;
    }

    /// <summary>Whether <paramref name="type"/> is <c>List&lt;T&gt;</c>, which this side holds as the
    /// array of its elements.</summary>
    private static bool IsList(ITypeSymbol? type) =>
        type?.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>";

    /// <summary>A list's type as it is written, where no model can say what it binds to.</summary>
    private static bool IsListTypeName(string typeName) => typeName.StartsWith("List<") || typeName.Contains(".List<");

    /// <summary>
    /// A list as C# builds it, as one array: what its constructor copies (<see cref="Listed"/>), then
    /// each element of its initializer, in order, as its <c>Add</c> appends them (#564). A capacity
    /// dropped the elements, <c>[]</c>, and a source was joined to them with a comma, <c>source, [3]</c>,
    /// a second declarator in a declaration and a second argument in a call; the target-typed form kept
    /// the elements and dropped the source, and with no initializer built an empty list where a copy
    /// was asked for.
    /// </summary>
    private static JsExpr ListLiteral(BaseObjectCreationExpressionSyntax creation, IReadOnlyList<JsExpr> arguments,
        ConversionContext context) => creation.Initializer switch
    {
        // An object initializer assigns the list's members (`{ Capacity = 8 }`), once it is built.
        { RawKind: (int)SyntaxKind.ObjectInitializerExpression, Expressions.Count: > 0 } members =>
            ObjectInitializer.Apply(Listed(creation, arguments, [], context), members, context),
        null => Listed(creation, arguments, [], context),
        var initializer => Listed(creation, arguments,
            [.. initializer.Expressions.Select(element => context.Converter.ConvertIr(Added(element)))], context),
    };

    /// <summary>
    /// What an initializer's element hands the list's <c>Add</c>: the element itself, or the one
    /// expression of a complex element initializer, <c>{ 1 }</c>, which C# hands <c>Add</c> as its
    /// argument. Converted as an initializer, <c>new List&lt;int&gt; { { 1 }, 2 }</c> held an empty
    /// object where .NET holds 1.
    /// </summary>
    private static ExpressionSyntax Added(ExpressionSyntax element) =>
        element is InitializerExpressionSyntax { RawKind: (int)SyntaxKind.ComplexElementInitializerExpression, Expressions: [var only] }
            ? only
            : element;

    /// <summary>
    /// A list's array as its constructor builds it, then <paramref name="elements"/>: a COPY of the
    /// source, never an alias of it (a dictionary copies its pairs, a string its chars), made by the
    /// constructor's twin (<see cref="Eq.ListCopy"/>), which refuses a null source by its name as .NET
    /// does (#726): a spread read a null through null, and a string by its code points rather than its
    /// UTF-16 chars. Nothing for no argument at all. The single argument means one of two opposite things,
    /// and only the bound constructor can say which: <c>new List&lt;T&gt;(capacity)</c> is an empty list
    /// sized ahead, where passing it through made the capacity the list, <c>var lines = 7;</c> followed
    /// by <c>lines.push(…)</c>.
    /// <para>
    /// A capacity puts nothing in the list, but C# evaluates it before the list's elements and the
    /// constructor refuses a negative one, so a capacity that is not a constant the list takes reaches
    /// the runtime first (<see cref="Eq.ListCapacity"/>), and the array after it. It was dropped unread:
    /// <c>new List&lt;int&gt;(Capacity()) { Item() }</c> never called <c>Capacity</c>, and a negative one
    /// built a list where .NET throws.
    /// </para>
    /// </summary>
    private static JsExpr Listed(BaseObjectCreationExpressionSyntax creation, IReadOnlyList<JsExpr> arguments,
        IReadOnlyList<JsExpr> elements, ConversionContext context)
    {
        if (arguments.Count != 1) return JsExpr.Array(elements);
        if (!IsCapacityArgument(creation, context))
        {
            context.UsedHelpers.Add(Eq.Import);
            var copy = JsExpr.Call(JsExpr.Identifier(Eq.ListCopy), arguments[0]);
            return elements.Count == 0 ? copy : JsExpr.Array([JsExpr.Spread(copy), .. elements]);
        }
        if (IsCapacityTaken(creation, context)) return JsExpr.Array(elements);
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Template("({0}, {1})", [JsExpr.Call(JsExpr.Identifier(Eq.ListCapacity), arguments[0]), JsExpr.Array(elements)]);
    }

    /// <summary>Whether a list's capacity is a constant its constructor takes: nothing to evaluate,
    /// nothing to refuse. Read from the bound tree, or from an integer literal where no model binds.</summary>
    private static bool IsCapacityTaken(BaseObjectCreationExpressionSyntax creation, ConversionContext context) =>
        creation.ArgumentList?.Arguments is [{ Expression: var capacity }]
        && (context.SemanticHelper.GetOperation(capacity)?.ConstantValue is { HasValue: true, Value: int and >= 0 }
            || capacity is LiteralExpressionSyntax { Token.Value: int and >= 0 });

    /// <summary>A target-typed list's constructor arguments, converted in its parameters' order.</summary>
    private static IReadOnlyList<JsExpr> ListArguments(BaseObjectCreationExpressionSyntax creation, ConversionContext context) =>
        creation.ArgumentList is { Arguments.Count: > 0 } ? OrderedArguments(creation, context) : [];

    /// <summary>
    /// Values that stand where ONE expression is read, as they always stood: the only one, or all of
    /// them spliced in as text, a comma expression, for a node constructed with arguments.
    /// </summary>
    private static JsExpr Spliced(IReadOnlyList<JsExpr> values) =>
        values.Count == 1 ? values[0] : JsExpr.Opaque(string.Join(", ", values.Select(JsExprWriter.Write)));

    /// <summary>Whether <paramref name="ctor"/> is the constructor without parameters of a struct that has another one with
    /// them, a positional record struct's: C# zeroes the struct, and its twin's one constructor takes the members by position.</summary>
    private static bool IsZeroOfAPositionalStruct(IMethodSymbol ctor) =>
        ctor.Parameters.IsEmpty
        && ctor.ContainingType is { IsValueType: true } type
        && type.InstanceConstructors.Any(other => !other.Parameters.IsEmpty);

    /// <summary>
    /// The defaults of the parameters <paramref name="parts"/> does not reach yet, so the config object that
    /// follows lands in the twin's trailing slot. Counted from the arguments EMITTED, never from the ones the
    /// syntax wrote: a named argument fills the parameter it names, wherever it is written, and a count of
    /// the written ones put the defaults in twice and the config past the constructor's arity, where nothing
    /// reads it. `new Positioned(x, bottom: 0, start: 0) { … }` met it first, and `new TextRun(code,
    /// Mono: true) { … }` lost its initializer to it on the vocabulary's own path (#1756). The one rule for
    /// every construction that hands an initializer to the twin as its config.
    /// <para>
    /// Counted over the parameters the twin's constructor HAS, too: a component's dependencies leave its signature
    /// (<see cref="LeavesOut"/>), and counted over the C# ones `new Quark(clock, mood: "x") { Size = 3 }` put one
    /// default too many before the config, past the twin's last parameter, and `new Quark(clock) { … }` handed
    /// `mood` the clock's default, <c>null</c> (#1827).
    /// </para>
    /// </summary>
    private static void FillToArity(List<JsExpr> parts, IMethodSymbol ctor, ConversionContext context)
    {
        var declares = DeclaresDependency(ctor);
        var kept = ctor.Parameters.Where(parameter => !LeavesOut(parameter, declares)).ToList();
        for (var i = parts.Count; i < kept.Count; i++) parts.Add(DefaultOf(kept[i], context));
    }

    /// <summary>A parameter's C# default as the literal a skipped argument is filled with
    /// (<see cref="DefaultLiteralFor"/>).</summary>
    private static JsExpr DefaultOf(IParameterSymbol parameter, ConversionContext context) =>
        JsExpr.Literal(DefaultLiteralFor(parameter, context));

    /// <summary>Type names whose creations lower to JS literals (an array or an object) — a collection
    /// initializer on THESE is the literal itself, never Add-per-element on a constructed node. A set is
    /// HashSetStrategy's.</summary>
    private static bool IsCollectionLikeTypeName(string typeName) =>
        typeName.StartsWith("List<") || typeName.Contains(".List<")
        || typeName.StartsWith("IEnumerable<") || typeName.Contains(".IEnumerable<")
        || typeName.Contains("Collection<");

    /// <summary>
    /// C# collection-initializer semantics, exactly: construct, then one <c>add(…)</c> per element —
    /// <c>(($n) =&gt; { $n.add(a); $n.add(b); return $n; })(new Column(12))</c>. A two-expression
    /// element (<c>{ key, value }</c>) is the two-argument Add overload. Works for every class with
    /// an Add: the vocabulary twins ship <c>add()</c>, and a user class transpiles its own.
    /// <para>
    /// The arrow is a block of statements, each <c>add</c> carrying the element it adds, so a
    /// breakpoint on a child's line binds and a lambda among the elements keeps its lines (#492).
    /// The elements convert one level in, where the block lays them out.
    /// </para>
    /// </summary>
    internal static JsExpr AddPerElementConstruction(
        InitializerExpressionSyntax initializer, JsExpr construction, ConversionContext context)
    {
        var node = JsExpr.Identifier("$n");
        var adds = context.Converter.InBlock(() => initializer.Expressions
            .Select(element => JsStatement.Expression(JsExpr.Call(JsExpr.Member(node, "add"),
                element is InitializerExpressionSyntax pair
                    ? pair.Expressions.Select(e => context.Converter.ConvertIr(e)).ToList()
                    : [context.Converter.ConvertIr(element)])) with { Origin = element })
            .ToList());
        return JsExpr.Call(JsExpr.ArrowBlock("$n", JsStatement.Block([.. adds, JsStatement.Return(node)]),
            context.Layout, context.Depth), construction);
    }

    /// <summary>
    /// Converts a creation's arguments in the CONSTRUCTOR's parameter order. JS has no named arguments,
    /// so `new Button("x", onPressed: f)` must emit `f` at the parameter's real position with the
    /// skipped parameters filled from their C# defaults (`'primary'`, `'medium'`) — emitting call-site
    /// order would silently bind values to the wrong parameters. Without a resolvable constructor
    /// symbol or named arguments, syntactic order passes through untouched.
    /// </summary>
    /// <summary>
    /// Is the single argument a CAPACITY (an int) rather than a source collection or a comparer?
    /// Answered from the resolved constructor, not from the way the expression looks: `new
    /// List&lt;string&gt;(other.Count)` and `new List&lt;string&gt;(other)` are one character apart.
    /// </summary>
    private static bool IsCapacityArgument(BaseObjectCreationExpressionSyntax creation, ConversionContext context)
    {
        if (creation.ArgumentList?.Arguments.Count != 1) return false;
        if (context.SemanticHelper.GetSymbol(creation) is IMethodSymbol { Parameters.Length: 1 } ctor)
            return ctor.Parameters[0].Type.SpecialType == SpecialType.System_Int32;
        // No symbol (a partial semantic model): an integer literal is still unambiguous.
        return context.SemanticHelper.GetType(creation.ArgumentList.Arguments[0].Expression)
            is { SpecialType: SpecialType.System_Int32 };
    }

    /// <summary>
    /// A construction of a value the browser holds as data: each argument fills the member its
    /// parameter is named for (a positional record's parameter IS its member), the initializer the
    /// members it assigns after them, and every other member starts as its type's default. A parameter
    /// with no member of its name has nowhere to go, and dropping its value would build a wrong colour
    /// in silence, so it stops the build.
    /// <para>
    /// C# evaluates the arguments in the order they are written and the initializer after them, and a
    /// literal evaluates its members in ITS order. Where those differ and a value may have an effect (a
    /// named argument out of place, an argument the initializer then overwrites), every value is bound
    /// first, in the written order, and the literal reads the bindings.
    /// </para>
    /// </summary>
    private static JsExpr DataConstruction(BaseObjectCreationExpressionSyntax creation, INamedTypeSymbol data, ConversionContext context) =>
        // Plain data holds numbers and strings, never a lambda, so its values stay text for now.
        JsExpr.Opaque(DataLiteral(creation, data, context));

    private static string DataLiteral(BaseObjectCreationExpressionSyntax creation, INamedTypeSymbol data, ConversionContext context)
    {
        var members = data.DataMembers().Select(member => member.Name).ToList();
        var written = new List<(string Member, string Js, ExpressionSyntax Source)>();
        if (creation.ArgumentList is { } list && context.SemanticHelper.GetSymbol(creation) is IMethodSymbol ctor)
        {
            for (var i = 0; i < list.Arguments.Count; i++)
            {
                var argument = list.Arguments[i];
                // A positional argument's slot is its list position: C# allows one after a named
                // argument only when that one sits in its own position.
                var parameter = argument.NameColon is { } named
                    ? ctor.Parameters.FirstOrDefault(p => p.Name == named.Name.Identifier.ValueText)
                    : i < ctor.Parameters.Length ? ctor.Parameters[i] : null;
                if (parameter is null) continue;
                if (!members.Contains(parameter.Name))
                {
                    context.Report(argument, ConversionSeverity.Error, "EQ1004",
                        $"'{data.Name}' is plain data in the browser, built from its members by name, and its "
                        + $"constructor's parameter '{parameter.Name}' names none of them.");
                    return "undefined";
                }
                written.Add((parameter.Name, context.Converter.ConvertExpression(argument.Expression), argument.Expression));
            }
        }
        if (creation.Initializer is { } initializer)
            foreach (var assignment in initializer.Expressions.OfType<AssignmentExpressionSyntax>())
                if (context.SemanticHelper.GetSymbol(assignment.Left) is { } member && members.Contains(member.Name))
                    written.Add((member.Name, context.Converter.ConvertExpression(assignment.Right), assignment.Right));

        var order = written.Select(value => members.IndexOf(value.Member)).ToList();
        var inOrder = order.Distinct().Count() == order.Count && order.SequenceEqual(order.OrderBy(index => index));
        if (inOrder || written.All(value => HasNoEffect(value.Source, context)))
        {
            var last = written.GroupBy(value => value.Member).ToDictionary(group => group.Key, group => group.Last().Js);
            return TwinData.Literal(data,
                member => last.TryGetValue(member.Name, out var value) ? value : null,
                type => DefaultValue.Of(type, context));
        }

        // `$0`, `$1`…: no C# name can take one, so nothing a value names is shadowed.
        var bound = written.Select((value, index) => (value.Member, Name: $"${index}")).ToList();
        var lastBound = bound.GroupBy(value => value.Member).ToDictionary(group => group.Key, group => group.Last().Name);
        var literal = TwinData.Literal(data,
            member => lastBound.TryGetValue(member.Name, out var name) ? name : null,
            type => DefaultValue.Of(type, context));
        return $"(({string.Join(", ", bound.Select(value => value.Name))}) => ({literal}))({string.Join(", ", written.Select(value => value.Js))})";
    }

    /// <summary>Whether evaluating the expression can do nothing but produce its value: a constant, or
    /// a name bound to a local, a parameter or a field.</summary>
    private static bool HasNoEffect(ExpressionSyntax expression, ConversionContext context) =>
        context.SemanticHelper.TryGetConstantValue(expression, out _)
        || expression is IdentifierNameSyntax && context.SemanticHelper.GetSymbol(expression) is ILocalSymbol or IParameterSymbol or IFieldSymbol;

    private static IReadOnlyList<JsExpr> OrderedArguments(BaseObjectCreationExpressionSyntax creation, ConversionContext context)
    {
        var args = creation.ArgumentList!.Arguments;
        var symbol = context.SemanticHelper.GetSymbol(creation) as IMethodSymbol;

        // A COMPONENT's constructor loses its dependencies on the way out — the emitted one resolves
        // them from the container instead — so every argument standing in a dependency's place has
        // to go with them, or the ones after it slide into the wrong parameters. That was
        // `new Quark(clock, mood, size)` arriving as `(mood = clock, size = 'happy')`, which is not
        // a type error in either language and shows up as `dp.toFixed is not a function`.
        //
        // It runs through the SLOT path rather than beside it, so the drop is by PARAMETER and the
        // form a developer chose — positional, named, mixed, or omitted — cannot change the answer.
        var dropping = symbol is not null && DeclaresDependency(symbol);
        // One the twin does not take is not converted either: the factory the SDK writes hands
        // `CapabilityScope.Require<IClock>("Card")` to it, a call only a host makes, and the page that composed the
        // card was refused for an argument nothing wrote (the second review of #2890).
        var leftOut = dropping
            ? BoundArguments.InPlaces(args, symbol!).Where((_, i) => LeavesOut(symbol!.Parameters[i], dropping))
                .SelectMany(place => place ?? []).ToHashSet()
            : [];
        // A collection handed whole to a params parameter is spread into the twin's rest parameter:
        // `new FontFamily("Brand", [regular, italic])` held one file, an array, where C# holds two.
        var converted = args.Select((a, i) => leftOut.Contains(i) ? JsExpr.Identifier("undefined") : BoundArguments.Convert(a, context))
            .ToList();
        // The elements a call lists for a params parameter that is an array go to it packed (#1192).
        if (!dropping && !args.Any(a => a.NameColon != null)) return BoundArguments.Packed(creation, converted, symbol, context);

        if (symbol is not { } ctor) return converted;

        var places = BoundArguments.InPlaces(args, ctor);

        // A dependency slot is not filled with a default — it is REMOVED, because the parameter
        // it stood in front of is gone from the emitted signature too.
        var keep = Enumerable.Range(0, places.Length)
            .Where(i => !LeavesOut(ctor.Parameters[i], dropping))
            .ToList();

        var lastSet = keep.FindLastIndex(i => places[i] != null);
        // Each argument is evaluated in the order it is written, as C# evaluates it (#1071).
        return BoundArguments.PassedInPlaces(args, converted, places, keep.Take(lastSet + 1),
            ordinal => DefaultOf(ctor.Parameters[ordinal], context), BoundArguments.PackedPlace(creation, ctor, context), context);
    }

    /// <summary>
    /// Whether this constructor belongs to a COMPONENT and declares a dependency — the only case
    /// where the emitted signature differs from the one the call site was written against. A component is what the
    /// parser writes one's twin for, asked of the model (<see cref="TypeSymbolExtensions.IsUiComponent"/>): a walk of
    /// the bases' names here answered beside it, and could not tell an app's own class named <c>UiComponent</c> from the
    /// vocabulary's. One rule answers for the parser and the construction site now, so the two never disagree (#1839).
    /// </summary>
    private static bool DeclaresDependency(IMethodSymbol ctor) =>
        ctor.ContainingType.IsUiComponent() && ctor.Parameters.Any(p => CapabilityRule.IsDependency(p.Type));

    /// <summary>
    /// Whether the twin's constructor leaves this parameter out of its signature: a dependency, when its constructor
    /// is a component's that declares one (<see cref="DeclaresDependency"/>, asked once per construction), which the
    /// twin resolves in its body from the container. The one rule both the arguments a call passes and the defaults
    /// before its config are counted by.
    /// </summary>
    private static bool LeavesOut(IParameterSymbol parameter, bool declaresDependency) =>
        declaresDependency && CapabilityRule.IsDependency(parameter.Type);

    /// <summary>The TS literal for a parameter's C# default value: the constant it is in the parameter's
    /// type (<see cref="ConstantLiteral"/>), an enum's in the enum's representation. Shared with
    /// InvocationStrategy (named INVOCATION arguments reorder the same way creations do).</summary>
    internal static string DefaultLiteralFor(IParameterSymbol parameter, ConversionContext context)
    {
        // A non-nullable STRUCT parameter defaulted with `= default` (BoxStyle, EdgeInsets…) must
        // fill as `undefined`, never `null`: the hand-written twin declares its own default
        // (`style: BoxStyle = new BoxStyle()`), which `undefined` triggers and an explicit `null`
        // silently bypasses — the null then walks into the lowering as a style.
        if (parameter.HasExplicitDefaultValue && parameter.ExplicitDefaultValue is null
            && parameter.Type is { IsValueType: true }
            && parameter.Type.OriginalDefinition?.SpecialType != SpecialType.System_Nullable_T)
            return "undefined";
        if (!parameter.HasExplicitDefaultValue || parameter.ExplicitDefaultValue is null) return "null";

        // The constant in the parameter's type: a decimal default was written as a number, a long as a
        // number, a float as its own shortest text, a char with no quotes (a bare identifier), a string
        // with a quote in it as a broken literal, and a [Flags] member as a name its enum never holds.
        return ConstantLiteral.Write(parameter.ExplicitDefaultValue, parameter.Type, context) ?? "null";
    }

    /// <summary>
    /// Whether eqc writes the twin of <paramref name="type"/>: one the source declares, one from a
    /// namespace it transpiles whole into the runtime, or one the vocabulary marks
    /// <c>[TwinIsTranspiled]</c> (#592). Its constructor is the C# constructor and its methods are the
    /// type's; a vocabulary twin is hand-written and takes a trailing config object.
    /// </summary>
    internal static bool TwinIsWritten(ITypeSymbol? type) =>
        type is not null
        && (type.Locations.Any(location => location.IsInSource)
            || type.TwinIsTranspiled()
            || type.IsTranspiledRuntime());

    /// <summary>
    /// A record or a struct built as C# builds it (#413): the constructor the call binds, with its
    /// arguments in its parameters' order, then the object initializer applied to what it built
    /// (<see cref="ObjectInitializer"/>). The twin's constructor is the C# constructor, so it runs
    /// every initializer itself; a member's value was a constructor argument once, which made an
    /// initializer the default of a parameter, run only when the initializer did not set the member.
    /// <para>
    /// A struct built by its implicit parameterless constructor is its zero, as C# builds it: none of
    /// its initializers runs, and none of its constructors, so it is the default the type has.
    /// </para>
    /// </summary>
    private static JsExpr BuildValueTypeConstruction(BaseObjectCreationExpressionSyntax creation, ITypeSymbol type, ConversionContext context)
    {
        var ctor = context.SemanticHelper.GetSymbol(creation) as IMethodSymbol;

        var constructed = JsExpr.Identifier(type.Name);
        // The abstract VOCABULARY (BoxStyle, EdgeInsets, …) is runtime-provided by a HAND-WRITTEN TS
        // twin that takes a trailing CONFIG OBJECT, the shape UI-component classes accept
        // (`new Row(gap, { height: … })`). Positional args pass through.
        if (!TwinIsWritten(type)
            && type.IsVocabulary())
        {
            // Each way out of this branch writes the name once, so it is registered here (#830, #1989); the
            // construction below names it itself.
            if (type is INamedTypeSymbol vocabulary) vocabulary.RegisterIntroduced(context);
            var parts = new List<JsExpr>();
            if (creation.ArgumentList != null)
                parts.AddRange(OrderedArguments(creation, context));
            var specs = HydrationSpecs(creation, type, context);
            if (creation.Initializer != null)
            {
                // The config object rides the TRAILING slot: a call that supplied fewer positional
                // arguments than the constructor's arity must first fill the skipped parameters
                // from their C# defaults — otherwise `new TransitionSpec(channels, 300) { Easing = … }`
                // emits the config in the `delayMs` slot and the easing silently reverts to default.
                // `new EdgeInsets { Start = 4 }` calls the constructor every struct has, which takes nothing, on a
                // twin whose constructor takes the members by position: a config handed to it would be read as the
                // first of them. The zero twin is built and the initializer is assigned to it, below.
                if (ctor is not null && !IsZeroOfAPositionalStruct(ctor))
                {
                    FillToArity(parts, ctor, context);
                    parts.AddRange(specs);
                    parts.Add(context.Converter.ConvertIr(creation.Initializer));
                    return JsExpr.New(constructed, parts);
                }

                // A positional struct's zero (above), or no resolvable constructor (standalone CompileSource, no
                // references — the playground's mode): the arity is unknowable, so the trailing slot is a trap —
                // `new Text(content, role) { Tabular = true }` landed the config in the COLOR
                // parameter. Object.assign after construction is the C# initializer's exact
                // semantics and needs no arity at all.
                var config = context.Converter.ConvertIr(creation.Initializer);
                return JsExpr.Call(JsExpr.Identifier("Object.assign"), JsExpr.New(constructed, parts), config);
            }
            if (specs.Count > 0)
            {
                // The specs follow EVERY constructor parameter, so a skipped one is filled first.
                if (ctor is not null)
                    for (var i = parts.Count; i < ctor.Parameters.Length; i++)
                        parts.Add(DefaultOf(ctor.Parameters[i], context));
                parts.AddRange(specs);
            }
            return JsExpr.New(constructed, parts);
        }

        var construction = Construction(creation, type, ctor, context);
        return creation.Initializer is { } initializer
            ? ObjectInitializer.Apply(construction, initializer, context)
            : construction;
    }

    /// <summary>
    /// The hydration specs a vocabulary twin takes after its constructor's parameters, one for each
    /// type argument whose parameter carries <c>[HydratesTypeArgument]</c> (#291): the C# type is
    /// erased in JavaScript, and the twin revives what it receives of that type with the spec a Server
    /// Action's result is revived with. <c>null</c> where the argument needs no revival.
    /// <para>
    /// An argument that names a type parameter is refused (EQ2013): where the twin is built, the type
    /// is erased, so its spec would be null and every value it receives would pass through unrevived.
    /// A helper as natural as <c>static ServerTopic&lt;T&gt; Topic&lt;T&gt;(string name) =&gt; new(name)</c>
    /// built every topic that way, and the build was green.
    /// </para>
    /// </summary>
    private static IReadOnlyList<JsExpr> HydrationSpecs(BaseObjectCreationExpressionSyntax creation, ITypeSymbol type,
        ConversionContext context)
    {
        var specs = new List<JsExpr>();
        foreach (var argument in type.HydratedTypeArguments())
        {
            if (argument.MentionsTypeParameter())
                context.Report(creation, ConversionSeverity.Error, "EQ2013",
                    $"'{type.ToDisplayString()}' is built where its type argument '{argument.ToDisplayString()}' is a type " +
                    "parameter, which JavaScript erases, so what it receives could not be revived as that type. Build it " +
                    "where the type argument is a concrete type, as in a static member of the type that declares the topic.");
            specs.Add(JsExpr.Opaque(HydrationSpec.Of(argument, context.UsedAppTypes, context.UsedRuntimeTypes, context.WrittenTwins.Wrote) ?? "null"));
        }
        return specs;
    }

    /// <summary>
    /// The call of a twin eqc writes with its C# constructors (<see cref="TwinConstructor"/>): the
    /// constructor the call binds, its arguments as the bound tree binds them (BoundArguments), and the
    /// syntax's own order where there is no model to ask. A struct built by its implicit parameterless
    /// constructor is its zero.
    /// </summary>
    private static JsExpr Construction(BaseObjectCreationExpressionSyntax creation, ITypeSymbol type, IMethodSymbol? ctor,
        ConversionContext context, JsExpr? types = null) =>
        type.IsValueType && ctor is { IsImplicitlyDeclared: true, Parameters.Length: 0 } && TwinIsWritten(type)
            ? JsExpr.Opaque(DefaultValue.Of(type, context))
            : BoundArguments.Of(context.SemanticHelper.GetOperation(creation), argument => context.Converter.ConvertIr(argument)) is { } bound
                ? bound.New(TwinOf(type, context), types)
                : types is null
                    ? JsExpr.New(JsExpr.Identifier(TwinOf(type, context)), ConstructorArguments(creation, ctor, context))
                    : JsExpr.Call(JsExpr.Identifier(Eq.ExceptionConstruct),
                        [JsExpr.Identifier(TwinOf(type, context)), types, .. ConstructorArguments(creation, ctor, context)]);

    /// <summary>The name <c>new</c> writes, registered as the type it builds where it is a twin a module imports,
    /// which imports it and records the write (#830, #1989), and recorded as text otherwise, unless the twin that named
    /// it registered it already.</summary>
    private static JsExpr Constructed(ITypeSymbol? created, string name, bool introduced, ConversionContext context)
    {
        if (!introduced)
        {
            if (created is INamedTypeSymbol named && named.TwinReference() == name && Imported(named)) named.RegisterIntroduced(context);
            else context.WrittenTwins.Wrote(created, name);
        }
        return JsExpr.Identifier(name);
    }

    /// <summary>Whether a module imports <paramref name="named"/>'s twin: one of the source, a renamed twin, or one the
    /// runtime provides. A .NET class is none of them, and registered it would be taken for the app's own class of its
    /// name.</summary>
    private static bool Imported(INamedTypeSymbol named) =>
        named.RenamedTwin() is not null || named.Locations.Any(location => location.IsInSource) || named.IsRuntimeProvided();

    /// <summary>The name a construction calls, its type's twin's: named by its owner where it is nested
    /// (#584), and imported from there, and the type's own name otherwise.</summary>
    private static string TwinOf(ITypeSymbol type, ConversionContext context)
    {
        if (type is not INamedTypeSymbol named) return type.Name;
        // The construction writes the twin's name, so it registers it: the module imports what it builds, from the
        // runtime or from a sibling, and the write is on record (#830, #1989). A target-typed `new(0.7f, 0.35f)` has
        // no type in its syntax, and a `Point` built so was written with nothing importing it. Only a twin a module
        // imports is registered (Imported).
        if (Imported(named)) named.RegisterIntroduced(context);
        return named.TwinReference();
    }

    /// <summary>
    /// Whether <paramref name="type"/> is a class whose twin eqc writes with its C# constructors
    /// (<see cref="TwinConstructor"/>, #583), which is built as a record is
    /// (<see cref="BuildClassConstruction"/>), an exception class of the app's among them (#611). A node
    /// of the tree, a component and a component's state take their initializer as the props the
    /// runtime's classes take, and the vocabulary's hand-written twins take a config object of their own.
    /// </summary>
    internal static bool IsBuiltAsCSharp(INamedTypeSymbol type) =>
        type is { TypeKind: TypeKind.Class, IsRecord: false, IsStatic: false }
        && TwinIsWritten(type)
        && !type.IsVisualNode() && !type.IsComponentState();

    /// <summary>
    /// A plain class built as C# builds it (#582): the constructor the call binds, then the object
    /// initializer applied to what it built (<see cref="ObjectInitializer"/>), or the elements of a
    /// collection initializer added to it, each through its <c>Add</c>.
    /// </summary>
    private static JsExpr BuildClassConstruction(BaseObjectCreationExpressionSyntax creation, INamedTypeSymbol type,
        ConversionContext context)
    {
        // A construction of a generic exception class hands its base the types it is, before the
        // constructor's body runs (#611, #708), which a type parameter among them cannot say (EQ2014).
        JsExpr? types = null;
        if (ExceptionTypes.HasTwin(type, context))
        {
            ExceptionTypes.RefuseOpen(type, creation, tested: false, context);
            types = ExceptionTypes.ConstructedTypes(type, context);
        }
        var construction = Construction(creation, type, context.SemanticHelper.GetSymbol(creation) as IMethodSymbol, context, types);
        return creation.Initializer switch
        {
            null => construction,
            { RawKind: (int)SyntaxKind.CollectionInitializerExpression } collection => AddPerElementConstruction(collection, construction, context),
            var initializer => ObjectInitializer.Apply(construction, initializer, context),
        };
    }

    /// <summary>
    /// A twin constructor's arguments, in its parameters' order: a NAMED argument fills the parameter
    /// it names, the unnamed ones fill by position, a parameter the call skips is passed
    /// <c>undefined</c>, which lets the twin's own default run in its module (#385), and the ones
    /// after the last argument are left out. Filling by WRITTEN order put `Sortable: true` in the
    /// align slot of `new DataColumn("Customer", track, Sortable: true)`: the column stopped being
    /// sortable on the client only, and hydration failed on the header it rendered.
    /// <para>
    /// A <c>params</c> parameter is a rest parameter on the twin, so a collection handed whole, which C#
    /// also allows, is spread, or it would arrive as one element (an invocation does the same).
    /// </para>
    /// </summary>
    private static IReadOnlyList<JsExpr> ConstructorArguments(BaseObjectCreationExpressionSyntax creation, IMethodSymbol? ctor,
        ConversionContext context)
    {
        if (creation.ArgumentList is not { Arguments.Count: > 0 } list) return [];
        var converted = list.Arguments.Select(argument => BoundArguments.Convert(argument, context)).ToList();
        if (ctor is null || !list.Arguments.Any(argument => argument.NameColon != null))
            return BoundArguments.Packed(creation, converted, ctor, context);

        var places = BoundArguments.InPlaces(list.Arguments, ctor);
        var last = Array.FindLastIndex(places, place => place != null);
        // Each argument is evaluated in the order it is written, as C# evaluates it (#1071).
        return BoundArguments.PassedInPlaces(list.Arguments, converted, places, Enumerable.Range(0, last + 1), _ => Undefined,
            BoundArguments.PackedPlace(creation, ctor, context), context);
    }

    /// <summary>The two types the runtime has the shape of alone (<see cref="TypeSymbolExtensions.IsAShape"/>).</summary>
    private const string NodeShape = "HtmlNode", ContextShape = "RenderContext";

    /// <summary>A value of a type the runtime has the shape of alone: a node is the object of the members
    /// <paramref name="members"/> names, and a context answers no service.</summary>
    private static JsExpr Shape(string name, IReadOnlyList<JsExpr> members) =>
        name == ContextShape ? JsExpr.Opaque("{ getService: () => null }")
        : members.Count == 0 ? JsExpr.Object([]) : Spliced(members);

    private JsExpr ConvertImplicit(ImplicitObjectCreationExpressionSyntax creation, ConversionContext context)
    {
        var ms = context.SemanticHelper.GetSymbol(creation) as IMethodSymbol;
        // The constructed type's OWN definition, its type parameters and not its arguments: a list is a
        // list by what it is, and `ServerTopic<List<long>>` was built as an empty array because its
        // argument's text holds `List<`.
        var typeDisplay = ms?.ContainingType.OriginalDefinition.ToDisplayString() ?? context.ExpectedType ?? "";

        // TARGET-TYPED construction is the same naming, spelled shorter: `Matrix2D m = new(…)`.
        // The explicit path was fenced and this one was not, so the type came back by inference and
        // went straight to an emit — which is the third time the host-only fence has been found
        // guarding some of the ways a symbol can be named and reading like protection for all.
        // Found in review of that fix.
        if (ms?.ContainingType.ReportIfHostOnlyType(creation, context) == true) return Undefined;
        if (ms?.ContainingType is { } keptOutTarget && keptOutTarget.ReportIfKeptOut(creation, context)) return Undefined;
        // A class with no module and no twin, as the explicit form refuses it (#822), asked of the symbol as
        // there: a list is the array of its elements (ReportIfTwinless), and a type whose NAME holds
        // "Collection<" was let through and built as an empty array, a package's included (Copilot's review
        // of #958).
        if (ms?.ContainingType is { } twinless && ReportIfTwinless(twinless, creation, context))
            return Undefined;

        // `HtmlNode Item() => new() { … }`, as the explicit form: the name is no value to construct.
        if (ms?.ContainingType is { } shape && shape.IsAShape())
            return Shape(shape.Name, creation.Initializer is { } initializer ? [context.Converter.ConvertIr(initializer)] : []);

        // `Color c = new(1, 2, 3, 4)` builds the data as the explicit form does.
        if (ms?.ContainingType is { } dataTarget && dataTarget.TwinIsData())
            return DataConstruction(creation, dataTarget, context);

        if (creation.Initializer != null)
        {
            var target = ms?.ContainingType;

            // Records and user structs keep full value semantics: built exactly like the explicit
            // `new T(...) { … }` path, the constructor and then the initializer applied to it.
            if (target is { IsRecord: true }
                || (target is { TypeKind: TypeKind.Struct } && target.IsStructuralValueType()))
            {
                return BuildValueTypeConstruction(creation, target, context);
            }

            // A plain class eqc writes, as the explicit `new C(…) { … }` builds it.
            if (target is not null && IsBuiltAsCSharp(target))
                return BuildClassConstruction(creation, target, context);

            // A named class target (`Badge b = new(0, 99, variant) { Dot = true }`) must CONSTRUCT —
            // ordered args, skipped parameters filled from their C# defaults, initializer as the
            // trailing config object (the runtime component classes' contract). Delegating to the
            // initializer here would silently return a bare object instead of an instance.
            if (target is { SpecialType: SpecialType.None, TypeKind: TypeKind.Class }
                && !typeDisplay.Contains("List<")
                && !typeDisplay.Contains("IEnumerable<") && !typeDisplay.Contains("Collection<"))
            {
                var ctorArgs = creation.ArgumentList is { Arguments.Count: > 0 }
                    ? OrderedArguments(creation, context).ToList()
                    : new List<JsExpr>();
                // Target-typed `new(gap) { a, b }` on a node class: Add-per-element, exactly like
                // the explicit form — the trailing config slot is for OBJECT initializers only.
                if (creation.Initializer.Kind() == SyntaxKind.CollectionInitializerExpression)
                {
                    return AddPerElementConstruction(creation.Initializer,
                        JsExpr.New(JsExpr.Identifier(TwinOf(target, context)), ctorArgs), context);
                }
                // An initializer that adds to a member or writes an entry, applied once the object
                // exists, as the explicit form applies it (#462), to the construction as IR: written as
                // text, a lambda among its arguments lost every line of its block from the map.
                if (TwinIsWritten(target) && !ObjectInitializer.OnlyAssigns(creation.Initializer))
                    return ObjectInitializer.Apply(JsExpr.New(JsExpr.Identifier(TwinOf(target, context)), ctorArgs), creation.Initializer, context);
                if (ms != null) FillToArity(ctorArgs, ms, context);
                ctorArgs.Add(context.Converter.ConvertIr(creation.Initializer));
                return JsExpr.New(JsExpr.Identifier(TwinOf(target, context)), ctorArgs);
            }

            // A list one of whose elements an extension adds, as the explicit form applies it.
            if (ListAddedByAnExtension(creation.Initializer, target, context) is { } listed)
                return ObjectInitializer.Apply(Listed(creation, ListArguments(creation, context), [], context), listed, context);

            // A list, as the explicit form builds one: what its constructor copies, then its elements.
            if (IsList(target)) return ListLiteral(creation, ListArguments(creation, context), context);

            // `new() { … }` on a collection (or with no resolvable named target) → the initializer IS
            // the value. A dictionary target is DictionaryStrategy's.
            return context.Converter.ConvertIr(creation.Initializer);
        }

        // A list with no initializer: the copy of its source, or an empty one.
        if (IsList(ms?.ContainingType)) return ListLiteral(creation, ListArguments(creation, context), context);

        // Collection target with no initializer → empty literal.
        if (typeDisplay.Contains("List<") || typeDisplay.Contains("IEnumerable<") ||
            typeDisplay.Contains("Collection<") || typeDisplay.TrimEnd('?').EndsWith("[]"))
        {
            return JsExpr.Array([]);
        }
        // Records and user structs go the SAME way they do with an initializer, and the same way the
        // explicit `new T(...)` does. Converting the arguments here in written order was the third
        // copy of that rule and the one that was wrong.
        if (ms?.ContainingType is { IsRecord: true } record)
            return BuildValueTypeConstruction(creation, record, context);
        if (ms?.ContainingType is { TypeKind: TypeKind.Struct } value && value.IsStructuralValueType())
            return BuildValueTypeConstruction(creation, value, context);
        if (ms?.ContainingType is { } plain && IsBuiltAsCSharp(plain))
            return BuildClassConstruction(creation, plain, context);

        // Target-typed `new(args)` on a named type: `Item _x = new(9, "z")` → `new Item(9, 'z')`, a
        // nested one (a component among them) by its twin's name, imported from there (#584).
        var args = creation.ArgumentList is { Arguments.Count: > 0 }
            ? OrderedArguments(creation, context)
            : [];
        var typeName = ms?.ContainingType is { } created ? TwinOf(created, context) : null;
        if (string.IsNullOrEmpty(typeName) || typeName == "Object")
        {
            // No semantic info: fall back to the field/var's declared type (without nullability/generics noise).
            var et = (context.ExpectedType ?? "").Trim().TrimEnd('?');
            if (et.Contains("<")) et = et.Substring(0, et.IndexOf('<'));
            typeName = string.IsNullOrEmpty(et) ? null : et;
        }
        if (!string.IsNullOrEmpty(typeName))
        {
            return JsExpr.New(JsExpr.Identifier(typeName), args);
        }

        return JsExpr.Object([]);
    }

    public int Priority => 5;
}
