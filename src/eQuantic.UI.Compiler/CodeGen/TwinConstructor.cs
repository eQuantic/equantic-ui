using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// A type's C# constructors as the one constructor its twin has, built as IR for every emitter that
/// writes a twin eqc builds: a record's and a struct's (<see cref="RecordTypeEmitter"/>, #413) and a
/// plain class's (<see cref="TypeScriptEmitter"/>, #583). JavaScript has ONE constructor, so the twin's
/// is a branch per C# constructor on how many arguments arrived: each one that does its own work (a
/// <see cref="Root"/>) binds its parameters, starts the type's state, calls its base's constructor with
/// its own arguments and runs its body, and each one that chains with `: this(…)` (an
/// <see cref="Alternate"/>) evaluates the chain's arguments into its root's parameters and runs its own
/// body after the root's. A constructor the branch cannot tell apart from another, because it takes a
/// count of arguments the other takes too, or one that chains to a constructor that chains in turn, is
/// refused (EQ1009).
/// <para>
/// It was the record emitter's, as text, while a plain class kept its widest constructor, a trailing
/// config object and a `super()` with no arguments: `Money() : this(100)` built a Money of no cents,
/// `: base(x * 2)` passed the base nothing, and a class's primary constructor was not read at all.
/// </para>
/// </summary>
internal sealed class TwinConstructor
{
    private readonly CSharpToJsConverter _converter;
    private readonly MethodLowering _lowering;
    private readonly Func<SyntaxNode, SemanticModel?> _modelFor;
    private readonly bool _annotations;
    private readonly JsLayout _layout;
    private readonly Func<TypeSyntax?, string>? _parameterType;

    /// <param name="converter">The converter the C# goes through.</param>
    /// <param name="lowering">The method lowering of the emitter, which writes a parameter as its target does.</param>
    /// <param name="modelFor">The model that can answer about a node, or null where none can.</param>
    /// <param name="annotations">Whether the twin is TypeScript.</param>
    /// <param name="layout">The layout the emitter writes the constructor in, which a function
    /// nested in it (a root's own body, run in a function of its own) is laid out in too.</param>
    /// <param name="parameterType">The TypeScript a parameter's declared type is, where the twin's
    /// constructor names its parameters' types; null types every one of them <c>any</c>, as a record's
    /// twin does.</param>
    public TwinConstructor(CSharpToJsConverter converter, MethodLowering lowering, Func<SyntaxNode, SemanticModel?> modelFor,
        bool annotations, JsLayout layout, Func<TypeSyntax?, string>? parameterType = null)
    {
        _converter = converter;
        _lowering = lowering;
        _modelFor = modelFor;
        _annotations = annotations;
        _layout = layout;
        _parameterType = parameterType;
    }

    /// <summary>One member the constructor starts: the slot it is held in on the instance, what it starts
    /// as, whether evaluating that can do anything but read a value, which is what a derived type
    /// evaluates before its base's constructor runs, the C# that declares it, which the statements
    /// that start it map to, so a frame thrown in an initializer leads to its own line (#293), what
    /// TypeScript reads the member as, which the local a derived type evaluates it into is declared as, and whether
    /// its base's constructor may have written it already, through a setter it overrides or a member the derived type
    /// supplies. C# starts it before that constructor, so what was written there stands, and the twin, which can only
    /// start it after, leaves it as it is (#2772).</summary>
    public readonly record struct Start(string Slot, JsExpr Value, bool RunsCode, SyntaxNode? Origin, string TsType,
        bool WrittenByTheBase = false)
    {
        private static readonly Regex Constant = new(@"^(?:-?(?:\d+(?:\.\d+)?(?:[eE][+-]?\d+)?n?|Infinity)|NaN|true|false|null!?)$", RegexOptions.Compiled);

        /// <summary>
        /// The number, the boolean or the null the member's class field is declared with, so the constructor writes nothing for
        /// it; null for a member the constructor starts. Declared with no value, a field starts as <c>undefined</c>, and
        /// Chrome's engine then keeps every number written to it in an object of its own, made again at each write: a filter
        /// that runs once for each sample made three (#3249).
        /// </summary>
        public string? DeclaredWith { get; init; }

        /// <summary>The member declared with the constant it starts at, where it starts at one. A parameter's name is no
        /// constant, whatever it is called, and what a base's constructor may have written stands.</summary>
        public Start Declared() => Origin is not ParameterSyntax && !WrittenByTheBase && Value is JsOpaque { Text: var text } && Constant.IsMatch(text)
            ? this with { DeclaredWith = text }
            : this;
    }

    /// <summary>
    /// What a member starts as, as C# starts it: a primary constructor's parameter the parameter
    /// itself, a property's or a field's initializer converted like any expression where the
    /// constructor's parameters are in scope, and its type's default where there is none.
    /// <paramref name="tsType"/> is what TypeScript reads the member as: a reference type that starts
    /// as C#'s null where TypeScript reads it as never null (`declare c: string`) is said to be one, and
    /// so is a struct with no zero of its own, which starts as the `undefined` its twin reads as its own
    /// default (<see cref="DefaultValue"/>): strict TypeScript refused it bare (#1169).
    /// <para>
    /// Every initializer runs on every construction (#413). It was each member's PARAMETER default,
    /// which JavaScript evaluates only for an argument that is missing, so an object initializer setting
    /// a member skipped its initializer, and `new Counted { B = 10 }` ran one `++N` where C# runs two.
    /// </para>
    /// </summary>
    /// <param name="slot">Where the instance holds it.</param>
    /// <param name="declaration">The C# that declares it.</param>
    /// <param name="tsType">What TypeScript reads it as.</param>
    /// <param name="hasBase">Whether the twin calls a base's constructor, which an initializer runs before.</param>
    public Start StartOf(string slot, SyntaxNode declaration, string tsType, bool hasBase)
    {
        var phase = hasBase ? ConstructorPhase.BeforeTheBase : ConstructorPhase.OnTheInstance;
        var (value, runsCode) = declaration switch
        {
            ParameterSyntax parameter => (ParameterName(parameter, primary: true), false),
            PropertyDeclarationSyntax property when property.StartValue() is { } initializer => (Initialized(initializer.Value, property.Type, phase), true),
            PropertyDeclarationSyntax property => (DefaultOf(property.Type), false),
            VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax declared } variable => variable.Initializer is { } given
                ? (Initialized(given.Value, declared.Type, phase), true)
                : (DefaultOf(declared.Type), false),
            _ => ("null", false),
        };
        if (value is "null" or "undefined" && _annotations && !Nullable(tsType)) value += "!";
        return new Start(slot, JsExpr.Opaque(value), runsCode, declaration, tsType,
            hasBase && declaration is PropertyDeclarationSyntax overriding && PropertyStore.KeepsAnOverridesStore(overriding));
    }

    /// <summary>
    /// The twin's constructor. It takes the C# constructor's parameters, never a member's value, starts
    /// every member of <paramref name="state"/>, in its order, and runs the constructor's body after
    /// them; an object initializer is applied by the construction site once it returns
    /// (<see cref="Strategies.Expressions.ObjectInitializer"/>). Over a base, C# runs the derived type's
    /// initializers BEFORE the base constructor, and JavaScript cannot touch `this` before `super()`, so
    /// each one that can do anything is evaluated into a local first and assigned after.
    /// <para>
    /// One root keeps its parameters as the twin's own. Several, which only a type with no primary
    /// constructor can have, each take a branch on how many arguments arrived: its parameters are
    /// declared once, the union of every root's, and bound in the branch that takes the call, where its
    /// base's constructor runs with its own arguments and its body after the members.
    /// <paramref name="first"/> runs before anything else: a type with a static constructor starts its
    /// initialization there, as C# runs it before the first instance.
    /// </para>
    /// </summary>
    /// <param name="type">The declaration whose constructors the twin reaches.</param>
    /// <param name="state">What the constructor starts, in the order C# starts it (<see cref="StartOf"/>).</param>
    /// <param name="hasBase">Whether the twin extends another, whose constructor it has to call.</param>
    /// <param name="clause">The base clause of a primary constructor (<c>: Shape(Kind)</c>), whose
    /// arguments the base's constructor takes.</param>
    /// <param name="first">What runs before anything else, or null.</param>
    public JsClassMember Build(TypeDeclarationSyntax type, IReadOnlyList<Start> state, bool hasBase,
        PrimaryConstructorBaseTypeSyntax? clause, JsStatement? first)
    {
        var constructors = ConstructorsOf(type);
        _converter.SetCurrentClass(type.TwinTypeName());
        var symbol = hasBase || type is not StructDeclarationSyntax ? _modelFor(type)?.GetDeclaredSymbol(type) as INamedTypeSymbol : null;
        var hands = hasBase && HandedStarts.AreHandedBy(symbol);
        var single = constructors.Roots.Count == 1 ? constructors.Roots[0] : null;
        var arrived = single is null ? "$a" : "arguments";

        var statements = new List<JsStatement>();
        if (first is not null) statements.Add(first);
        if (constructors.Alternates.Any(alternate => SharesVariables(alternate.Constructor)))
            statements.Add(JsStatement.Raw($"let {OwnBody}{Annotation};"));
        string parameters;
        if (single is not null)
        {
            // A count an alternate takes below what the root requires reaches the twin with fewer
            // arguments than its parameters: each may then arrive missing, as JavaScript reads it. The
            // alternate's branch binds every one of them before the body reads it, so the body holds
            // the declared type: in TypeScript the parameter is defaulted to an `undefined` the checker
            // reads as that type (`x: number = undefined!`), where `x?: number` made every read of it
            // `number | undefined` and every store of it into a member refused (#1305).
            var optional = constructors.Alternates.Any(alternate => alternate.Arity.Low < single.Arity.Low);
            parameters = string.Join(", ", single.Parameters.Select(parameter =>
            {
                var byReference = VariableReference.Is(parameter);
                var defaulted = DefaultGiven(parameter) is { } given
                    ? _converter.ConvertExpression(given.Value, parameter.Type?.ValueText())
                    : single.Primary && !byReference && parameter.Type is { } typed ? DefaultOf(typed)
                    : optional ? (_annotations ? "undefined!" : "undefined") : null;
                // Its declared type where the emitter names one.
                var type = _parameterType?.Invoke(parameter.Type) ?? "any";
                // A primary constructor's parameter defaults to its type's zero, which for a reference
                // TypeScript reads as never null is C#'s null all the same: said to be one, as a member
                // that starts at it is (StartOf), where `name: string = null` was refused (#1347).
                if (defaulted is "null" && _annotations && !Nullable(type)) defaulted += "!";
                return _lowering.ParamWithDefault(ParameterName(parameter, single.Primary), VariableReference.Type(parameter, type), defaulted,
                    IsRest(parameter));
            }));
            foreach (var alternate in constructors.Alternates)
                if (Mapped(alternate, arrived, selected: null) is { } mapped)
                    statements.Add(JsStatement.If(mapped.Test, JsStatement.Block(mapped.Body), null));
        }
        else
        {
            parameters = $"...{arrived}{(_annotations ? ": any[]" : "")}";
            var union = constructors.Roots.SelectMany(root => root.Parameters.Select(parameter => ParameterName(parameter, primary: false)))
                .Distinct().ToList();
            if (union.Count > 0) statements.Add(JsStatement.Raw($"let {string.Join(", ", union.Select(parameter => parameter + Annotation))};"));
            statements.Add(JsStatement.Let("$k", Annotation, JsExpr.Literal("-1")));
            var branches = constructors.Alternates
                .Select(alternate => Mapped(alternate, arrived, Assign("$k", JsExpr.Literal(Index(constructors, alternate.Target).ToString())))!.Value)
                .Concat(constructors.Roots.Select((root, i) => (Test: root.Arity.Test(arrived),
                    Body: Bindings(root.Parameters, arrived).Select(binding => Assign(binding.Name, binding.Value))
                        .Append(Assign("$k", JsExpr.Literal(i.ToString()))).ToList())));
            statements.Add(Chain(branches.Select(branch => ((JsExpr?)branch.Test, (IReadOnlyList<JsStatement>)branch.Body)).ToList()));
        }

        if (hasBase)
        {
            statements.AddRange(EvaluatedBeforeTheBase(state));
            var implicitException = ImplicitExceptionBase(type);
            var toImplicit = BoundArguments.ToImplicitBase(symbol);
            // Every branch calls it, the last one whatever arrived, as JavaScript requires of a derived class's
            // constructor.
            IReadOnlyList<JsStatement> baseCall = single is not null
                ? SuperCall(single, clause, implicitException, toImplicit)
                : [Chain(constructors.Roots.Select((root, i) => (
                    i == constructors.Roots.Count - 1 ? null : (JsExpr?)JsExpr.Binary(JsExpr.Identifier("$k"), "===", JsExpr.Literal(i.ToString())),
                    SuperCall(root, clause, implicitException, toImplicit))).ToList())];
            statements.AddRange(hands ? Handing(type.TwinTypeName(), [], state, baseCall) : baseCall);
        }
        if (!hands) statements.AddRange(Started(state, hasBase));
        if (HandedStarts.AreTakenBy(symbol)) statements.Add(Taking(type.TwinTypeName()));

        if (single is not null)
            statements.AddRange(RootBody(single, constructors.Alternates));
        else
            foreach (var (root, i) in constructors.Roots.Select((root, i) => (root, i)))
                if (RootBody(root, constructors.Alternates) is { Count: > 0 } body)
                    statements.Add(JsStatement.If(JsExpr.Binary(JsExpr.Identifier("$k"), "===", JsExpr.Literal(i.ToString())),
                        JsStatement.Block(body), null));
        statements.AddRange(AlternateBodies(constructors.Alternates, arrived));
        return JsClassMember.Constructor(parameters, JsStatement.Block(statements));
    }

    /// <summary>
    /// What a derived type evaluates before its base's constructor runs, each in a local under a name no member and
    /// no name of the constructor's own can take: a C# name holds no `$`, and the constructor's are `$` and a letter
    /// (`$a`, `$k`, `$c0`). A member `A` or `K` was `const $a` beside the rest parameter `$a`, and the module did not
    /// load. Declared as the member is: inferred from the value alone, an empty list was an `any[]` the checker
    /// refused (#1307).
    /// </summary>
    internal IEnumerable<JsStatement> EvaluatedBeforeTheBase(IReadOnlyList<Start> state) =>
        state.Where(start => start.RunsCode && start.DeclaredWith is null).Select(start =>
            JsStatement.Const(Evaluated(start.Slot), start.Value, _annotations ? Annotated(start) : "") with { Origin = start.Origin });

    /// <summary>The members, each written onto the instance: what <see cref="EvaluatedBeforeTheBase"/> evaluated
    /// where there is a base, and its start where there is none, unless the base's constructor wrote it. One its class field
    /// declares with its value is there already.</summary>
    internal IEnumerable<JsStatement> Started(IReadOnlyList<Start> state, bool hasBase) =>
        state.Where(start => start.DeclaredWith is null).Select(start => (hasBase && start.Origin is ParameterSyntax { Parent.Parent: TypeDeclarationSyntax type } parameter
                && type is not RecordDeclarationSyntax && type.SharesParameter(parameter, _modelFor(parameter))
            ? Shared(start.Slot, ParameterName(parameter, primary: true))
            : Written(start, hasBase)) with { Origin = start.Origin });

    /// <summary>The base's call with the members handed over around it (<see cref="HandedStarts"/>): each is written before
    /// the base's constructor could write it, whatever it is.</summary>
    /// <param name="twin">The twin whose constructor calls its base.</param>
    /// <param name="first">What is written before them: the parameters a component's instance holds.</param>
    /// <param name="state">The members.</param>
    /// <param name="baseCall">The call.</param>
    internal IReadOnlyList<JsStatement> Handing(string twin, IReadOnlyList<JsStatement> first, IReadOnlyList<Start> state,
        IReadOnlyList<JsStatement> baseCall)
    {
        List<JsStatement> starts = [.. first, .. Started([.. state.Select(start => start with { WrittenByTheBase = false })], hasBase: true)];
        if (starts.Count > 0) _converter.UsedHelpers.Add(Eq.Import);
        return HandedStarts.Handing(twin, starts, baseCall, _annotations, _layout);
    }

    /// <summary>What takes the members the derived types handed over (<see cref="HandedStarts"/>).</summary>
    internal JsStatement Taking(string twin)
    {
        _converter.UsedHelpers.Add(Eq.Import);
        return HandedStarts.Taking(twin);
    }

    private static JsStatement Written(Start start, bool hasBase)
    {
        var slot = JsExpr.ThisMember(start.Slot);
        var write = Assign(slot, hasBase && start.RunsCode ? JsExpr.Identifier(Evaluated(start.Slot)) : start.Value);
        return start.WrittenByTheBase
            ? JsStatement.If(JsExpr.Binary(slot, "===", JsExpr.Identifier("undefined")), write, null)
            : write;
    }

    /// <summary>
    /// A held parameter's slot, reading and writing the constructor's own parameter
    /// (<see cref="TypeDeclarationExtensions.SharesParameter"/>).
    /// </summary>
    internal static JsStatement Shared(string slot, string parameter)
    {
        var held = JsExpr.Identifier(parameter);
        return JsStatement.Expression(JsExpr.Call(JsExpr.Member(JsExpr.Identifier("Object"), "defineProperty"),
            JsExpr.This, JsExpr.Literal($"'{slot}'"), JsExpr.Object([
                new("get", JsExpr.Arrow("", held)),
                new("set", JsExpr.Arrow("$v", JsExpr.Binary(held, "=", JsExpr.Identifier("$v")))),
                new("enumerable", JsExpr.Literal("true")),
                new("configurable", JsExpr.Literal("true")),
            ])));
    }

    /// <summary>
    /// A C# constructor that does its own work, which the twin runs (#413): the primary constructor, an
    /// explicit one that does not chain with `: this(…)`, or the implicit parameterless one. Its
    /// parameters, whether they are the primary ones, its declaration (none for the primary or the
    /// implicit one), and the counts of arguments it takes.
    /// </summary>
    private sealed record Root(IReadOnlyList<ParameterSyntax> Parameters, bool Primary,
        ConstructorDeclarationSyntax? Explicit, Arity Arity);

    /// <summary>A constructor that chains with `: this(…)` to a <see cref="Root"/>, and the counts of
    /// arguments it takes.</summary>
    private sealed record Alternate(ConstructorDeclarationSyntax Constructor, Arity Arity, Root Target);

    /// <summary>Every constructor of a type the twin reaches, the roots and the ones chaining to them.</summary>
    private sealed record Constructors(IReadOnlyList<Root> Roots, IReadOnlyList<Alternate> Alternates);

    /// <summary>
    /// The constructors the twin reaches, and a refusal (EQ1009) for each one it cannot reach: every
    /// explicit constructor of a record or a struct was dropped before, in silence, and every one but
    /// the widest of a class.
    /// </summary>
    private Constructors ConstructorsOf(TypeDeclarationSyntax type)
    {
        // A record's copy constructor (its one parameter the record's own type) is what `with` copies
        // through in C#, and no `new` reaches it: taken for a branch, it met any other constructor of
        // one argument and refused the type (EQ1009), which compiled before. Nor does a `new` reach
        // the constructor only .NET's serialization calls (IsSerializationConstructor).
        var declared = type.TwinMembers().OfType<ConstructorDeclarationSyntax>()
            .Where(constructor => !constructor.Modifiers.Any(SyntaxKind.StaticKeyword) && !IsCopyConstructor(type, constructor)
                && !IsSerializationConstructor(constructor))
            .ToList();

        var roots = new List<Root>();
        if (type.ParameterList is { } primary)
            roots.Add(new Root(primary.Parameters.ToList(), true, null, Arity.Of(primary.Parameters.ToList(), IsRest, IsOptional)));
        else
        {
            foreach (var constructor in declared.Where(constructor => !Chains(constructor)))
            {
                var arity = Arity.Of(constructor.ParameterList.Parameters.ToList(), IsRest, IsOptional);
                if (Clash(roots.Select(root => (Signature(type, root), root.Arity)), arity) is { } clash)
                {
                    Refuse(type, constructor, arity, clash);
                    continue;
                }
                roots.Add(new Root(constructor.ParameterList.Parameters.ToList(), false, constructor, arity));
            }
            if (roots.Count == 0) roots.Add(new Root([], false, null, new Arity(0, 0)));
        }

        var alternates = new List<Alternate>();
        foreach (var constructor in declared.Where(Chains))
        {
            var signature = $"'{type.Identifier.ValueText}{constructor.ParameterList}'";
            if (RefuseSerializationCall(constructor.Initializer!)) continue;
            if (TargetOf(constructor.Initializer!, roots) is not { } target)
            {
                _converter.Report(constructor, ConversionSeverity.Error, "EQ1009",
                    $"{signature} chains to a constructor that does not do its own work: one that chains in turn, or a "
                    + "struct's implicit one beside constructors of its own. The twin has one constructor, which reaches the "
                    + "others by how many arguments arrive, so each must chain to one that does its own work.");
                continue;
            }
            var arity = Arity.Of(constructor.ParameterList.Parameters.ToList(), IsRest, IsOptional);
            var taken = roots.Select(root => (Signature(type, root), root.Arity))
                .Concat(alternates.Select(alternate => ($"'{type.Identifier.ValueText}{alternate.Constructor.ParameterList}'", alternate.Arity)));
            if (Clash(taken, arity) is { } clash)
            {
                Refuse(type, constructor, arity, clash);
                continue;
            }
            alternates.Add(new Alternate(constructor, arity, target));
        }
        return new Constructors(roots, alternates);
    }

    /// <summary>
    /// Whether a constructor is the one only .NET's serialization calls: the <c>ISerializable</c>
    /// pattern's <c>(SerializationInfo info, StreamingContext context)</c>, which Visual Studio's
    /// exception template writes beside <c>()</c>, <c>(string)</c> and <c>(string, Exception)</c>. The
    /// browser has no <c>SerializationInfo</c>, so it is no branch of the twin, as a record's copy
    /// constructor is not. Taken for one, it met <c>(string, Exception)</c>, which takes as many arguments,
    /// and refused the class (EQ1009), so the template had to be edited before the class could build. Only
    /// the model can say the two types are .NET's: with none to ask, a constructor whose own types the app
    /// happened to name so is one C# can call, and it stays a branch, where matching the names erased it
    /// (Copilot's review of #708).
    /// <para>
    /// C# can still call one, a public one by a <c>new</c> and a protected one by the base call of a
    /// derived constructor, and the twin, with no branch for it, ran another constructor that takes two
    /// arguments: <c>new Snap(info, context)</c> ran <c>Snap(string, string)</c> (Copilot's second review
    /// of #708). So every call of one the browser would make is refused
    /// (<see cref="SerializationCall"/>): a <c>new</c>, and the <c>: base(…)</c>, the base clause or the
    /// <c>: this(…)</c> of a constructor the twin writes. The template's own calls its base's, and is no
    /// branch, so that call is never made, and the template builds as it is written.
    /// </para>
    /// </summary>
    internal static bool IsSerializationConstructor(IMethodSymbol? constructor) =>
        constructor is { MethodKind: MethodKind.Constructor, Parameters: [var info, var context] }
        && IsSerialization(info.Type, "SerializationInfo") && IsSerialization(context.Type, "StreamingContext");

    /// <summary>A declared constructor that <see cref="IsSerializationConstructor(IMethodSymbol?)"/>, asked of
    /// its symbol.</summary>
    private bool IsSerializationConstructor(ConstructorDeclarationSyntax constructor) =>
        constructor.ParameterList.Parameters.Count == 2
        && IsSerializationConstructor(_modelFor(constructor)?.GetDeclaredSymbol(constructor) as IMethodSymbol);

    /// <summary>The refusal (EQ1009) of a call of <paramref name="called"/>, a constructor only .NET's
    /// serialization calls (<see cref="IsSerializationConstructor(IMethodSymbol?)"/>).</summary>
    internal static string SerializationCall(IMethodSymbol called) =>
        $"'{called.ContainingType.Name}(SerializationInfo, StreamingContext)' is no constructor the browser has: only .NET's "
        + "serialization calls a constructor of that shape, and the browser has no SerializationInfo, so no twin has a branch "
        + "for it and this call would run another constructor. Call another one.";

    /// <summary>Refuses (EQ1009) a <c>new</c> that binds a constructor only .NET's serialization calls,
    /// whatever builds it: a class's, a record's, a struct's or an exception's.</summary>
    internal static void RefuseSerializationNew(SyntaxNode creation, ConversionContext context)
    {
        if (context.SemanticHelper.GetSymbol(creation) is IMethodSymbol called && IsSerializationConstructor(called))
            context.Report(creation, ConversionSeverity.Error, "EQ1009", SerializationCall(called));
    }

    /// <summary>Refuses (EQ1009) a <c>: base(…)</c>, a base clause or a <c>: this(…)</c> of a constructor the
    /// twin writes that binds a constructor only .NET's serialization calls. True where it refused.</summary>
    private bool RefuseSerializationCall(SyntaxNode at)
    {
        if (_modelFor(at)?.GetOperation(at) is not IInvocationOperation { TargetMethod: var called } || !IsSerializationConstructor(called))
            return false;
        _converter.Report(at, ConversionSeverity.Error, "EQ1009", SerializationCall(called));
        return true;
    }

    /// <summary>Whether <paramref name="type"/> is the type of <c>System.Runtime.Serialization</c> named
    /// <paramref name="name"/>.</summary>
    private static bool IsSerialization(ITypeSymbol type, string name) =>
        type is INamedTypeSymbol { Name: var declared, ContainingNamespace: var space, ContainingType: null }
        && declared == name && space.ToDisplayString() == "System.Runtime.Serialization";

    /// <summary>Whether a record's constructor is its copy constructor: one parameter, of the record's own
    /// type, asked of the model and, without one, of the type's name.</summary>
    private bool IsCopyConstructor(TypeDeclarationSyntax type, ConstructorDeclarationSyntax constructor)
    {
        if (type is not RecordDeclarationSyntax || constructor.ParameterList.Parameters is not [{ Type: { } parameter }]) return false;
        if (_modelFor(constructor) is { } model && model.GetDeclaredSymbol(constructor) is { } method)
            return RecordTypeEmitter.IsCopyConstructor(method);
        return parameter.ValueText() == type.Identifier.ValueText;
    }

    /// <summary>The first constructor already taken whose counts of arguments meet <paramref name="arity"/>.</summary>
    private static string? Clash(IEnumerable<(string Signature, Arity Arity)> taken, Arity arity) =>
        taken.Where(other => other.Arity.Overlaps(arity)).Select(other => other.Signature).FirstOrDefault();

    private void Refuse(TypeDeclarationSyntax type, ConstructorDeclarationSyntax constructor, Arity arity, string clash) =>
        _converter.Report(constructor, ConversionSeverity.Error, "EQ1009",
            $"'{type.Identifier.ValueText}{constructor.ParameterList}' takes {arity} argument(s), and {clash} takes that many too. "
            + "The twin has one constructor, which tells the others apart by how many arguments arrive, so no two may "
            + "take the same count: give this one a count of its own, or make it a static factory.");

    /// <summary>How a refusal names a root.</summary>
    private static string Signature(TypeDeclarationSyntax type, Root root) =>
        $"'{type.Identifier.ValueText}({string.Join(", ", root.Parameters)})'";

    /// <summary>Whether a constructor hands its work to another with `: this(…)`.</summary>
    private static bool Chains(ConstructorDeclarationSyntax constructor) =>
        constructor.Initializer?.ThisOrBaseKeyword.IsKind(SyntaxKind.ThisKeyword) == true;

    /// <summary>
    /// The root a `: this(…)` chain reaches: an explicit one by its declaration, the primary one
    /// (declared by the type's own declaration), or a struct's implicit parameterless one. Null for a
    /// chain to a constructor that chains in turn. Without a model to ask, the root that takes as many
    /// arguments as the chain passes.
    /// </summary>
    private Root? TargetOf(ConstructorInitializerSyntax chain, IReadOnlyList<Root> roots)
    {
        if (_modelFor(chain)?.GetSymbolInfo(chain).Symbol is not IMethodSymbol target)
        {
            var count = chain.ArgumentList.Arguments.Count;
            return roots.FirstOrDefault(root => root.Arity.Low <= count && count <= root.Arity.High) ?? roots[0];
        }
        var declared = target.ReadDeclarations().FirstOrDefault()?.GetSyntax();
        return roots.FirstOrDefault(root => root.Explicit is { } own ? declared == own
            : root.Primary ? declared is TypeDeclarationSyntax
            : target.IsImplicitlyDeclared);
    }

    /// <summary>The default an argument left out for <paramref name="parameter"/> takes, a partial constructor's its
    /// definition's (<see cref="PartialMemberExtensions.DefaultGiven"/>), or null for one the call must hand.</summary>
    private EqualsValueClauseSyntax? DefaultGiven(ParameterSyntax parameter) => parameter.DefaultGiven(_modelFor(parameter));

    private bool IsOptional(ParameterSyntax parameter) => DefaultGiven(parameter) is not null;

    /// <summary>
    /// Whether a constructor's <c>params</c> parameter is a rest parameter on the twin: one a compile with no model
    /// reads. Any other is the array it is, which a call packs the elements it lists into and hands an array whole
    /// as it is, so it meets no argument cap and the constructor holds the caller's array, as a method's does
    /// (#1159, #1192, #2852).
    /// </summary>
    private bool IsRest(ParameterSyntax parameter) => BoundArguments.IsRest(parameter, _modelFor(parameter)?.Compilation);

    /// <summary>The argument counts a constructor accepts: from its required parameters to all of
    /// them, with no upper end for a <c>params</c> one that is a rest parameter. One that is the array it
    /// is takes one argument, always passed, which a call packs its elements into (#1192).</summary>
    private readonly record struct Arity(int Low, int High)
    {
        public static Arity Of(IReadOnlyList<ParameterSyntax> parameters, Func<ParameterSyntax, bool> isRest, Func<ParameterSyntax, bool> isOptional) => new(
            parameters.Count(parameter => !isOptional(parameter) && !isRest(parameter)),
            parameters.Any(isRest) ? int.MaxValue : parameters.Count);

        public bool Overlaps(Arity other) => Low <= other.High && other.Low <= High;

        /// <summary>The test a branch of the twin's constructor makes of the count of what arrived.</summary>
        public JsExpr Test(string arrived)
        {
            var length = JsExpr.Member(JsExpr.Identifier(arrived), "length");
            if (High == int.MaxValue) return JsExpr.Binary(length, ">=", JsExpr.Literal(Low.ToString()));
            if (Low == High) return JsExpr.Binary(length, "===", JsExpr.Literal(Low.ToString()));
            return JsExpr.Binary(JsExpr.Binary(length, ">=", JsExpr.Literal(Low.ToString())), "&&",
                JsExpr.Binary(JsExpr.Member(JsExpr.Identifier(arrived), "length"), "<=", JsExpr.Literal(High.ToString())));
        }

        public override string ToString() => High == int.MaxValue ? $"{Low} or more" : Low == High ? $"{Low}" : $"{Low} to {High}";
    }

    /// <summary>
    /// An alternate's branch, which evaluates the `: this(…)` arguments where the alternate's own
    /// parameters are bound to what arrived, in the order C# evaluates them (as they are written, a
    /// named one where it is written), each into a temporary, and lands them in its root's parameters
    /// once they are all evaluated: an argument that reads a parameter of the root's name reads the
    /// alternate's own. The alternate's parameters live in a block of their own, which shadows the
    /// root's, and so do the variables the arguments declare (`out var n`), which were assigned with no
    /// declaration at all; the values cross the block in temporaries, so no function is needed to hold
    /// the C#. Null where the branch has nothing to do.
    /// </summary>
    private (JsExpr Test, List<JsStatement> Body)? Mapped(Alternate alternate, string arrived, JsStatement? selected)
    {
        var chain = alternate.Constructor.Initializer!;
        var (evaluated, landed) = Landed(chain, alternate.Target.Parameters, alternate.Target.Primary, i => $"$c{i}");
        if (landed.Count == 0 && selected is null) return null;
        var body = new List<JsStatement>();
        if (evaluated.Count > 0)
        {
            body.Add(JsStatement.Raw($"let {string.Join(", ", evaluated.Select((_, i) => $"$c{i}{Annotation}"))};"));
            var scoped = new List<JsStatement>(Bound(alternate.Constructor, arrived));
            foreach (var argument in chain.ArgumentList.Arguments)
                if (Declarations(argument.Expression) is { } declarations) scoped.Add(declarations);
            for (var i = 0; i < evaluated.Count; i++) scoped.Add(Assign($"$c{i}", evaluated[i]));
            if (SharesVariables(alternate.Constructor))
                // Two blocks inside the constructor's own.
                scoped.Add(Assign(OwnBody, JsExpr.ArrowBlock("", JsStatement.Block(Body(alternate.Constructor)), _layout, _converter.Depth + 3)));
            body.Add(JsStatement.Block(scoped));
        }
        foreach (var (parameter, value) in landed) body.Add(Assign(parameter, value));
        if (selected is not null) body.Add(selected);
        return (alternate.Arity.Test(arrived), body);
    }

    /// <summary>
    /// What a `: this(…)` chain evaluates, in the order C# evaluates it, each into the temporary
    /// <paramref name="temporary"/> names by its index, and what each parameter of the constructor it reaches takes: the temporary of the
    /// argument that reaches it, its default where the chain leaves it out, which would otherwise hold
    /// whatever argument arrived in its place, and for a <c>params</c> one the array C# passes, its
    /// elements gathered when the chain lists them. Read from the bound tree (<see cref="BoundArguments"/>),
    /// and from the syntax in its order where there is no model to ask.
    /// </summary>
    private (IReadOnlyList<JsExpr> Evaluated, IReadOnlyList<(string Parameter, JsExpr Value)> Landed) Landed(
        ConstructorInitializerSyntax chain, IReadOnlyList<ParameterSyntax> parameters, bool primary, Func<int, string> temporary)
    {
        JsExpr Default(int i) => JsExpr.Opaque(DefaultGiven(parameters[i]) is { } given
            ? _converter.ConvertExpression(given.Value, parameters[i].Type?.ValueText())
            : DefaultOf(parameters[i].Type!));
        string Name(int i) => ParameterName(parameters[i], primary);
        // A params parameter takes the array C# passes, the elements a chain lists gathered into one, whether the
        // twin holds it as a rest parameter or as the array it is (IsRest decides only how a call arrives).
        bool IsParams(int i) => parameters[i].Modifiers.Any(SyntaxKind.ParamsKeyword);
        JsExpr Temporary(int index) => JsExpr.Identifier(temporary(index));

        if (BoundArguments.Of(_modelFor(chain)?.GetOperation(chain), _converter.ConvertConstructorArgument)
                is { } bound && bound.ByParameter.Count == parameters.Count)
        {
            var landed = parameters.Select((_, i) => (Parameter: Name(i), Value: bound.ByParameter[i] switch
            {
                null => IsParams(i) ? JsExpr.Array([]) : Default(i),
                [{ Spread: true } whole] => Temporary(whole.Written),
                var slots when IsParams(i) => JsExpr.Array(slots.Select(slot => Temporary(slot.Written)).ToList()),
                [var one, ..] => Temporary(one.Written),
                _ => Default(i),
            })).ToList();
            return (bound.Written, landed);
        }

        // No model: the arguments in the order they are written, each in the parameter it names or the
        // one in its position.
        var values = new JsExpr?[parameters.Count];
        var rest = parameters.Count > 0 && IsParams(parameters.Count - 1) ? parameters.Count - 1 : -1;
        var arguments = chain.ArgumentList.Arguments;
        var gathered = new List<JsExpr>();
        for (var i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            var value = JsExpr.Opaque(_converter.ConvertExpression(argument.Expression));
            var ordinal = argument.NameColon is { } named
                ? parameters.ToList().FindIndex(parameter => parameter.Identifier.ValueText == named.Name.Identifier.ValueText)
                : i;
            if (rest >= 0 && ordinal >= rest && argument.NameColon is null) gathered.Add(value);
            else if (ordinal >= 0 && ordinal < values.Length) values[ordinal] = value;
        }
        if (rest >= 0) values[rest] ??= JsExpr.Array(gathered);
        var evaluated = new List<JsExpr>();
        var bySyntax = new List<(string Parameter, JsExpr Value)>();
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] is { } value)
            {
                evaluated.Add(value);
                bySyntax.Add((Name(i), Temporary(evaluated.Count - 1)));
            }
            else if (DefaultGiven(parameters[i]) is not null)
                bySyntax.Add((Name(i), Default(i)));
        }
        return (evaluated, bySyntax);
    }

    /// <summary>
    /// Whether an alternate's <c>: this(…)</c> and its body have a variable between them: a parameter the chain writes, one
    /// it hands by reference among them, or one a lambda in it holds, and a variable it declares, which the body names.
    /// <c>Rooted(Cell c) : this(ref c, 5) { Seen = c.Value; }</c> and <c>Read(string s) : this(out var n) { Seen = n; }</c>:
    /// C# has one variable for both. The body is then a function of the block that evaluates the chain
    /// (<see cref="OwnBody"/>), called once the root's body has run. Any other body stands at the end of the constructor,
    /// with the parameters bound there again.
    /// </summary>
    private bool SharesVariables(ConstructorDeclarationSyntax constructor)
    {
        if (constructor.Initializer is not { ArgumentList.Arguments.Count: > 0 } chain || _modelFor(chain) is not { } model
            || model.GetOperation(chain) is not { } evaluated)
            return false;
        SyntaxNode? body = (SyntaxNode?)constructor.Body ?? constructor.ExpressionBody;
        var named = body?.DescendantNodes().OfType<IdentifierNameSyntax>().Select(name => name.Identifier.ValueText).ToHashSet();
        if (named is not { Count: > 0 }) return false;
        var held = chain.DescendantNodes().OfType<AnonymousFunctionExpressionSyntax>()
            .SelectMany(function => function.DescendantNodes().OfType<IdentifierNameSyntax>())
            .Select(name => model.GetSymbolInfo(name).Symbol).ToHashSet<ISymbol?>(SymbolEqualityComparer.Default);
        return constructor.ParameterList.Parameters.Any(parameter => named.Contains(parameter.Identifier.ValueText)
                && model.GetDeclaredSymbol(parameter) is { } declared
                && (held.Contains(declared) || declared.RefKind == RefKind.None && ValueCopies.Writes(evaluated, declared, model.Compilation)))
            || chain.ArgumentList.Arguments.SelectMany(argument => ExpressionVariableScanner.Names(argument.Expression)).Any(named.Contains);
    }

    /// <summary>The body of the alternate that ran, where it is a function of the block its chain was evaluated in.</summary>
    private const string OwnBody = "$b";

    /// <summary>
    /// A constructor's own parameters, declared with <c>let</c> in the block that reads them, each bound to
    /// its place among what arrived (<see cref="Bindings"/>). A <c>const</c> refused a body that assigns its
    /// own parameter (`raw = raw.Trim();` threw), which C# allows.
    /// </summary>
    /// <param name="constructor">The constructor.</param>
    /// <param name="arrived">What names the arguments that arrived.</param>
    private IEnumerable<JsStatement> Bound(ConstructorDeclarationSyntax constructor, string arrived)
    {
        var bindings = Bindings(constructor.ParameterList.Parameters.ToList(), arrived);
        if (bindings.Count == 0) yield break;
        // One declaration for all of them, as the twin wrote it before it was IR: the IR's `let`
        // declares one name.
        yield return JsStatement.Raw("let " + string.Join(", ", bindings.Select(binding =>
            $"{binding.Name}{Annotation} = {JsExprWriter.WriteIn(binding.Value, JsPrecedence.Assignment)}")) + ";");
    }

    /// <summary>
    /// Each parameter by the name every reference to it is converted to, and what it takes from what
    /// arrived: the argument in its place, its default where nothing arrived there, and for a
    /// <c>params</c> one every argument from its place on. By index, never by destructuring, which goes
    /// through the iterator protocol: measured in bun, `new CodeRange(caret)` took 12 ns destructuring
    /// <c>arguments</c> and 1.6 reading it by index.
    /// </summary>
    private IReadOnlyList<(string Name, JsExpr Value)> Bindings(IReadOnlyList<ParameterSyntax> parameters, string arrived) =>
        parameters.Select((parameter, i) =>
        {
            var name = ParameterName(parameter, primary: false);
            var argument = JsExpr.Index(JsExpr.Identifier(arrived), JsExpr.Literal(i.ToString()));
            if (IsRest(parameter))
                return (name, JsExpr.Call(JsExpr.Member(JsExpr.Member(JsExpr.Member(JsExpr.Identifier("Array"), "prototype"), "slice"), "call"),
                    JsExpr.Identifier(arrived), JsExpr.Literal(i.ToString())));
            return DefaultGiven(parameter) is { } given
                ? (name, JsExpr.Conditional(JsExpr.Binary(argument, "===", JsExpr.Identifier("undefined")),
                    JsExpr.Opaque(_converter.ConvertExpression(given.Value, parameter.Type?.ValueText())), argument))
                : (name, argument);
        }).ToList();

    /// <summary>The body each alternate runs after its root's, as C# runs a constructor that chains with
    /// `: this(…)`, with its own parameters bound to what arrived, or in the block that evaluated its
    /// chain where the two share a variable (<see cref="SharesVariables"/>). It is the constructor's last
    /// statement, so its `return` ends it as it ends that constructor in C#.</summary>
    private IEnumerable<JsStatement> AlternateBodies(IReadOnlyList<Alternate> alternates, string arrived)
    {
        foreach (var alternate in alternates)
        {
            if (SharesVariables(alternate.Constructor))
            {
                yield return JsStatement.If(alternate.Arity.Test(arrived),
                    JsStatement.Block([JsStatement.Expression(JsExpr.Call(JsExpr.Identifier(OwnBody)))]), null);
                continue;
            }
            if (Body(alternate.Constructor) is not { Count: > 0 } body) continue;
            yield return JsStatement.If(alternate.Arity.Test(arrived),
                JsStatement.Block([.. Bound(alternate.Constructor, arrived), .. body]), null);
        }
    }

    /// <summary>
    /// A root's own body. A `return` in it ends that constructor in C# and nothing after it, where the
    /// body of an alternate chaining to it still runs, so a body that returns early, under an alternate
    /// with a body of its own, runs in a function of its own whose `return` ends it alone. C# allows no
    /// <c>await</c> and no <c>yield</c> in a constructor, so nothing in it changes meaning there.
    /// </summary>
    private IReadOnlyList<JsStatement> RootBody(Root root, IReadOnlyList<Alternate> alternates)
    {
        if (root.Explicit is not { } own) return [];
        return alternates.Any(alternate => alternate.Target == root && Body(alternate.Constructor).Count > 0) ? FollowedBody(own) : Body(own);
    }

    /// <summary>A constructor's own statements where another's run after them, which a <c>return</c> among them does not
    /// end.</summary>
    private IReadOnlyList<JsStatement> FollowedBody(ConstructorDeclarationSyntax constructor)
    {
        var body = Body(constructor);
        return ReturnsEarly(constructor) ? [AsAFunction(body)] : body;
    }

    /// <summary>Whether a <c>return</c> of <paramref name="constructor"/>'s own ends its body, and so what the twin writes after
    /// it.</summary>
    internal static bool ReturnsEarly(ConstructorDeclarationSyntax constructor) => constructor.Body?
        .DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
        .OfType<ReturnStatementSyntax>().Any() == true;

    /// <summary>A constructor's body in a function of its own, whose <c>return</c> ends it alone.</summary>
    internal JsStatement AsAFunction(IReadOnlyList<JsStatement> body) =>
        JsStatement.Expression(JsExpr.Call(JsExpr.ArrowBlock("", JsStatement.Block(body), _layout, _converter.Depth + 1)));

    /// <summary>
    /// What a constructor that chains with <c>: this(…)</c> runs before its own body, in the twin of a component, whose one
    /// constructor is the widest of its C# ones (#2772): the arguments, each in a temporary, and then everything the
    /// constructor they reach runs, in a block where that one's parameters are bound to them. The block is what lets the two
    /// name their parameters and their locals alike, and what the arguments declare (<c>out var n</c>) stays in the scope of
    /// the constructor that writes them, whose body may read it. The twin ran the widest one's body alone, over a parameter
    /// written to the property of its name: whatever else the other constructor wrote was in no twin, and an initializer
    /// that read a parameter of the primary one read a name nothing declared.
    /// </summary>
    /// <param name="chain">The <c>: this(…)</c>.</param>
    /// <param name="reached">The constructor it reaches, by its declaration: null for the primary one.</param>
    /// <param name="parameters">The parameters that one takes.</param>
    /// <param name="depth">How many chains this one is inside. An inner block binds a parameter to the temporary of the
    /// block around it, which one of its own of the same name would hide.</param>
    /// <param name="before">What the constructor it reaches runs before its own body.</param>
    internal IReadOnlyList<JsStatement> Chained(ConstructorInitializerSyntax chain, ConstructorDeclarationSyntax? reached,
        IReadOnlyList<ParameterSyntax> parameters, int depth, Func<IReadOnlyList<JsStatement>> before)
    {
        string Temporary(int index) => $"$c{depth}_{index}";
        var (evaluated, landed) = Landed(chain, parameters, primary: reached is null, Temporary);
        return
        [
            .. chain.ArgumentList.Arguments.Select(argument => Declarations(argument.Expression)).OfType<JsStatement>(),
            .. evaluated.Select((value, i) => JsStatement.Const(Temporary(i), value, Annotation)),
            JsStatement.Block([
                .. landed.Select(bound => JsStatement.Let(bound.Parameter, Annotation, bound.Value)),
                .. before(),
                .. reached is null ? [] : FollowedBody(reached),
            ]),
        ];
    }

    /// <summary>A constructor's own statements, or none for an empty body.</summary>
    private IReadOnlyList<JsStatement> Body(ConstructorDeclarationSyntax constructor)
    {
        if (constructor.Body is { Statements.Count: > 0 } block)
            return _converter.ConvertBlockIr(block) switch
            {
                JsBlock converted => converted.Statements,
                var other => [other],
            };
        if (constructor.ExpressionBody is { } arrow)
            return _lowering.ExpressionBody(arrow.Expression, returns: false).Statements;
        return [];
    }

    /// <summary>
    /// The call a root makes to its base's constructor, as statements: with its own `: base(…)`
    /// arguments, or the base clause's (`record Circle(double Radius) : Shape(DefaultKind)`, evaluated
    /// where the primary constructor's parameters are in scope), as the bound tree binds them
    /// (<see cref="BoundArguments"/>). Each lands in its parameter's place and is evaluated in the order it
    /// is written, a named one out of the signature's order into a temporary first; the variables they
    /// declare (`out var n`) are declared before them. `: base("square", Color: "red")` was
    /// `super('square', 'red')`, handing Sides the color, and a base clause took every bare name for a
    /// forwarded parameter, so a constant was a variable nothing declared.
    /// </summary>
    private IReadOnlyList<JsStatement> SuperCall(Root root, PrimaryConstructorBaseTypeSyntax? clause, IMethodSymbol? implicitException,
        IReadOnlyList<JsExpr> toImplicit)
    {
        if (root.Explicit?.Initializer is { } chain && chain.ThisOrBaseKeyword.IsKind(SyntaxKind.BaseKeyword))
        {
            RefuseSerializationCall(chain);
            var called = _modelFor(chain)?.GetOperation(chain);
            return Super(chain.ArgumentList, BoundArguments.Of(called, _converter.ConvertConstructorArgument),
                _converter.ConvertConstructorArgument, ExceptionBase(called));
        }
        if (clause?.ArgumentList is { } list)
        {
            RefuseSerializationCall(clause);
            var called = _modelFor(clause)?.GetOperation(clause);
            return Super(list, BoundArguments.Of(called, InPrimaryScope), InPrimaryScope, ExceptionBase(called));
        }
        // The implicit call of the base's constructor that takes nothing, or whose params parameter takes an empty
        // array (toImplicit), which over an exception of .NET's writes that constructor's own text (#611).
        return implicitException is not null ? ExceptionSuper(implicitException, bound: null) : [CallSuper(toImplicit)];
    }

    /// <summary>
    /// The constructor of an exception of .NET's that a base call reaches, which the runtime's exception
    /// base stands for in the twin of an exception class of the app's (#611); null for any other.
    /// </summary>
    private static IMethodSymbol? ExceptionBase(IOperation? called) =>
        called is IInvocationOperation { TargetMethod: { MethodKind: MethodKind.Constructor } constructor }
        && ExceptionTypes.Is(constructor.ContainingType) && !ExceptionTypes.HasTwin(constructor.ContainingType)
            ? constructor
            : null;

    /// <summary>
    /// The constructor an IMPLICIT base call reaches, the base's parameterless one, where
    /// <paramref name="type"/> is an exception class of the app's directly over an exception no twin
    /// stands for, one of .NET's (#611): a constructor with no `: base(…)` and the implicit one call it.
    /// Null for any other type, and where no model can be asked.
    /// </summary>
    private IMethodSymbol? ImplicitExceptionBase(TypeDeclarationSyntax type) =>
        _modelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol { BaseType: { } baseType }
        && ExceptionTypes.Is(baseType) && !ExceptionTypes.HasTwin(baseType)
            ? baseType.InstanceConstructors.FirstOrDefault(constructor => constructor.Parameters.IsEmpty)
            : null;

    /// <summary>An argument of the base clause, which runs before `super()`, where the parameters are
    /// the constructor's own and `this` cannot be read: `: Base(X + 1)` wrote `super(this.x + 1)`.</summary>
    private JsExpr InPrimaryScope(ExpressionSyntax argument) =>
        _converter.InConstructor(ConstructorPhase.BeforeTheBase, () => _converter.ConvertConstructorArgument(argument));

    private IReadOnlyList<JsStatement> Super(ArgumentListSyntax list, BoundArguments? bound, Func<ExpressionSyntax, JsExpr> convert,
        IMethodSymbol? exceptionBase = null)
    {
        var statements = list.Arguments.Select(argument => Declarations(argument.Expression)).OfType<JsStatement>().ToList();
        // No model: the arguments in the order they are written.
        if (bound is null)
            statements.Add(CallSuper(list.Arguments.Select(argument => convert(argument.Expression)).ToList()));
        else if (exceptionBase is not null)
            statements.AddRange(ExceptionSuper(exceptionBase, bound));
        else if (bound.InWrittenOrder)
            statements.Add(CallSuper(bound.InParameterOrder()));
        else
        {
            statements.AddRange(bound.Written.Select((value, i) => JsStatement.Const($"$s{i}", value)));
            statements.Add(CallSuper(bound.InParameterOrder(i => JsExpr.Identifier($"$s{i}"))));
        }
        return statements;
    }

    /// <summary>
    /// The call of the runtime's exception base (<see cref="Eq.ExceptionBase"/>, #611), whose constructor
    /// takes what a <c>new</c> of the exception of .NET's the base call binds hands the runtime (#558):
    /// the argument bound to its <c>message</c>, with the text that constructor writes where none is
    /// given or the one given may be null (<see cref="ExceptionTypes.FrameworkText"/>), and what it takes
    /// besides, each by its parameter (<see cref="ExceptionTypes.Parts"/>), whatever their places in its
    /// signature (<c>ArgumentOutOfRangeException(paramName, message)</c>). So `: base("bad", name)` over
    /// <c>ArgumentException</c> reads "bad (Parameter 'x')" and its <c>ParamName</c> "x", and a class over
    /// <c>InvalidOperationException</c> that calls its base implicitly reads that type's own text, where
    /// both read only the message, or .NET's default for the class. Every argument is evaluated in the
    /// order it is written, each into a temporary of its own unless the call reads them in that order;
    /// one that is none of these runs and is carried nowhere. <paramref name="bound"/> is null for the
    /// implicit call, which passes nothing.
    /// </summary>
    private IReadOnlyList<JsStatement> ExceptionSuper(IMethodSymbol constructor, BoundArguments? bound)
    {
        var written = bound?.Written ?? [];
        IReadOnlyList<BoundArguments.Slot>? SlotsOf(string parameter) =>
            bound is not null && constructor.Parameters.FirstOrDefault(candidate => candidate.Name == parameter) is { } found
                ? bound.ByParameter[found.Ordinal]
                : null;
        var message = SlotsOf("message") is [{ Written: >= 0 } slot, ..] ? slot.Written : -1;
        // A framework constructor says what it takes by its parameters' names, as a `new` of it reads them;
        // an exception of a library's, which no twin stands for either, hands its inner exception alone.
        var framework = ExceptionTypes.IsFramework(constructor.ContainingType);
        var parts = (framework ? ExceptionTypes.Parts : [("innerException", "innerException")])
            .Select(part => (part.Member, Slots: SlotsOf(part.Parameter),
                IsParams: constructor.Parameters.Any(candidate => candidate.Name == part.Parameter && candidate.IsParams)))
            .Where(part => part.Slots is not null)
            .ToList();
        var reads = (message >= 0 ? [message] : Enumerable.Empty<int>())
            .Concat(parts.SelectMany(part => part.Slots!.Select(slot => slot.Written)));
        var direct = reads.SequenceEqual(Enumerable.Range(0, written.Count));
        JsExpr Read(int index) => direct ? written[index] : JsExpr.Identifier($"$s{index}");

        var text = framework && ExceptionTypes.FrameworkText(constructor) is { } fallback
            ? JsExpr.Literal(JsStringLiteral.Quote(fallback))
            : null;
        var given = message < 0 ? null : _modelFor(bound!.Sources[message])?.GetOperation(bound.Sources[message]);
        var messageValue = message < 0 ? text
            : text is null || given is not null && ExceptionTypes.NeverNull(given) ? Read(message)
            : given is { ConstantValue: { HasValue: true, Value: null } } ? text
            : JsExpr.Binary(Read(message), "??", text);

        var arguments = new List<JsExpr>();
        if (parts.Count > 0)
        {
            arguments.Add(messageValue ?? JsExpr.Identifier("undefined"));
            arguments.Add(JsExpr.Object(parts.Select(part => new JsProperty(part.Member, part.Slots switch
            {
                // An array passed whole to a params parameter is the array; elements C# packs into one are
                // gathered (`new AggregateException(a, b)`).
                [{ Spread: true } whole] => Read(whole.Written),
                var slots when part.IsParams => JsExpr.Array(slots!.Select(slot => Read(slot.Written)).ToList()),
                [var one, ..] => Read(one.Written),
                _ => JsExpr.Identifier("undefined"),
            })).ToList()));
        }
        else if (messageValue is not null)
            arguments.Add(messageValue);
        var statements = direct ? [] : written.Select((value, i) => JsStatement.Const($"$s{i}", value)).ToList<JsStatement>();
        statements.Add(CallSuper(arguments));
        return statements;
    }

    private static JsStatement CallSuper(IReadOnlyList<JsExpr> arguments) =>
        JsStatement.Expression(JsExpr.Call(JsExpr.Identifier("super"), arguments));

    /// <summary>The declarations of the variables <paramref name="expression"/> declares (`out var n`),
    /// or null for none.</summary>
    private JsStatement? Declarations(ExpressionSyntax expression) =>
        _converter.ExpressionVariables(expression, _annotations).Trim() is { Length: > 0 } declared
            ? JsStatement.Raw(declared)
            : null;

    /// <summary>
    /// The branches as one chain, each tested in turn and the first that holds taken: a branch with no
    /// test is the last one, taken whatever arrived.
    /// </summary>
    private static JsStatement Chain(IReadOnlyList<(JsExpr? Test, IReadOnlyList<JsStatement> Body)> branches)
    {
        JsStatement? rest = null;
        for (var i = branches.Count - 1; i >= 0; i--)
        {
            var (test, body) = branches[i];
            rest = test is null ? JsStatement.Block(body) : JsStatement.If(test, JsStatement.Block(body), rest);
        }
        return rest ?? JsStatement.Block([]);
    }

    /// <summary>The local a member's initializer is evaluated into before its base's constructor runs.</summary>
    private static string Evaluated(string slot) => "$$" + slot;

    /// <summary>
    /// The member's annotation, written a second time on the local that holds its start before the base's
    /// constructor runs, and recorded as a write of each type of the source it names, as the member's own
    /// declaration records it (#830). Unrecorded, the runtime's `NodeElement`, whose `_children` starts as
    /// a list of `Element`, wrote one more `Element` than its writers recorded, and its import of
    /// `./Element` was decided by the names its symbols name, the walk the record replaces.
    /// </summary>
    private string Annotated(Start start)
    {
        var annotation = $": {start.TsType}";
        if (DeclaredType(start.Origin) is { } declared && _modelFor(declared) is { } model)
            _converter.WrittenTwins.Wrote(model.GetSymbolInfo(declared).Symbol as ITypeSymbol ?? model.GetTypeInfo(declared).Type, annotation);
        return annotation;
    }

    /// <summary>The type a member's declaration spells: a primary constructor's parameter, a property, a field.</summary>
    private static TypeSyntax? DeclaredType(SyntaxNode? declaration) => declaration switch
    {
        ParameterSyntax parameter => parameter.Type,
        PropertyDeclarationSyntax property => property.Type,
        VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax declared } => declared.Type,
        _ => null,
    };

    /// <summary>Where a root stands among the roots.</summary>
    private static int Index(Constructors constructors, Root root) =>
        constructors.Roots.Select((candidate, i) => (candidate, i)).First(pair => pair.candidate == root).i;

    /// <summary>Whether TypeScript reads a member's type as one that may hold null.</summary>
    /// <summary>
    /// Whether TypeScript reads <paramref name="tsType"/> as holding a null: <c>any</c>, or a union with null or
    /// undefined at its top level. A function's <c>| null</c> after its arrow is its result's, and a function
    /// that may be null is parenthesised before its union (<c>((e: Edit) => void) | null</c>): split anywhere, a
    /// field of <c>(name: string) => string | null</c> was taken for one that may be null, started as a bare
    /// <c>null</c>, and the type check refused it (#1013).
    /// </summary>
    private static bool Nullable(string tsType)
    {
        if (tsType == "any") return true;
        var depth = 0;
        var start = 0;
        for (var i = 0; i < tsType.Length; i++)
        {
            var c = tsType[i];
            if (c == '=' && i + 1 < tsType.Length && tsType[i + 1] == '>')
            {
                // An arrow at the top level makes the whole a function, which no union around it reaches.
                if (depth == 0) return false;
                i++;
                continue;
            }
            if (c is '(' or '[' or '<' or '{') depth++;
            else if (c is ')' or ']' or '>' or '}') depth--;
            else if (c == '|' && depth == 0)
            {
                if (tsType[start..i].Trim() is "null" or "undefined") return true;
                start = i + 1;
            }
        }
        return tsType[start..].Trim() is "null" or "undefined";
    }

    private string Annotation => _annotations ? ": any" : "";

    private static JsStatement Assign(string name, JsExpr value) => Assign(JsExpr.Identifier(name), value);

    private static JsStatement Assign(JsExpr target, JsExpr value) =>
        JsStatement.Expression(JsExpr.Binary(target, "=", value));

    /// <summary>
    /// The name a constructor parameter is bound under, the one every reference to it is converted to:
    /// a primary constructor's camelCased, as a member it makes, and an explicit constructor's as
    /// written, each made a legal JavaScript name (`class` is `class$`).
    /// </summary>
    internal static string ParameterName(ParameterSyntax parameter, bool primary) =>
        (primary ? parameter.Identifier.ValueText.ToCamelCase() : parameter.Identifier.ValueText).ToJsIdentifier();

    /// <summary>An initializer, converted where the constructor runs it: a positional parameter it reads
    /// (`Tag = "#" + Id`) is the parameter itself, or the state the instance holds it in
    /// (<see cref="ConstructorPhase"/>).</summary>
    private string Initialized(ExpressionSyntax initializer, TypeSyntax type, ConstructorPhase phase) =>
        _converter.ConvertInitializer(initializer, () => _converter.InConstructor(phase,
            () => _converter.ConvertExpression(initializer, type.ValueText())), _annotations);

    /// <summary>
    /// The default of a declared type, asked of the SYMBOL where one is available. The syntax-only
    /// fallback cannot see through a name: it answers <c>null</c> for <c>char</c> and for every enum,
    /// where C# gives <c>'\0'</c> and the zero-valued member. It goes through the converter, which
    /// registers every struct the zero constructs for this module's imports.
    /// </summary>
    private string DefaultOf(TypeSyntax type) =>
        _modelFor(type)?.GetTypeInfo(type).Type is { } symbol
            ? _converter.DefaultAt(symbol, type)
            : TypeDeclarationExtensions.DefaultFor(type);
}
