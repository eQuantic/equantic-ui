using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Models;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Generates TypeScript code from parsed component definitions.
/// Output is designed to be bundled by Bun.
/// </summary>
public class TypeScriptEmitter
{
    /// <summary>Emit TypeScript type annotations (the default). False emits plain JavaScript —
    /// what a browser can run directly off an import map, no bundler in the path (the playground's
    /// mode). The OUTPUT language is the only thing that changes; every strategy stays the same.</summary>
    public bool TypeAnnotations { get; set; } = true;

    /// <summary>See <see cref="ConversionContext.DesignMode"/>. Off, and only a design tool turns
    /// it on — an SDK build must never emit the wrapper into a user's bundle.</summary>
    public bool DesignMode { get; set; }

    private TypeScriptCodeBuilder _builder = new();

    private MethodLowering? _lowering;

    /// <summary>How a method and a member's body are lowered, and every literal signature's
    /// parameter written: one path shared with the record and struct emitter (#432).</summary>
    private MethodLowering Lowering => _lowering ??= new MethodLowering(_converter, () => TypeAnnotations, ModelFor);

    /// <summary>
    /// An OPTIONAL parameter in a hand-written signature — <c>props?: any</c> in TypeScript, and
    /// plain <c>props</c> otherwise, because <c>?</c> in a JavaScript parameter list is a syntax
    /// error that costs the whole module.
    /// <para>
    /// The doc comment describing this had outlived the method itself, so four signatures went back
    /// to spelling <c>"props?: any"</c> by hand — and a component with a parameterless constructor
    /// emitted a module a browser refuses to parse. The claim on <see cref="MethodLowering.Param"/> that every
    /// literal signature goes through it was, for those four, simply false.
    /// </para>
    /// </summary>
    private string OptionalParam(string name, string type) => TypeAnnotations ? $"{name}?: {type}" : name;

    /// <summary><c>target = value;</c> as IR.</summary>
    private static JsStatement Assign(JsExpr target, JsExpr value) =>
        JsStatement.Expression(JsExpr.Binary(target, "=", value));

    /// <summary><c>if (this.name === undefined) this.name = value;</c> — a default applied only
    /// where props left the slot empty.</summary>
    private static JsStatement DefaultIfUndefined(string name, string value) =>
        JsStatement.If(
            JsExpr.Binary(JsExpr.ThisMember(name), "===", JsExpr.Identifier("undefined")),
            Assign(JsExpr.ThisMember(name), JsExpr.Opaque(value)), null);

    /// <summary>A C# block's statements, to be placed in a member body the emitter is assembling
    /// — no braces of their own.</summary>
    private JsStatement Contents(BlockSyntax block) =>
        JsStatement.Sequence(((JsBlock)_converter.ConvertBlockIr(block)).Statements);

    /// <summary>A type parameter's constraint as its class header writes it (#1854): a class that is not generic and has a
    /// twin, as a downcast asks it (<see cref="Strategies.Expressions.CastExpressionStrategy.NamesATwin"/>), named as any
    /// reference to it is (<see cref="DeclaredType"/>), and null for any other one, which leaves the parameter
    /// unconstrained. A class the server keeps has no twin to import. An interface with a twin
    /// (<see cref="InterfaceTwin"/>) is named the same way (#1878). Plain JavaScript writes no type parameter, so it
    /// names no constraint and imports none: the constraint's import would have been a module plain JavaScript loads for
    /// nothing.</summary>
    private string? ConstraintType(TypeSyntax type)
    {
        if (!TypeAnnotations) return null;
        if (ModelFor(type)?.GetTypeInfo(type).Type is not INamedTypeSymbol bound) return null;
        string name;
        if (InterfaceTwin.NameOf(bound) is { } face)
        {
            // The header writes the interface's twin by its name, a write of it (#830); a class's is DeclaredType's.
            _converter.WrittenTwins.Wrote(bound);
            name = face;
        }
        else if (bound is { TypeKind: TypeKind.Class, IsGenericType: false } && Strategies.Expressions.CastExpressionStrategy.NamesATwin(bound))
            name = DeclaredType(type);
        else return null;
        // Imported as any other name the module writes: the scan of a class's references reads its members, never its
        // where clause, so a constraint only the header names reached no import.
        if (bound.IsRuntimeProvided()) _converter.UsedRuntimeTypes.Add(name);
        else _converter.UsedAppTypes.Add(name);
        return name;
    }

    /// <summary>The model that can answer for THIS node's tree — a component and the types it
    /// references may live in different files of one compilation, and Roslyn throws for a node
    /// from another tree.</summary>
    private SemanticModel? ModelFor(SyntaxNode node)
    {
        if (_converter.Model is not { } model) return null;
        if (ReferenceEquals(node.SyntaxTree, model.SyntaxTree)) return model;
        return model.Compilation.ModelOf(node.SyntaxTree);
    }

    /// <summary>The symbol of a declared type — what the hydration spec is computed from — or
    /// null where no model can say (a rewritten node, an isolated snippet).</summary>
    private ITypeSymbol? BindType(TypeSyntax? type) =>
        type is null ? null : ModelFor(type)?.GetTypeInfo(type).Type;

    /// <summary>
    /// The default of a declared type, asked of the SYMBOL where a model can say, as the record
    /// emitter asks it: the syntax alone cannot see through a name, and answered null for an enum, a
    /// char and every struct, so a property of an enum type read undefined where C# reads its zero
    /// member (#483).
    /// </summary>
    private string DefaultOf(TypeSyntax type) =>
        BindType(type) is { } symbol ? _converter.DefaultAt(symbol, type) : TypeDeclarationExtensions.DefaultFor(type);

    /// <summary>Whether an action's parameter is the request's cancellation token, which never crosses: a
    /// <c>CancellationToken</c> or a nullable one, the rule the server reads by
    /// (<c>ServerActionsEndpoint</c>).</summary>
    private bool IsCancellationToken(ParameterDefinition parameter) => BindType(parameter.Node?.Type) switch
    {
        null or IErrorTypeSymbol => parameter.Type.TrimEnd('?') is "CancellationToken" or "System.Threading.CancellationToken",
        var type => type.IsNamed("System.Threading.CancellationToken"),
    };

    /// <summary>The VALUE a [ServerAction] resolves to on the client: its return type with the
    /// task unwrapped — <c>Task&lt;List&lt;Todo&gt;&gt;</c> is <c>List&lt;Todo&gt;</c>; void and a
    /// bare Task carry nothing.</summary>
    private ITypeSymbol? ActionValueType(MethodDeclarationSyntax? method)
    {
        if (method is null || ModelFor(method)?.GetDeclaredSymbol(method) is not IMethodSymbol symbol)
            return null;
        return symbol.ReturnType switch
        {
            INamedTypeSymbol { Arity: 1 } task when task.OriginalDefinition.ToDisplayString()
                is "System.Threading.Tasks.Task<TResult>" or "System.Threading.Tasks.ValueTask<TResult>"
                => task.TypeArguments[0],
            { SpecialType: SpecialType.System_Void } => null,
            INamedTypeSymbol bare when bare.ToDisplayString()
                is "System.Threading.Tasks.Task" or "System.Threading.Tasks.ValueTask" => null,
            var other => other,
        };
    }

    /// <summary>The in-source types this module's hydration specs NAME. They are emitted into the
    /// body (a spec says <c>[Todo]</c>, meaning the class), but they appear in no syntax the type
    /// scan walks — a record reaches a page only as a field's declared type or an action's return
    /// type, neither of which used to produce a runtime reference. Collected here and added to the
    /// import candidates, or the module loads into "Todo is not defined".</summary>
    private readonly HashSet<string> _hydrationReferences = new();
    /// <summary>The vocabulary twins a hydration spec names (<c>of: Rect</c>): imported from the
    /// runtime, never from a sibling module.</summary>
    private readonly HashSet<string> _hydrationRuntimeReferences = new();

    /// <summary>The runtime class a C# KEYWORD annotates as. <c>decimal</c> is the only one: every
    /// other runtime-backed type is spelled the same in both languages, so the type scan sees the
    /// name in the syntax and routes the import itself. This one the TRANSLATION invents, and a
    /// name no walk can see is a name no import covers.</summary>
    internal const string Decimal = "Decimal";

    /// <summary>Runtime names an ANNOTATION introduced — same contract as
    /// <see cref="_hydrationReferences"/>, and merged into the import candidates beside it.</summary>
    private readonly HashSet<string> _annotationReferences = new();

    /// <summary>The TS annotation for a C# type, registering any runtime class the mapping names.
    /// Every emitting call site goes through here rather than the static mapper, so a translated
    /// name cannot reach the output without its import.</summary>
    private string Annotate(string? csharpType)
    {
        var ts = CSharpTypeToTypeScript(csharpType);
        // The name can arrive wrapped — `Decimal[]`, `Decimal | null`, `Map<string, Decimal>` — so
        // the test is on the IDENTIFIERS the annotation is made of, not on the whole string.
        foreach (var name in System.Text.RegularExpressions.Regex.Matches(ts, "[A-Za-z_][A-Za-z0-9_]*"))
        {
            if (name.ToString() == Decimal) _annotationReferences.Add(Decimal);
        }
        return ts;
    }

    /// <summary>
    /// The class's TYPED BOUNDARY: <c>static get $hydration() { return { total: 'decimal', … }; }</c>,
    /// naming the values the server carries to this component (the hydration manifest) and how each is
    /// coerced: by its wire spec where its JSON form differs from its runtime type (HydrationSpec), and
    /// <c>'declared'</c> otherwise. The runtime adopts exactly the keys this map lists, so a value the
    /// server sends lands even in a member the instance has not assigned yet (a captured
    /// primary-constructor parameter the router did not pass). A value the build refuses has no key, nor has a
    /// collection of the app's own whose code the browser runs (<see cref="HeldObjects.Crosses"/>), and nothing is emitted for a component the manifest does not
    /// describe: it never receives state.
    /// </summary>
    private void EmitHydrationMap(TypeScriptCodeBuilder.ClassBuilder c, ComponentDefinition component, IReadOnlyList<CarriedValue> carried,
        HeldObjects held)
    {
        if (carried.Count == 0) return;
        var entries = carried
            .Where(value => value.Projection is not null || held.Crosses(value.Member, value.Type))
            .Select(value => $"{value.Key}: {(value.Projection is { } projection
                ? ProjectionSpec(value.Type, projection, held, WhereDeclared(value, component))
                : HeldSpec(value, held, WhereDeclared(value, component)) ?? "'declared'")}")
            .ToList();
        if (entries.Any(HydrationSpec.NamesItself)) component.UsedHelpers.Add(Eq.Import);
        // A GETTER, never a field: the map can name a class (`_geometry: BarChartGeometry`), and a
        // static field initializer runs when THIS class is defined — which, inside the runtime
        // bundle's import cycles, came before the named class was, and the whole bundle failed to
        // load on a TDZ ReferenceError. The runtime reads the map when it hydrates, after every
        // module has loaded.
        c.Member(JsClassMember.Getter("static ", "$hydration", "",
            JsStatement.Raw(entries.Count == 0 ? "return {};" : $"return {{ {string.Join(", ", entries)} }};")));
    }

    /// <summary>Where a value the server carries is declared, by its type, or the component where no source says.</summary>
    private static SyntaxNode? WhereDeclared(CarriedValue value, ComponentDefinition component) =>
        value.Member?.ReadDeclarations().FirstOrDefault()?.GetSyntax() switch
        {
            VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax field } => field.Type,
            PropertyDeclarationSyntax property => property.Type,
            ParameterSyntax { Type: { } type } => type,
            var other => other ?? component.ClassSyntax,
        };

    /// <summary>
    /// Which members the parent hands a component the server carries values to:
    /// <c>static get $handed() { return ['symbol']; }</c>. The runtime knows the component by them once
    /// its tree changes, and a member it does not name is always the server's (<see cref="HandedMembers"/>).
    /// <c>$loads</c> names the ones among them the server's own code writes, or may. Each is named by the slot
    /// the twin keeps it in, and a slot a type and its base each keep a member in is named once.
    /// </summary>
    private static void EmitHandedMembers(TypeScriptCodeBuilder.ClassBuilder c, IReadOnlyList<HandedMember> handed)
    {
        Names("$handed", handed);
        Names("$loads", handed.Where(member => member.IsLoaded));

        void Names(string getter, IEnumerable<HandedMember> members)
        {
            var names = string.Join(", ", members.Select(member => $"'{member.Member.TwinSlot()}'").Distinct());
            if (names.Length > 0)
                c.Member(JsClassMember.Getter("static ", getter, "", JsStatement.Raw($"return [{names}];")));
        }
    }

    /// <summary>
    /// A server value's spec: the projection it crosses as, which is plain data and never the twin of
    /// its class. A twin's getters compute from members, and a projection holds only the members the
    /// browser reads, so rebuilt on the twin it would answer from members that never crossed. Each leaf
    /// the projection reads is coerced by its C# type, the way a field of that type would be.
    /// </summary>
    private string ProjectionSpec(ITypeSymbol? type, string projection, HeldObjects held, SyntaxNode? at)
    {
        var reads = new ProjectionReads();
        foreach (var read in projection.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var presence = read.EndsWith('?');
            var node = reads;
            var current = type;
            foreach (var segment in (presence ? read[..^1] : read).Split('.'))
            {
                current = MemberType(current, segment);
                node = node.Child(segment);
            }
            if (!presence) node.Leaf = current;
        }
        return Members(reads, held, at) ?? "{ members: {} }";
    }

    /// <summary>The spec of what a member of the component holds, given to the very object it holds where that one stays
    /// (<see cref="HeldObjects.Stays"/>).</summary>
    private string? HeldSpec(CarriedValue value, HeldObjects held, SyntaxNode? at) => SpecOf(value.Type, held, isHeld: true, at) is { } spec
        ? held.Stays(value.Member, value.Type) ? $"{{ same: {spec} }}" : spec
        : null;

    /// <summary>What a value of <paramref name="type"/> becomes in the browser, where the component's own code says what it
    /// runs of the app's classes. Each class it is made again on is kept with <paramref name="at"/>, where the value is
    /// declared, to be asked once the code that may name it is written (<see cref="CSharpToJsConverter.RefuseOneMadeAgain"/>).</summary>
    private string? SpecOf(ITypeSymbol? type, HeldObjects held, bool isHeld, SyntaxNode? at) =>
        HydrationSpec.For(type, _hydrationReferences, _hydrationRuntimeReferences, made =>
            {
                _converter.WrittenTwins.Wrote(made);
                if (at is not null) _madeAgain.Add((made, at));
            }, held, isHeld, _converter.PairParts);

    /// <summary>The classes this module's specs make a value again on, each with where the value is declared.</summary>
    private readonly List<(INamedTypeSymbol Type, SyntaxNode At)> _madeAgain = [];

    /// <summary>The members of one level that need coercing, or null when every one crosses as it is.</summary>
    private string? Members(ProjectionReads node, HeldObjects held, SyntaxNode? at)
    {
        var entries = new List<string>();
        foreach (var (segment, child) in node.Children)
        {
            var spec = child.Children.Count > 0
                ? Members(child, held, at)
                : SpecOf(child.Leaf, held, isHeld: false, at);
            if (spec is not null) entries.Add($"{segment.ToCamelCase()}: {spec}");
        }
        return entries.Count == 0 ? null : $"{{ members: {{ {string.Join(", ", entries)} }} }}";
    }

    /// <summary>The C# type of the member a projection reads, as the value's type or one it derives from declares it.</summary>
    private static ITypeSymbol? MemberType(ITypeSymbol? type, string name)
    {
        // A nullable struct's members are the struct's: its `.Value` never reaches a projection's path.
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
            type = nullable.TypeArguments[0];
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers(name))
            {
                if (member is IPropertySymbol { IsIndexer: false } property) return property.Type;
                if (member is IFieldSymbol field) return field.Type;
            }
        }
        return type?.AllInterfaces
            .SelectMany(face => face.GetMembers(name))
            .OfType<IPropertySymbol>()
            .Select(property => property.Type)
            .FirstOrDefault();
    }

    /// <summary>
    /// A constructor parameter as the twin's signature binds it: under the name the constructor BODY reads it by, the
    /// one IdentifierStrategy gives a parameter, as written and made a legal JS identifier, with its C# default as a
    /// JS default (<c>variant: any = 'primary'</c>), so <c>new Button("x")</c> runs the body with what C# guarantees.
    /// Camel-cased instead, <c>string Label</c> was <c>constructor(label…)</c> beside a body reading <c>Label</c>, and
    /// <c>@default</c> bound <c>default</c>. Through the signature writers, which leave the annotation out in plain
    /// JavaScript (#1574). A component's twin and an <c>HtmlElement</c>'s write their parameters through this one
    /// writer (#1837).
    /// </summary>
    private string ConstructorParameter(ParameterDefinition parameter, bool primary) => parameter.DefaultValueNode != null
        ? Lowering.ParamWithDefault(ParameterName(parameter, primary), "any", _converter.ConvertExpression(parameter.DefaultValueNode, parameter.Type))
        : OptionalParam(ParameterName(parameter, primary), "any");

    /// <summary>What a constructor of a twin that has several takes (<see cref="ComponentConstructors.Choosing"/>), each parameter as
    /// <see cref="ConstructorParameter"/> binds one.</summary>
    private IReadOnlyList<(string Name, JsExpr? Default)> Taken(MethodDefinition? constructor) => (constructor?.Parameters ?? []).Select(parameter =>
        (ParameterName(parameter, constructor!.IsPrimaryConstructor), parameter is { IsService: false, DefaultValueNode: { } given }
            ? JsExpr.Opaque(_converter.ConvertExpression(given, parameter.Type)) : null)).ToList();

    /// <summary>The name a component's constructor binds a parameter under, which is the one every read of it in the
    /// constructor is converted to: a primary constructor's camelCased, as the state a member reads it from is, and an
    /// explicit one's as written (<see cref="TwinConstructor.ParameterName"/>). Bound as written, a primary
    /// <c>int Width</c> was a parameter <c>Width</c> beside a base call that read <c>width</c>.</summary>
    private static string ParameterName(ParameterDefinition parameter, bool primary) =>
        (primary ? parameter.Name.ToCamelCase() : parameter.Name).ToJsIdentifier();

    /// <summary>
    /// A constructor parameter resolved from the browser's container, into a local of its own, or into the parameter where
    /// the constructor takes it (<see cref="AskedWhereNotPassed"/>).
    /// </summary>
    /// <param name="service">The parameter.</param>
    /// <param name="component">The component whose constructor takes it.</param>
    /// <param name="local">The local's name, the one the code after it reads the parameter by.</param>
    /// <param name="mayBePassed">Whether someone else could pass it (<see cref="BrowserServices.Key"/>).</param>
    /// <param name="leavesTheMissingToItsReads">Whether one the browser has not is handed over as missing, rather than
    /// refused here.</param>
    /// <param name="intoTheParameter">Whether <paramref name="local"/> is bound already, as the constructor's parameter.</param>
    private IEnumerable<JsStatement> Resolution(ParameterDefinition service, ComponentDefinition component, string local, bool mayBePassed,
        bool leavesTheMissingToItsReads = false, bool intoTheParameter = false)
    {
        // Emitting any `$eq.*` REQUIRES the module to import `$eq` — the strategies signal that through
        // UsedHelpers, and this one did not: the resolve line shipped, the import did not, and the page
        // died on "$eq is not defined" the moment it constructed.
        component.UsedHelpers.Add(Eq.Import);
        // The key is written by the one writer of it: an app's own service carries the implementation its
        // registration names, so the browser builds the class the server's container hands out (#1335).
        var key = _converter.ServiceKey(service.ServiceKey!, service.ServiceType,
            service.IsRequiredService ? component.Name : null,
            (SyntaxNode?)service.Node ?? component.ClassSyntax!, mayBePassed);
        yield return JsStatement.Raw($"{(intoTheParameter ? "" : "const ")}{local} = {Eq.ResolveService}({key});");

        // The twin of CapabilityScope.Require: a component that declared it cannot work without this one says
        // so HERE, where the capability is missing, rather than letting undefined travel into its own code and
        // fail at a member access that never mentions capabilities. The two targets have to agree about this,
        // or the browser is the lenient one and the bug only exists there.
        if (service.IsRequiredService && !leavesTheMissingToItsReads)
            yield return JsStatement.Raw($"if ({local} === undefined || {local} === null) throw new Error("
                + $"'{component.Name} needs {service.ServiceKey}, and nothing provides one in the browser. "
                + $"Register it in Program.cs, builder.Services.AddSingleton<{service.ServiceKey}, TImplementation>(), "
                + $"or declare the parameter as {service.ServiceKey}? if the component can work without it.');");
    }

    /// <summary>
    /// What a component's constructor writes for a service it takes: <c>if (clock === undefined) { clock = …; }</c>, the
    /// container's where nobody hands it one. A caller that hands one, or C#'s <c>null</c>, is what .NET's caller is, and the
    /// component holds what it was handed (<see cref="ServicePlaces"/>, #2868, #3041).
    /// </summary>
    private JsStatement AskedWhereNotPassed(ParameterDefinition service, ComponentDefinition component, bool primary)
    {
        var parameter = ParameterName(service, primary);
        return JsStatement.If(JsExpr.Binary(JsExpr.Identifier(parameter), "===", JsExpr.Identifier("undefined")),
            JsStatement.Block(Resolution(service, component, parameter, mayBePassed: !IsPage(component), intoTheParameter: true).ToList()), null);
    }

    /// <summary>
    /// How the container builds a page whose twin takes an interface in its constructor:
    /// <c>static $fromServices() { const mark = …; return new this(undefined, mark); }</c>, which the browser's router
    /// calls where the server calls <c>ActivatorUtilities</c>. The constructor itself stays what the page's author wrote,
    /// so one drawn by another component is built with what that component passes (#2070). A page written as DOM keeps
    /// every interface in its signature (#1837) and asks for none itself, so there each one its browser code reads is asked
    /// for here: one only a prefetch reads is the server's, and the browser may have nothing to build it from. A component's
    /// services are its constructor's to ask for (<see cref="AskedWhereNotPassed"/>), and go undefined.
    /// </summary>
    private void EmitPageConstruction(ComponentDefinition component, TypeScriptCodeBuilder.ClassBuilder c)
    {
        EmitLayoutConstruction(component, c);
        var parameters = ConstructorsOf(component).Default?.Parameters;
        if (component.IsAbstract || parameters is null || !IsPage(component)) return;
        // One nobody registers, on a page that can work without it, is the null its default already is.
        var asked = parameters.Where(p => p.ServiceKey is not null && (!p.IsService || component.IsPrimitive && CrossesWith(component, p))
            && (p.IsRequiredService || p.IsService || AppServices.All(p.ServiceKey).Count > 0)).ToList();
        if (asked.Count == 0) return;

        // A package's service (`IConfiguration`) is the server's, and no line of the app's could bring it here. A DOM page may
        // name one in code only its prefetch runs, which the build cannot tell from the rest, so the page is built without it.
        var statements = asked.SelectMany(p => Resolution(p, component, p.Name.ToJsIdentifier(), mayBePassed: false,
            leavesTheMissingToItsReads: component.IsPrimitive && p.ServiceType is { } service
                && !AppServices.IsTheAppsToRegister(service) && service.ContainingAssembly?.IsSdk() != true)).ToList();
        var passed = parameters.Select(p => asked.Contains(p) ? p.Name.ToJsIdentifier() : "undefined").ToList();
        while (passed[^1] == "undefined") passed.RemoveAt(passed.Count - 1);
        statements.Add(JsStatement.Raw($"return new this({string.Join(", ", passed)});"));
        c.Member(JsClassMember.Method("static ", "$fromServices", "", "", "", JsStatement.Block(statements)));
    }

    /// <summary>
    /// How the browser builds a layout whose twin runs another constructor by itself:
    /// <c>static $aroundPage(page) { return new this(Symbol.for('Frame(…VisualNode)'), page); }</c>. <c>UseLayout</c> asks for a
    /// constructor that takes the page and nothing else, and the server calls that one, where the twin's own may take a service
    /// first.
    /// </summary>
    private void EmitLayoutConstruction(ComponentDefinition component, TypeScriptCodeBuilder.ClassBuilder c)
    {
        if (component.IsAbstract || SymbolOf(component)?.InstanceConstructors.FirstOrDefault(constructor => constructor is
                { DeclaredAccessibility: Accessibility.Public, Parameters: [{ Type.Name: "VisualNode" } page] } && page.Type.ContainingAssembly.IsSdk()) is not { } around
            || ComponentConstructors.NameOf(around) is not { } name) return;
        c.Member(JsClassMember.Method("static ", "$aroundPage", "", Lowering.Param("page", "any"), "",
            JsStatement.Block([JsStatement.Return(JsExpr.New(JsExpr.This, [name, JsExpr.Identifier("page")]))])));
    }

    /// <summary>Whether code of <paramref name="component"/> that crosses reads what <paramref name="parameter"/> brings.</summary>
    private bool CrossesWith(ComponentDefinition component, ParameterDefinition parameter) =>
        parameter.Node is not { } node || ModelFor(node) is not { } model
        || model.GetDeclaredSymbol(node) is not IParameterSymbol symbol
        || PassedValues.CrossingCodeReads(symbol, tree => model.Compilation.ModelOf(tree));

    /// <summary>Whether the container builds <paramref name="component"/> as a page, asked of its symbol
    /// (<see cref="Services.ServiceRegistrations.IsPage"/>).</summary>
    private bool IsPage(ComponentDefinition component) =>
        component.ClassSyntax is { } declaration
        && ModelFor(declaration)?.GetDeclaredSymbol(declaration) is INamedTypeSymbol symbol
        && AppServices.IsPage(symbol);

    /// <summary>
    /// What a constructor's parameters store before its body runs. A PRIMARY constructor's parameter is stored where a
    /// member reads it, as a class's is (<see cref="TypeDeclarationExtensions.HoldsParameter"/>): one only an initializer
    /// reads is the constructor's. An explicit constructor stores nothing, since its body writes what C# writes: a
    /// parameter was written over the auto-property of its name first, so a body that writes it under a condition, or
    /// not at all, left the parameter where C# leaves the initializer's value (#2772). Shared by a component's twin and an
    /// <c>HtmlElement</c>'s, whose own rule stored every parameter under its name, a member nothing read
    /// (<c>this.label</c> beside a body writing <c>_label</c>, #1837).
    /// </summary>
    private IEnumerable<JsStatement> ParameterStores(ComponentDefinition component, MethodDefinition? constructor)
    {
        if (constructor is not { IsPrimaryConstructor: true }) yield break;
        // A component's service is held apart, as it is once the constructor asked for it; an HtmlElement's as any value is.
        foreach (var param in constructor.Parameters.Where(parameter => component.IsPrimitive || !parameter.IsService))
        {
            // A reference to the caller's variable is no value a member holds: what the constructor runs reads it (VariableReference).
            if (param.Node is { } reference && VariableReference.Is(reference)) continue;
            if (!IsHeld(component, param)) continue;
            var slot = param.Node is { } held ? held.HeldSlot(ModelFor(held)) : param.Name.ToCamelCase();
            var local = ParameterName(param, primary: true);
            // One a function of the constructor's shares with the members, over a base: the instance reads that same
            // parameter (TwinConstructor.Shared).
            yield return component.ClassSyntax is { } type && param.Node is { } declared
                && ComponentInitializers.OverABaseOfItsOwn(type, ModelFor(type))
                && type.SharesParameter(declared, ModelFor(declared))
                ? TwinConstructor.Shared(slot, local)
                : JsStatement.If(JsExpr.Binary(JsExpr.Identifier(local), "!==", JsExpr.Identifier("undefined")),
                    Assign(JsExpr.ThisMember(slot), JsExpr.Identifier(local)), null);
        }
    }

    /// <summary>
    /// The constructors the twin of <paramref name="component"/> runs: the one a call with no name does
    /// (<see cref="ComponentConstructors.DefaultOf"/>), and every other one, by the name a call hands for it. With no model to
    /// ask, the widest alone.
    /// </summary>
    private (MethodDefinition? Default, IReadOnlyList<(MethodDefinition Constructor, JsExpr Name)> Named) ConstructorsOf(ComponentDefinition component)
    {
        if (component.Constructors.Count < 2 || SymbolOf(component) is not { } type)
            return (component.Constructors.OrderByDescending(constructor => constructor.Parameters.Count).FirstOrDefault(), []);
        MethodDefinition? own = null;
        var named = new List<(MethodDefinition, JsExpr)>();
        foreach (var constructor in component.Constructors)
        {
            var symbol = DeclarationOf(constructor) is { } declared
                ? ModelFor(declared)?.GetDeclaredSymbol(declared) as IMethodSymbol
                : type.InstanceConstructors.FirstOrDefault(ComponentConstructors.IsPrimary);
            if (ComponentConstructors.NameOf(symbol) is { } name) named.Add((constructor, name));
            else own ??= constructor;
        }
        return (own, named);
    }

    /// <summary>
    /// What <paramref name="constructor"/> runs before its own body: what <paramref name="root"/> writes for one that hands
    /// its work to no other, and for one that does, with <c>: this(…)</c>, everything the constructor it reaches runs
    /// (<see cref="TwinConstructor.Chained"/>).
    /// </summary>
    private IReadOnlyList<JsStatement> BeforeTheBody(ComponentDefinition component, MethodDefinition? constructor, TwinConstructor twin,
        Func<MethodDefinition?, IReadOnlyList<JsStatement>> root, int depth = 0)
    {
        if (DeclarationOf(constructor)?.Initializer is not { } chain
            || !chain.ThisOrBaseKeyword.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.ThisKeyword)
            || depth >= component.Constructors.Count) return root(constructor);
        var reached = ReachedBy(component, chain);
        return twin.Chained(chain, DeclarationOf(reached), [.. (reached?.Parameters ?? []).Select(parameter => parameter.Node).OfType<ParameterSyntax>()],
            depth, () => BeforeTheBody(component, reached, twin, root, depth + 1));
    }

    /// <summary>The constructor a <c>: this(…)</c> reaches, asked of the model, and by how many arguments it passes where there
    /// is none. Null for one that takes nothing and writes nothing, which the component's definition leaves out.</summary>
    private MethodDefinition? ReachedBy(ComponentDefinition component, ConstructorInitializerSyntax chain)
    {
        if (ModelFor(chain)?.GetSymbolInfo(chain).Symbol is not IMethodSymbol target)
            return component.Constructors.FirstOrDefault(candidate => DeclarationOf(candidate) != chain.Parent
                && candidate.Parameters.Count == chain.ArgumentList.Arguments.Count);
        return target.ReadDeclarations().FirstOrDefault()?.GetSyntax() is ConstructorDeclarationSyntax declared
            ? component.Constructors.FirstOrDefault(candidate => DeclarationOf(candidate) == declared)
            : component.Constructors.FirstOrDefault(candidate => candidate.IsPrimaryConstructor);
    }

    /// <summary>An explicit constructor's declaration, or null for a primary one.</summary>
    private static ConstructorDeclarationSyntax? DeclarationOf(MethodDefinition? constructor) =>
        ((SyntaxNode?)constructor?.BodyNode ?? constructor?.ExpressionBodyNode?.Parent)?.Parent as ConstructorDeclarationSyntax;

    /// <summary>Whether a component's twin stores a primary constructor's parameter, which it does where the instance
    /// holds it (<see cref="TypeDeclarationExtensions.HoldsParameter"/>), and for every one of an <c>HtmlElement</c>'s,
    /// one that only initializes the member of its name included, whose slot that is.</summary>
    private bool IsHeld(ComponentDefinition component, ParameterDefinition parameter) =>
        component.IsPrimitive || component.ClassSyntax is not { } type || parameter.Node is not { } declared
        || type.HoldsParameter(declared, ModelFor(declared));

    /// <summary>
    /// A constructor's C# body as statements: its block, or the arrow a one-line constructor is written with, whose
    /// expression is a statement and returns nothing. Only the block was read once, so
    /// <c>public Chart(x) => _x = x;</c> assigned nothing. Shared by a component's twin and an
    /// <c>HtmlElement</c>'s, which ran neither (#1837). A body that returns early ends itself alone: what the caller's object
    /// initializer assigns comes after it.
    /// </summary>
    private IEnumerable<JsStatement> ConstructorBody(MethodDefinition? constructor, TwinConstructor twin)
    {
        if (constructor?.BodyNode is { } block)
            return DeclarationOf(constructor) is { } declared && TwinConstructor.ReturnsEarly(declared) ? [twin.AsAFunction([Contents(block)])] : [Contents(block)];
        if (constructor?.ExpressionBodyNode is { } expression) return Lowering.ExpressionBody(expression, returns: false).Statements;
        return [];
    }

    /// <summary>A Build method's body as IR: its block, its expression as a return, or the
    /// fallback — and the node its first line maps to.</summary>
    private (JsStatement Body, SyntaxNode? Source) BuildBody(MethodDeclarationSyntax? build, JsStatement fallback)
    {
        if (build?.Body != null) return (_converter.ConvertBlockIr(build.Body), build.Body);
        if (build?.ExpressionBody != null)
        {
            var expression = build.ExpressionBody.Expression;
            return (Lowering.ExpressionBody(expression, returns: true), expression);
        }
        return (JsStatement.Block(new[] { fallback }), null);
    }

    /// <summary>An initializer converted in a scope of its own, in an arrow that declares what it declares
    /// and binds — see <see cref="CSharpToJsConverter.ConvertInitializer"/>. Every initializer the emitter
    /// writes goes through here: a field's, a property's and a prop's default, in a constructor or on the
    /// class.</summary>
    private string Initializer(ExpressionSyntax expression, string? type) =>
        _converter.ConvertInitializer(expression, () => _converter.ConvertExpression(expression, type), TypeAnnotations);

    public TypeScriptCodeBuilder.ClassBuilder? ClassBuilder { get; set; }

    private void WriteLn(string line = "") => _builder.Line(line);
    private void Indent() => _builder.Indent();
    private void Dedent() => _builder.Dedent();
    private readonly CSharpToJsConverter _converter = new();
    private ComponentDependencyResolver? _dependencyResolver;
    private (Compilation Compilation, ComponentDependencyResolver Modules)? _scanOfTheCompilation;

    /// <summary>
    /// C# primitive and .NET-compat type names that map to JS primitives or the <c>$eq.*</c> runtime,
    /// excluded from generated <c>import { X } from "./X"</c> lines. A NAME, so it yields to what the
    /// module's own symbols say (<see cref="NamesAppType"/>): a class of the app or of a project it
    /// references that is called <c>Type</c> or <c>Uri</c> is a module the build writes, and a page that
    /// names it imports it (#888). Before, the name alone dropped the import, the build said nothing,
    /// and the browser met a name nothing defined.
    /// </summary>
    private static readonly HashSet<string> NonImportableTypes = new(StringComparer.Ordinal)
    {
        // C# primitives
        "int", "uint", "long", "ulong", "short", "ushort", "byte", "sbyte",
        "float", "double", "decimal", "bool", "char", "string", "object", "void", "dynamic", "nint", "nuint",
        // BCL / .NET-compat types backed by the runtime or JS built-ins
        "DateTime", "DateTimeOffset", "TimeSpan", "DateOnly", "TimeOnly", "Guid", "Math", "MathF",
        "Convert", "Console", "Enumerable", "Task", "Action", "Func", "Nullable",
        "StringBuilder", "Regex", "Exception", "Type", "Uri",
    };

    /// <summary>
    /// The .NET-compat VALUE TYPES the runtime exports. Their values are built through
    /// <c>$eq.time.*</c> / <c>$eq.num.*</c>, so they look like helpers rather than types — but an
    /// annotation can NAME one (<c>selected: DateOnly | null</c>, from a <c>DateOnly?</c>
    /// parameter), and a named type that nothing imports is a module that does not compile. That
    /// reaches a user as a blank page, never as an error, which is why both import paths consult
    /// this and not just the one that happened to hit it first.
    /// </summary>
    internal static readonly IReadOnlySet<string> RuntimeValueTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "DateTime", "DateOnly", "TimeOnly", "TimeSpan", "DateTimeOffset", "Decimal",
        // The cancellation trio (utils/cancellation.ts): built through `$eq.cancellation`, named by
        // the parameter a provider takes its token in.
        "CancellationToken", "CancellationTokenSource", "CancellationTokenRegistration",
        // A culture's number format, read through `$eq.text.numberFormat` and named by the parameter a
        // method takes it in: the culture's data under .NET's names (utils/culture.ts, #1765).
        "NumberFormatInfo",
    };

    /// <summary>
    /// Sets the dependency resolver for automatic dependency detection
    /// </summary>
    /// <summary>Forwarded to the converter — see <see cref="CSharpToJsConverter.SymbolsAreAuthoritative"/>.</summary>
    public bool SymbolsAreAuthoritative
    {
        get => _converter.SymbolsAreAuthoritative;
        set => _converter.SymbolsAreAuthoritative = value;
    }

    /// <summary>The runtime's manifest (<c>runtime.modules.json</c>), when the build was handed one: each name the
    /// runtime provides is imported from the module of its set that exports it (#2196). Null imports every such name
    /// from <c>@equantic/runtime</c>.</summary>
    internal Services.RuntimeModules? RuntimeModules { get; set; }

    private RuntimeImports? _runtimeImports;

    /// <summary>
    /// The imports of <paramref name="names"/> from the runtime, each from the module that exports it. A name of a
    /// transpiled twin the manifest lacks is refused at <paramref name="at"/>, which is where the page would have
    /// failed to load.
    /// </summary>
    internal IReadOnlyList<JsImport> RuntimeImportsOf(IEnumerable<string> names, SyntaxNode? at) =>
        (_runtimeImports ??= new RuntimeImports(() => RuntimeModules, () => ProjectCompilation, () => Capabilities)).Of(names,
            name => { if (at is not null) _converter.Report(at, ConversionSeverity.Error, "EQ0003", RecordTypeEmitter.RuntimeSetRefusal(name)); });

    /// <summary><paramref name="module"/> with the app's own classes registered for the capabilities its imports of the library
    /// ask for (<see cref="AppCapabilities"/>).</summary>
    private JsModule Answering(JsModule module, string self, SyntaxNode? at) =>
        at is null ? module : _converter.AppCapabilities(RuntimeModules, names => RuntimeImportsOf(names, at)).Answering(module, self, at);

    /// <summary>Forwarded to the converter — see <see cref="CSharpToJsConverter.ProjectCompilation"/>.</summary>
    internal Compilation? ProjectCompilation
    {
        get => _converter.ProjectCompilation;
        set => _converter.ProjectCompilation = value;
    }

    /// <summary>Forwarded to the converter — see <see cref="CSharpToJsConverter.ResourceIds"/>.</summary>
    internal Services.ResourceCatalogIds? ResourceIds
    {
        get => _converter.ResourceIds;
        set => _converter.ResourceIds = value;
    }

    /// <summary>Forwarded to the converter: see <see cref="ConversionContext.Capabilities"/>.</summary>
    internal IReadOnlyDictionary<string, string> Capabilities
    {
        get => _converter.Capabilities;
        set => _converter.Capabilities = value;
    }

    /// <summary>Forwarded to the converter — see <see cref="CSharpToJsConverter.AppServices"/>.</summary>
    internal Services.ServiceRegistrations AppServices
    {
        get => _converter.AppServices;
        set => _converter.AppServices = value;
    }

    public void SetDependencyResolver(ComponentDependencyResolver resolver)
    {
        _dependencyResolver = resolver;
        _converter.SetFallbackTypeReceivers(resolver.GetAllStaticHelpers(), resolver.GetRuntimeProvidedTypes());
    }

    /// <summary>The model backing the CURRENT emission — the import collector asks it for the type
    /// of a target-typed <c>new(...)</c>, whose syntax states no name at all.</summary>
    private SemanticModel? _semanticModel;

    public List<TypeScriptCodeBuilder.SourceMapping> GetLastMappings() => _builder.GetMappings();

    /// <summary>Transpilation diagnostics raised during the most recent <see cref="Emit"/> call.</summary>
    public IReadOnlyList<ConversionDiagnostic> GetLastDiagnostics() => _converter.Diagnostics;

    /// <summary>Track L D3: the resx reads the last emit rewrote — the compiler aggregates them
    /// into the per-culture catalog set.</summary>
    public IReadOnlyList<Services.ResourceUse> GetLastResourceUses() => _converter.ResourceUses;

    /// <summary>What the last component emitted carries to the browser, which its twin adopts; null for a module of any
    /// other kind.</summary>
    internal HydrationManifest? LastManifest { get; private set; }

    /// <summary>
    /// Where every module this emitter writes starts, a component's and a class's alike: from a
    /// converter that holds nothing of the module written before it (<see cref="ConversionContext.Reset"/>),
    /// with this module's model and class in force. The two are set after the reset, whatever it keeps
    /// of them: a module's model is its own file's, never the one the module before it left. Its
    /// diagnostics start at zero too, since the compiler drains them for this module's file alone.
    /// <para>
    /// A class's module cleared the names it used and its diagnostics, and nothing else, so it numbered
    /// its temporaries after the module before it (the runtime's <c>SheetController</c> twin began at
    /// <c>$n88</c>), an edit to one class renumbered every twin written after it, and the node cache kept
    /// every earlier module's trees alive (#1138).
    /// </para>
    /// </summary>
    private void BeginModule(SemanticModel? semanticModel, string className)
    {
        _converter.Reset();
        _converter.EmitTypeAnnotations(TypeAnnotations);
        _converter.EmitDesignOrigins(DesignMode);
        _semanticModel = semanticModel;
        _converter.SetSemanticModel(semanticModel);
        _converter.SetCurrentClass(className);
        LastManifest = null;
        _hydrationReferences.Clear();
        _hydrationRuntimeReferences.Clear();
        _annotationReferences.Clear();
        _madeAgain.Clear();
    }

    /// <summary>
    /// Generate TypeScript code for a component
    /// </summary>
    public string Emit(ComponentDefinition component, SemanticModel? semanticModel = null)
    {
        BeginModule(semanticModel, component.Name);
        _builder = new TypeScriptCodeBuilder { TypeAnnotations = TypeAnnotations, Layout = _converter.Layout };
        component.UsedHelpers.Clear();
        if (component.ClassSyntax is { } componentClass)
        {
            TwinOwnMembers.RefuseKeptOnTheServer(componentClass, semanticModel, _converter);
            TwinBase.RefuseOneWithNoTwin(componentClass, semanticModel, _converter);
            DefaultText.RefuseANameNotHeld(componentClass, semanticModel, _converter);
        }

        // Note: We'll emit imports AFTER generating component code
        // to ensure UsedHelpers is populated

        // Define component class
        var baseClass = component.BaseClassName ?? (component.IsPrimitive ? "HtmlElement" : (component.IsStateful ? "StatefulComponent" : "StatelessComponent"));
        
        // Strip generics from base class name for JS/TS inheritance
        if (baseClass.Contains('<'))
        {
            baseClass = baseClass.Substring(0, baseClass.IndexOf('<'));
        }
        
        // The base is a write of the type it names, recorded with the rest of the module's (#830).
        if (component.ClassSyntax is { } derived && semanticModel?.GetDeclaredSymbol(derived) is INamedTypeSymbol { BaseType: { } baseType })
            _converter.WrittenTwins.WroteBase(baseType, baseClass);
        // What becomes of the app's own objects here, asked of the values the server carries and of a Server Action's answer.
        HeldObjects? held = null;
        _builder.Class(component.Name, baseClass, c =>
            {
                // WHO THIS IS at the seam with the server: the CLR full name, as a string the compiler
                // wrote. The runtime keys the component's hydration state by it, and the server keys by
                // the same name (ComponentIdentity.Of). It was `constructor.name` — the simple name,
                // shared by every `Row` in every namespace, and alive only while no bundler minified
                // identifiers (#278).
                if (component.TypeIdentity.Length > 0)
                    c.Field("$typeId", null, JsStringLiteral.Quote(component.TypeIdentity), null, isStatic: true);

                // The interfaces a type test can ask of the component, which JavaScript cannot (#1464).
                if (component.ClassSyntax is { } componentClass && ModelFor(componentClass)?.GetDeclaredSymbol(componentClass) is INamedTypeSymbol self
                    && Strategies.InterfaceTests.DeclaredBy(self) is { } interfaces)
                    c.Field("$interfaces", null, JsExprWriter.Write(interfaces), null, isStatic: true);

                // Component-level fields (static data / consts / instance fields), emitted at the top of
                // the class. Skipped for primitives' INSTANCE fields, whose base ctor sets every prop via
                // Object.assign — an uninitialised instance field would clobber that after super(); a static
                // field is class-level and carries its own initializer, so it is always safe.
                // A component's statics initialize as any type's do (TypeInitializer, #417): when one
                // of them can observe another, each starts at its zero and they run in declaration
                // order on first use, a primitive's too.
                // The statics are collected in ONE pass, in declaration order (TypeInitializer.Stores):
                // every field and then every property ran a property's initializer after a field's
                // written below it.
                var orderedStatics = component.ClassSyntax is { } staticsOf
                    && TypeInitializer.Orders(staticsOf, ModelFor);
                _converter.SetCurrentClass(component.Name);
                var initializedStatics = orderedStatics
                    ? TypeInitializer.Collect(component.ClassSyntax!, ModelFor, type => Recorded(DeclarationType(component, type.ValueText()), type),
                        type => ValueTypeDefault(type.ValueText(), type) ?? "null", StaticValue)
                    : [];
                var slots = initializedStatics.Select(member => member.Name).ToHashSet(StringComparer.Ordinal);
                // What the constructor starts itself, in C#'s order (ComponentInitializers, #2772): the class only
                // declares it. A primitive's fields are not written at all (#1541).
                var overABase = component.ClassSyntax is { } based && ComponentInitializers.OverABaseOfItsOwn(based, ModelFor(based));
                var twin = new TwinConstructor(_converter, Lowering, ModelFor, TypeAnnotations, _converter.Layout, DeclaredType);
                // …and hands to the base's, where that one's can read what this type supplies (HandedStarts).
                var written = component.ClassSyntax is { } writtenClass && !component.IsPrimitive
                    ? ModelFor(writtenClass)?.GetDeclaredSymbol(writtenClass) as INamedTypeSymbol
                    : null;
                var hands = overABase && HandedStarts.AreHandedBy(written);
                // Where it has several constructors each one calls its base in a branch of its own, which TypeScript refuses
                // beside a class field with an initializer, so each starts every member itself (#2897).
                var several = component.Constructors.Count > 1;
                var takes = HandedStarts.AreTakenBy(written);
                var started = component.IsPrimitive || component.ClassSyntax is not { } instance ? []
                    : ComponentInitializers.InOrder(component, ModelFor(instance), hands || several)
                        .Select(member => twin.StartOf(member.Slot, member.Declaration,
                            Recorded(DeclarationType(component, member.Type.ValueText()), member.Type), overABase)
                            with { RunsCode = member.RunsCode, WrittenByTheBase = overABase })
                        .ToList();
                if (started.Any(start => JsExprWriter.Write(start.Value).Contains("$eq."))) component.UsedHelpers.Add(Eq.Import);
                var startedSlots = started.Select(start => start.Slot).ToHashSet(StringComparer.Ordinal);
                if (component.ComponentFields.Count > 0)
                {
                    _converter.SetCurrentClass(component.Name);
                    foreach (var field in component.ComponentFields)
                    {
                        if (component.IsPrimitive && !field.IsStatic) continue;
                        // A static that initializes in order is its slot's, and holds no field.
                        if (field.IsStatic && slots.Contains(field.Slot)) continue;
                        var tsType = Recorded(DeclarationType(component, field.Type), field.TypeNode);
                        if (!field.IsStatic && startedSlots.Contains(field.Slot))
                        {
                            // Over a base of its own, for TypeScript alone: a class field is defined once the base
                            // returns, over what a member the base's constructor called had written there.
                            if (overABase) c.Field(field.Slot, tsType, null, field.DefaultValueNode, isDeclare: true);
                            else c.State(field.Slot, tsType, field.DefaultValueNode);
                            continue;
                        }
                        var tsDefault = field.DefaultValueNode is not { Parent: EqualsValueClauseSyntax given } ? null
                            : field.IsStatic && field.TypeNode is { } declared ? StaticValue(given, declared)
                            : Initializer(given.Value, field.Type);
                        // C# value types default without an initializer (`private int _count;` is 0);
                        // an uninitialized TS field is `undefined` and would poison arithmetic (NaN).
                        tsDefault ??= ValueTypeDefault(field.Type, field.TypeNode);
                        if (tsDefault is not null && tsDefault.Contains("$eq."))
                            component.UsedHelpers.Add(Eq.Import);
                        // A struct whose twin cannot build its zero answers `undefined`, which is the
                        // slot left alone, as a property of one is (ImplicitDefault). Written out,
                        // `_width: SizeValue = undefined` is a value tsc refuses for the type it names
                        // (#1142): an instance field is declared definitely assigned instead, and a
                        // static one, which TypeScript does not ask that of, with no initializer.
                        if (tsDefault == "undefined")
                        {
                            if (field.IsStatic) c.Field(field.Slot, tsType, null, field.DefaultValueNode, isStatic: true);
                            else c.State(field.Name.ToCamelCase(), tsType, field.DefaultValueNode);
                            continue;
                        }
                        c.Field(field.Slot, tsType, tsDefault, field.DefaultValueNode, field.IsStatic);
                    }


                }
                // A static event of its own starts at null on this class: left unwritten, a subscription on a class that
                // derives from another landed in the base's event of that name (#2885).
                foreach (var handler in component.ClassSyntax?.TwinMembers().OfType<EventFieldDeclarationSyntax>() ?? [])
                    foreach (var store in TypeInitializer.StoresOf(handler, ModelFor))
                        if (!slots.Contains(store.Name))
                            c.Field(store.Name, Recorded(OrNullOf(DeclarationType(component, store.Type.ValueText())), store.Type), "null", handler, isStatic: true);

                // The component's typed boundary: what the server carries to it, read from the
                // hydration manifest the server writes its payload from, so the two halves cannot
                // disagree. Each value is coerced by its C# type: a `long` arriving as the string
                // the wire carries it as becomes the `bigint` the twin declares, where it used to
                // throw "Cannot mix BigInt and other types" on its first arithmetic, in the browser
                // only, after hydration.
                if (!component.IsPrimitive
                    && component.ClassSyntax is { } declaration
                    && ModelFor(declaration) is { } classModel
                    && classModel.GetDeclaredSymbol(declaration) is INamedTypeSymbol componentSymbol)
                {
                    LastManifest = HydrationManifest.Of(componentSymbol, classModel.Compilation, AppServices.IsPage(componentSymbol));
                    held = new HeldObjects(componentSymbol, classModel.Compilation,
                        (at, severity, message) => _converter.Report(at, severity, "EQ2021", message));
                    held.RefuseWhatIsLeftOut();
                    EmitHydrationMap(c, component, LastManifest.Carried, held);
                    if (LastManifest.Carried.Count > 0)
                    {
                        var heldIn = LastManifest.Carried.Select(value => value.Key).Concat(LastManifest.Handed).ToHashSet(StringComparer.Ordinal);
                        EmitHandedMembers(c, HandedMembers.Of(componentSymbol, parameter => heldIn.Contains(parameter.HeldSlot()),
                            new BuildSource(classModel.Compilation)));
                    }
                }

                // Computed/get-set/static properties, the statics that initialize in order, the operators and
                // the indexers are members of the twin on EVERY path (#1513): written only for a concrete
                // component, an abstract base's indexer and statics and a primitive's indexer and bodied
                // properties reached no twin. Auto-props flow through the base Object.assign(props).
                EmitComponentProperties(component, c, slots);
                if (orderedStatics)
                {
                    component.UsedHelpers.Add(Eq.Import);
                    foreach (var member in TypeInitializer.Members(component.ClassSyntax!, component.Name, initializedStatics,
                                 _converter, Lowering, TypeAnnotations, _converter.Layout))
                        c.Member(member, member.Origin?.Member);
                }
                if (component.ClassSyntax is { } indexed)
                {
                    _converter.SetCurrentClass(component.Name);
                    foreach (var indexer in indexed.TwinMembers().OfType<IndexerDeclarationSyntax>())
                        EmitIndexer(indexer, c);
                    EmitOperators(indexed, c);
                }

                EmitPageConstruction(component, c);

                if (component.IsPrimitive)
                {
                    // Remove field declarations for primitives.
                    // The base HtmlElement constructor calls Object.assign(this, props), 
                    // which sets these properties. If we declare fields here without initializers,
                    // they will be initialized to undefined AFTER super(), overwriting the values.

                    // Emit constructor for primitive
                    // ALWAYS accept props and pass to super, even if C# constructor has no params
                    // This is critical for Object.assign pattern in Component base class
                    
                    var (ctor, named) = ConstructorsOf(component);
                    var hasExplicitParams = ctor?.Parameters.Count > 0;
                    _converter.SetCurrentClass(component.Name);

                    // The C# constructor's parameters, each with its default (ConstructorParameter), or the
                    // generic props a parameterless one takes, applied after its body. An interface among
                    // them stays a parameter: a construction site passes it as written (#1837). The props are
                    // named as the component branch names its config (ConfigParameter): `props`, unless the
                    // body binds that name, which beside the parameter would not parse.
                    var props = ConfigParameter([], (SyntaxNode?)ctor?.BodyNode ?? ctor?.ExpressionBodyNode);
                    var jsParams = hasExplicitParams
                        ? string.Join(", ", ctor!.Parameters.Select(parameter => ConstructorParameter(parameter, ctor.IsPrimaryConstructor)))
                        : OptionalParam(props, "any");

                    // What the constructor that chains no further runs first. Each parameter of a primary one is stored as
                    // a component's is (ParameterStores).
                    var defaults = new List<JsStatement>();
                    // Apply defaults for properties not provided in props (only if still undefined)
                    // A STATIC property's is on the class (StaticInitial): written here, it became
                    // an own property of each instance that nothing reads.
                    foreach (var prop in component.Properties.Where(p => p.IsPublic && !p.IsStatic))
                    {
                        // Read ONCE into a local: it is a mutable property, so nothing says it is
                        // still non-null at a second read a line later.
                        if (prop.DefaultValueNode is not { } declaredDefault) continue;
                        var camelName = prop.Name.ToCamelCase();
                        var tsDefault = _converter.InConstructor(ConstructorPhase.OnTheInstance, () => Initializer(declaredDefault, prop.Type));
                        // The default rides into the CONSTRUCTOR as text, past the converter's
                        // helper tracking — `$eq.num.long(0)` in a module that never imported $eq
                        // was "ReferenceError: $eq is not defined" at `new`, containing the
                        // component on a page the server had rendered perfectly.
                        if (tsDefault.Contains("$eq.")) component.UsedHelpers.Add(Eq.Import);
                        defaults.Add(DefaultIfUndefined(camelName, tsDefault));
                    }
                    var bodyLine = 1;
                    // The C# constructor's body, a block's or an arrow's (ConstructorBody).
                    List<JsStatement> Runs(MethodDefinition? constructor)
                    {
                        var statements = BeforeTheBody(component, constructor, twin, reached =>
                            [.. ComponentSuper(reached, component), .. ParameterStores(component, reached), .. defaults]).ToList();
                        bodyLine = statements.Count + 1;
                        statements.AddRange(ConstructorBody(constructor, twin));
                        return statements;
                    }

                    var runs = Runs(ctor);
                    // …and the props a parameterless one takes LAST, where C# runs an object initializer, as the
                    // component branch applies its config: handed to super() first, a body that sets a member
                    // overwrote what the props carried, once the body ran at all (#1837).
                    if (!hasExplicitParams)
                        runs.Add(JsStatement.Raw($"if ({props} && typeof {props} === 'object') Object.assign(this, {props});"));
                    if (named.Count == 0)
                        c.Member(JsClassMember.Constructor(jsParams, JsStatement.Block(runs)),
                            bodySource: (SyntaxNode?)ctor?.BodyNode ?? ctor?.ExpressionBodyNode, bodyLine: bodyLine);
                    else
                        c.Member(ComponentConstructors.Choosing(
                        [
                            .. named.Select(way => new ComponentConstructors.Way(way.Name, Taken(way.Constructor), Runs(way.Constructor))),
                            new ComponentConstructors.Way(null, hasExplicitParams ? Taken(ctor) : [(props, null)], runs),
                        ], TypeAnnotations));

                    // Emit Render method for primitive - ONLY if defined or it's the base primitive
                    if (component.BuildMethodNode != null && component.BuildMethodNode.Body != null)
                    {
                        // Each statement declares what its expressions declare, with C#'s scope
                        // (ExpressionVariableScanner). This path once kept a copy of its own that
                        // declared every `out var` by its source text (`let @class;`, a SyntaxError)
                        // and no deconstruction element at all.
                        _converter.SetCurrentClass(component.Name);
                        c.Member(JsClassMember.Method("", "render", "", "", "", JsStatement.Block([Contents(component.BuildMethodNode.Body)])),
                            bodySource: component.BuildMethodNode.Body);
                    }
                    else if (component.BaseClassName == "HtmlElement" || component.BaseClassName == null)
                    {
                        // Fallback for base primitives that MUST have a render
                        c.Member(JsClassMember.Method("", "render", "", "", "", JsStatement.Block(new[]
                        {
                            JsStatement.Raw("return { tag: 'div', attributes: {}, events: {}, children: [] };"),
                        })));
                    }

                    // Emit helper methods
                    foreach (var method in component.Methods)
                    {
                        // By IDENTITY, not by name: a private static helper called Render is a
                        // helper, and skipping it by name dropped it from the output entirely.
                        if (method.SyntaxNode is not null
                            && ReferenceEquals(method.SyntaxNode, component.BuildMethodNode)) continue;
                        EmitMethod(method, c, component, component.Name);
                    }
                }
                // A concrete component, OR an abstract base that still defines a concrete Build or
                // MEMBERS for its subclasses to inherit. Only a pure-abstract class with neither
                // emits nothing here.
                //
                // The member counts are the half the condition was missing while the comment above
                // it already claimed them. An app-owned base is normally written exactly this way —
                // `abstract class CardBase : StatelessComponent` holding what a family of screens
                // shares and no Build — and everything it held was dropped, so a subclass that
                // called one built clean and died at first render on `this.frame is not a
                // function`. That is #268's failure reached one level up: the child keeps its
                // members now, and the base it calls into has to keep its own.
                //
                // ALL THREE COLLECTIONS, each measured on an abstract base carrying only that one
                // kind: a METHOD and a CONSTRUCTOR were dropped whole, and so was a PROPERTY —
                // which costs more than it looks, since an auto-property's default is applied in
                // the constructor, so a child that supplies no value silently got `undefined`
                // instead of the declared default. FIELDS are not in the list because they are not
                // lost: they come from the branch above and survived even before this.
                //
                // And one with nothing of its own, over a base whose twin takes arguments: it hands that base what C# does.
                else if (!component.IsAbstract || component.BuildMethodNode != null
                    || component.Methods.Count > 0 || component.Properties.Count > 0
                    || component.Constructors.Count > 0 || started.Count > 0 || HasToCallItsBase(component))
                {
                    // Constructor: assign positional params, apply auto-property defaults (only when a prop
                    // wasn't supplied — the base ctor's Object.assign runs first), then run the C# ctor body.
                    var (ctorDef, named) = ConstructorsOf(component);
                    var ctorParams = ctorDef?.Parameters ?? new System.Collections.Generic.List<ParameterDefinition>();
                    // Auto-properties that must hold a value even when the caller supplies none: an explicit
                    // C# initializer, or the implicit default of a value type, which the server-side C#
                    // has and `undefined` does not — see ImplicitDefault.
                    var autoDefaults = component.Properties
                        // An abstract one keeps nothing, and is what the derived type supplies: started here, its zero
                        // went through the derived setter, or threw where the derived type computes it (#2772).
                        .Where(p => !p.IsStatic && IsAutoProperty(p) && !(p.Node is { } kept && PropertyStore.KeepsAStore(kept))
                                    && p.Node?.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.AbstractKeyword) != true
                                    && !startedSlots.Contains(p.Name.ToCamelCase())
                                    && (p.DefaultValueNode != null || ImplicitDefault(p) != null))
                        .ToList();
                    // The stores the properties keep (PropertyStore), one that guards its own with `field` and one a
                    // derived type can override, each started as C# starts it (GuardedStoreStart): declared alone, a
                    // store read undefined until a configuration or a hydration wrote it, and `"" + Level` rendered the
                    // word (#1183).
                    var guardedStores = component.Properties
                        .Where(p => !p.IsStatic && p.Node is { } declared && PropertyStore.KeepsAStore(declared))
                        .Select(p => (Slot: Strategies.Expressions.FieldExpressionStrategy.BackingSlot(p.Node!), Property: p))
                        .Where(store => !startedSlots.Contains(store.Slot))
                        .Select(store => (store.Slot, store.Property, Value: GuardedStoreStart(store.Property)))
                        .Where(store => store.Value is not null)
                        .ToList();
                    // EITHER form of body counts: a block, or the arrow a one-line constructor is
                    // written with. Only the block was read, so `public Chart(x) => _x = x;` emitted a
                    // constructor that assigned nothing and left the field undefined.
                    var hasCtorBody = ctorDef?.BodyNode != null || ctorDef?.ExpressionBodyNode != null;
                    // A type with a static constructor runs it before its first instance, so the twin has
                    // a constructor to start it in (TypeInitializer.StartedIn) whether or not C# wrote one:
                    // without, `new Dial()` ran the static constructor never.
                    var startsOnConstruction = orderedStatics && TypeInitializer.HasStaticConstructor(component.ClassSyntax!);
                    // One that can be constructed has a constructor whatever it declares, since its caller can assign it a
                    // key, a bookmark or a field, and this is what assigns them last: left to JavaScript's own, the
                    // runtime's root assigned them first, and every class below it then started its fields over them (#3275).
                    if (!component.IsAbstract
                        || ctorParams.Count > 0 || autoDefaults.Count > 0 || guardedStores.Count > 0 || started.Count > 0
                        || hasCtorBody || startsOnConstruction || takes || ctorDef?.IsPrimaryConstructor == true
                        || HasToCallItsBase(component))
                    {
                        // C# optional parameters keep their defaults as JS default parameters
                        // (`variant: any = 'primary'`) — without them `new Button("x")` would run the
                        // body with `undefined` where C# guarantees `Variant.Primary`.
                        // Each parameter is bound under the name the constructor BODY reads it by, the one
                        // IdentifierStrategy gives a parameter: as written, made a legal JS identifier.
                        // Camel-cased here and read as written there, `string Label` was
                        // `constructor(label…)` beside a body reading `Label` (a ReferenceError at `new`),
                        // and `@default` bound `default`, a module that did not parse.
                        // Through the signature writers, which leave the annotation out in plain JavaScript:
                        // spelled here by hand, `tag?: any` and `size: any = 2` reached the `.js` and bun
                        // refused the module (#1574).
                        var primary = ctorDef?.IsPrimaryConstructor == true;
                        // A service's default is not written: C#'s caller writes it, and undefined asks the container.
                        var paramList = string.Join(", ", ctorParams.Select(parameter => parameter.IsService
                            ? OptionalParam(ParameterName(parameter, primary), "any")
                            : ConstructorParameter(parameter, primary)));
                        var bodyLine = 1;

                        // Everything a constructor runs, and the name of the config object it takes last.
                        (string Config, List<JsStatement> Statements) Runs(MethodDefinition? constructor)
                        {
                            var written = constructor?.IsPrimaryConstructor == true;
                            var parameters = constructor?.Parameters ?? [];
                            // The trailing config object is `props`, unless the C# constructor already binds
                            // that name: then `constructor(props, props)`, or a body's `let props` beside the
                            // parameter, did not parse. A `$` in front is a name no C# binding and no renamed
                            // local function can take.
                            var config = ConfigParameter(parameters.Select(p => ParameterName(p, written)),
                                (SyntaxNode?)constructor?.BodyNode ?? constructor?.ExpressionBodyNode);
                            // A SERVICE stands in its C# place too, and is asked of the container where nobody
                            // passes it (AskedWhereNotPassed), exactly as ActivatorUtilities fills it natively.
                            // One a constructor this one chains to takes is what the chain hands it. FIRST, so the C#
                            // constructor body below can use them, which is the whole point of taking a dependency
                            // through a constructor. An explicit ctor's body does its own wiring (`_clock = clock`), so the
                            // parameter is what it reads. BEFORE the base's constructor, which asking reads no `this` for,
                            // since a base clause may read it (`: base(clock.Now)`, or a primary constructor's
                            // `: Sized(clock.Now)`, #2246). A primary constructor's is held in `this` once the base has run
                            // (Rooted).
                            var statements = parameters.Where(p => p.IsService).Select(service => AskedWhereNotPassed(service, component, written)).ToList();
                            statements.AddRange(BeforeTheBody(component, constructor, twin, Rooted));
                            bodyLine = statements.Count + 1;
                            statements.AddRange(ConstructorBody(constructor, twin));
                            // The config object carries what a C# OBJECT INITIALIZER assigned, and in C# that runs AFTER the
                            // constructor, so it is applied last. Handing it to super() first put it there first, so every
                            // positional parameter's own default overwrote it: `new Button(label, ...) { OnPressed = f }`
                            // emitted `onPressed = null` over the handler and the button did nothing at all.
                            statements.Add(JsStatement.Raw($"if ({config} && typeof {config} === 'object') Object.assign(this, {config});"));
                            return (config, statements);
                        }

                        ComponentConstructors.Way WayOf(MethodDefinition? constructor, JsExpr? name)
                        {
                            var (config, statements) = Runs(constructor);
                            return new(name, [.. Taken(constructor), (config, null)], statements);
                        }

                        if (named.Count == 0)
                        {
                            var (config, statements) = Runs(ctorDef);
                            var signature = paramList.Length > 0
                                ? $"{paramList}, {OptionalParam(config, "any")}"
                                : OptionalParam(config, "any");
                            c.Member(JsClassMember.Constructor(signature, JsStatement.Block(statements)),
                                bodySource: (SyntaxNode?)ctorDef?.BodyNode ?? ctorDef?.ExpressionBodyNode, bodyLine: bodyLine);
                        }
                        else
                            c.Member(ComponentConstructors.Choosing(
                                [.. named.Select(way => WayOf(way.Constructor, way.Name)), WayOf(ctorDef, null)], TypeAnnotations));

                        // What the constructor that chains no further runs before its body: the initializers, its base's
                        // constructor and what the instance holds of its parameters.
                        IReadOnlyList<JsStatement> Rooted(MethodDefinition? root)
                        {
                            var rooted = new List<JsStatement>();
                            // C# runs the initializers before the base's constructor and the arguments it is handed.
                            if (overABase) rooted.AddRange(twin.EvaluatedBeforeTheBase(started));
                            var baseCall = ComponentSuper(root, component);
                            // A PRIMARY constructor's dependency is an implicit field, which members reference as
                            // `this.clock`: left in the parameter alone, the field was undefined and the
                            // dependency unreachable from Build.
                            var held = (root is { IsPrimaryConstructor: true } ? root.Parameters : [])
                                .Where(service => service.IsService && IsHeld(component, service))
                                .Select(service => Assign(JsExpr.ThisMember(service.Node is { } declared ? declared.HeldSlot(ModelFor(declared)) : service.Name.ToCamelCase()),
                                    JsExpr.Identifier(ParameterName(service, primary: true))));
                            List<JsStatement> first = [.. held, .. ParameterStores(component, root)];
                            if (hands)
                                rooted.AddRange(twin.Handing(component.Name, first, started, baseCall));
                            else
                            {
                                rooted.AddRange(baseCall);
                                rooted.AddRange(first);
                                rooted.AddRange(twin.Started(started, overABase));
                            }
                            _converter.SetCurrentClass(component.Name);
                            foreach (var p in autoDefaults)
                            {
                                var cn = p.Name.ToCamelCase();
                                var def = p.DefaultValueNode != null
                                    ? Initializer(p.DefaultValueNode, p.Type)
                                    : ImplicitDefault(p)!;
                                rooted.Add(DefaultIfUndefined(cn, def));
                            }
                            // Written to the store itself, never through the setter: C# initializes the
                            // backing field, so `{ set => field = value + 1; } = 5` holds 5. An auto-property's may
                            // hold its parameter already (ParameterStores), and an override's what the base's
                            // constructor wrote to the property, which C# writes after this.
                            foreach (var (slot, property, value) in guardedStores)
                                rooted.Add(PropertyStore.IsAuto(property.Node!) || PropertyStore.KeepsAnOverridesStore(property.Node!)
                                    ? DefaultIfUndefined(slot, value!)
                                    : Assign(JsExpr.ThisMember(slot), JsExpr.Opaque(value!)));
                            if (takes) rooted.Add(twin.Taking(component.Name));
                            return rooted;
                        }
                    }

                    // Build method — underscore the param when the body never uses it
                    // (noUnusedParameters-clean output; the override contract ignores names).
                    // An EXPRESSION-bodied Build has no `Body`, so this read `null?.Contains(...)`,
                    // answered `context`, and emitted a parameter the body never uses — which the
                    // emitted module's own type check rejects. Ask whichever half the method has.
                    // The parameter is named as C# named it, the name its body reads it by: `context`
                    // hard-coded left a `Build(ComponentContext ctx)` reading a `ctx` nothing declared.
                    // It takes the underscore only where the body never reads it (ReadsParameter).
                    var buildParameterSyntax = component.BuildMethodNode?.ParameterList.Parameters.FirstOrDefault();
                    var buildParamName = component.BuildMethodNode is not { } buildNode || buildParameterSyntax is null
                        ? "context"
                        : ReadsParameter(buildNode, buildParameterSyntax)
                            ? buildParameterSyntax.Identifier.ValueText.ToJsIdentifier()
                            : "_" + buildParameterSyntax.Identifier.ValueText.ToJsIdentifier();
                    // The body converts straight to IR: a block as itself, an expression-bodied Build
                    // (`IComponent Build(ctx) => new Box {…};`) as a return, and nothing as the fallback.
                    _converter.SetCurrentClass(component.Name);
                    // NOTHING AT ALL when the base supplies it. The fallback below is the honest
                    // stub over an abstract framework base, where no build exists to inherit; over
                    // an app-owned base it would OVERRIDE a working one with a throw.
                    // Nor in an ABSTRACT component that declares none, or declares it abstract again: its Build stays
                    // abstract, as the framework base declares it, for the subclass to implement, where the stub over it
                    // was a build that threw (#2246).
                    if (!component.BuildComesFromTheBase && !(component.IsAbstract
                        && (component.BuildMethodNode is null || component.BuildMethodNode.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.AbstractKeyword))))
                    {
                        var (buildBody, buildSource) = BuildBody(component.BuildMethodNode,
                            JsStatement.Raw("throw new Error('Build method not implemented');"));
                        c.Member(JsClassMember.Method("", "build", "", Lowering.Param(buildParamName, "BuildContext"), "", buildBody),
                            bodySource: buildSource);
                    }

                    // Emit helper methods
                    foreach (var method in component.Methods)
                    {
                        // By IDENTITY, not by name: a private static helper called Render is a
                        // helper, and skipping it by name dropped it from the output entirely.
                        if (method.SyntaxNode is not null
                            && ReferenceEquals(method.SyntaxNode, component.BuildMethodNode)) continue;
                        EmitMethod(method, c, component, component.Name);
                    }
                }
                // Abstract classes: no build method emitted

                // An event declared with accessors, as a class's is (#1445), on every branch above: a
                // primitive's, and an abstract base's that holds nothing else for the branch to count.
                if (component.ClassSyntax is { } withEvents)
                {
                    _converter.SetCurrentClass(component.Name);
                    foreach (var e in withEvents.TwinMembers().OfType<EventDeclarationSyntax>())
                        foreach (var member in Lowering.EventAccessors(e, DeclaredType, asStatic: false))
                            c.Member(member, member.Origin?.Member);
                }

                // Server Actions
                foreach (var action in component.ServerActions)
                {
                    ClassBuilder = c;
                    // Each parameter under a legal JS name, the same one the invocation passes on:
                    // `Run(int @class)` wrote `run(class)` and `[class]`, a module that did not parse. With its C#
                    // default, which a call that leaves it out is sent with: written without one, `Find("tea")` over
                    // `int page = 1` posted null for the page, and the server refused it.
                    var paramsList = string.Join(", ", action.Parameters.Select(p => Lowering.ParamWithDefault(p.Name.ToJsIdentifier(), Annotate(p.Type),
                        p.DefaultValueNode is { } value ? _converter.ConvertExpression(value, p.Type) : null,
                        p.Node is { } written && Strategies.BoundArguments.IsRest(written, _converter.Compilation))));
                    // The stub annotates each parameter with its type's name, so one the build writes no
                    // module for names a twin nothing declares, where the module writes it (#823).
                    foreach (var parameter in action.SyntaxNode?.ParameterList.Parameters ?? default)
                        if (parameter.Type is { } typed) _converter.RefuseKeptOutIn(BindType(typed), typed);
                    // A cancellation token is the request's, which the server hands the action itself: the caller's
                    // stays in the browser, where cancelling it ends the request (#3013).
                    var tokens = action.Parameters.ToLookup(IsCancellationToken, p => p.Name.ToJsIdentifier());
                    var argsList = string.Join(", ", tokens[false]);
                    var returnType = Annotate(action.ReturnType);

                    // The action's RESULT crosses the typed boundary too: a Task<decimal> arrives
                    // as a string, a Task<List<Todo>> as plain objects — hydrated ONCE here, by
                    // the spec of the C# return type, so the caller computes with runtime types.
                    // An action that states how long the browser waits for it hands the runtime its
                    // own timeout; one that states none keeps the runtime's default, and its old shape.
                    var stated = new List<string>();
                    if (action.TimeoutSeconds is > 0 and var seconds) stated.Add($"timeoutMs: {seconds * 1000}");
                    if (tokens.Contains(true)) stated.Add($"cancellationTokens: [{string.Join(", ", tokens[true])}]");
                    var options = stated.Count > 0 ? $", {{ {string.Join(", ", stated)} }}" : "";
                    var invoke = $"getServerActionsClient().invoke({JsStringLiteral.Quote(action.ActionId)}, [{argsList}]{options})";
                    var result = ActionValueType(action.SyntaxNode);
                    if (action.SyntaxNode is { } declaredAction) held?.RefuseWhatIsLost(declaredAction, result);
                    var resultSpec = held is null
                        ? HydrationSpec.Of(result, _hydrationReferences, _hydrationRuntimeReferences, _converter.WrittenTwins.Wrote, _converter.PairParts)
                        : SpecOf(result, held, isHeld: false, action.SyntaxNode?.ReturnType);
                    if (resultSpec is not null) component.UsedHelpers.Add(Eq.Import);

                    c.Member(JsClassMember.Method("async ", action.MethodName.ToCamelCase(), "", paramsList, "", JsStatement.Block(new[]
                    {
                        JsStatement.Raw(resultSpec is null
                            ? $"return await {invoke}"
                            : $"return {Eq.Hydrate}(await {invoke}, {resultSpec})"),
                    })), action.SyntaxNode);
                }

                _converter.SetCurrentClass(component.Name);
                EmitInheritedDefaults(component.ClassSyntax, c);

                // A static constructor runs before the first instance and the first use of any
                // static member, a method included, and not only before the first read of a static.
                if (orderedStatics && TypeInitializer.HasStaticConstructor(component.ClassSyntax!))
                    c.Rewrite(member => TypeInitializer.StartedIn(member, component.Name, slots));
                if (component.ClassSyntax is { } derived)
                    foreach (var member in StaticsAClassHides.HandedOn(derived, ModelFor(derived), TypeAnnotations)) c.Member(member);
            }, component.ClassSyntax?.TwinTypeParameters(ConstraintType) ?? component.TypeParameters,
            // An abstract component is an abstract class, as in C# (#2246): written as a concrete one, a member it
            // declares abstract was refused (TS1244), and a subclass's `build` met the stub in its place (TS2416).
            isAbstract: component.IsAbstract);

        // Generate component code without imports
        var componentCode = _builder.ToString();

        // A NESTED class (a section's private `Copy`) is a module of its own, named by its owner
        // (`Section$Copy`, #584): it was written into this module unexported, where a reference from
        // anywhere else named a class nothing wrote.

        // What the server sends is made again on a class no code names, asked where none of the code above did.
        foreach (var (type, at) in _madeAgain) _converter.RefuseOneMadeAgain(type, at);

        // The helpers the converter collected, transferred once ALL code is generated.
        foreach (var helper in _converter.UsedHelpers)
        {
            component.UsedHelpers.Add(helper);
        }

        // Generate imports based on populated UsedHelpers. The emitted body is the authority on what is
        // actually referenced, so it is passed in to drop imports the scan over-collected.
        var imports = Imports(component, componentCode);

        // The builder recorded its mappings against its own text, and the module puts the imports above
        // it: every segment moves down by what stands above it, or a frame read through the map lands
        // that many lines too early (#293).
        var module = Answering(new JsModule(imports, componentCode), component.Name, component.ClassSyntax);
        _builder.ShiftMappings(JsModuleWriter.BodyLine(module));
        return JsModuleWriter.Write(module);
    }
    
    /// <summary>Every identifier the emitted body mentions — the authority on which imports are live.</summary>
    private static HashSet<string> ReferencedIdentifiers(string emittedBody) =>
        // Outside string literals: the catalogue id in `$eq.str('Strings', 'Hero.Title')` is text, and was
        // read as a reference to a type of that name, which the module then imported (#824).
        System.Text.RegularExpressions.Regex
            .Matches(WithoutStrings(emittedBody), @"[A-Za-z_$][A-Za-z0-9_$]*")
            .Select(m => m.Value)
            .ToHashSet();

    /// <param name="component">The component whose module is being written.</param>
    /// <param name="emittedBody">The already-emitted class body. The type scan is deliberately permissive
    /// (it walks the build tree, member bodies, field initializers and declared property types, plus the
    /// resolver's transitive closure) so nothing needed is ever missed; filtering the result against what
    /// the body actually mentions removes the over-collection instead of narrowing the scan and risking a
    /// missing import — an unused import is only a warning, a missing one is a runtime "X is not defined".</param>
    /// <summary>What the module imports, as records — the runtime's names first, then one sibling
    /// module per user type the body references. A decision that comes out as data, not as lines.</summary>
    private IReadOnlyList<JsImport> Imports(ComponentDefinition component, string emittedBody)
    {
        var referenced = ReferencedIdentifiers(emittedBody);
        // A type this module DECLARES is not a type this module imports. The nested `Copy` classes
        // are emitted inline above the component, and the type scan cannot tell that from a type
        // living in its own module, so it asked for `import { Copy } from "./Copy"` — a module
        // nobody writes. The bundler inlines the local class and hides it; anything that does not
        // bundle (tsc, a plain browser module) fails to resolve and takes the page with it.
        var declaredHere = System.Text.RegularExpressions.Regex
            .Matches(emittedBody, @"(?:^|\n)\s*(?:export\s+)?(?:abstract\s+)?class\s+([A-Za-z_$][A-Za-z0-9_$]*)")
            .Select(match => match.Groups[1].Value)
            .ToHashSet();
        // Core runtime imports
        var coreImports = new HashSet<string> { "Component", "BuildContext", "HtmlElement" };

        if (component.IsStateful)
        {
            coreImports.Add("StatefulComponent");
        }
        else if (!component.IsPrimitive)
        {
            coreImports.Add("StatelessComponent");
        }

        if (component.ServerActions.Count > 0)
        {
            coreImports.Add("getServerActionsClient");
        }

        // Component imports: scan the Build method's syntax for the types it uses
        var componentTypes = new HashSet<string>();

        if (component.BuildMethodNode != null)
        {
             var localNames = new HashSet<string>(component.Properties.Select(p => p.Name));
             foreach (var m in component.Methods) localNames.Add(m.Name);
             localNames.Add(component.Name);

             var proceduralTypes = CollectComponentTypesFromNode(component.BuildMethodNode, asComponent: true, localNames);
             foreach (var t in proceduralTypes) componentTypes.Add(t);
        }

        // Scan field initializers too — a type referenced ONLY in a static/instance field
        // initializer (e.g. `static People = new() { new Person(...) }`) still needs its import, or the
        // emitted static initializer throws "Person is not defined" at module load. A data class of
        // nested records parses into these fields, and its initializer is exactly where the nested
        // type is the ONLY mention (the catalogue shape every content file takes).
        foreach (var field in component.ComponentFields)
        {
            if (field.DefaultValueNode == null) continue;
            foreach (var t in CollectComponentTypesFromNode(field.DefaultValueNode, asComponent: true, new HashSet<string> { component.Name }))
            {
                componentTypes.Add(t);
            }
        }

        // The defaults the class takes from its interfaces (#414) are written into its body, and
        // name types no syntax of the class does.
        foreach (var inherited in InheritedDeclarations(component.ClassSyntax))
        {
            if (ModelFor(inherited) is { } inheritedModel)
                Services.RuntimeProvidedTypeScanner.Collect(inherited, inheritedModel, asComponent: true,
                    component.RuntimeProvidedTypes, new HashSet<string>());
            foreach (var t in CollectComponentTypesFromNode(inherited, asComponent: true, new HashSet<string> { component.Name }))
                componentTypes.Add(t);
        }

        // Types a HYDRATION SPEC names — see _hydrationReferences: emitted into the body, present
        // in no syntax the walks above cover.
        foreach (var t in _hydrationReferences) componentTypes.Add(t);
        // ...and the vocabulary twins a spec names, which only the runtime exports: classified as
        // runtime-provided, so the router sends them to @equantic/runtime instead of a ./Rect.
        foreach (var t in _hydrationRuntimeReferences)
        {
            componentTypes.Add(t);
            component.RuntimeProvidedTypes.Add(t);
        }
        foreach (var t in _annotationReferences) componentTypes.Add(t);

        // Types the CONVERSION introduced into the output (extension calls reduced to
        // `Class.method(...)`) — invisible to every syntax walk above by construction.
        foreach (var t in _converter.UsedAppTypes) componentTypes.Add(t);
        // Names the conversion introduced that the RUNTIME provides (the factory surface): they
        // join the referenced set AND the runtime-provided classification, so the import router
        // sends them to @equantic/runtime instead of inventing a ./UI module.
        foreach (var t in _converter.UsedRuntimeTypes)
        {
            componentTypes.Add(t);
            component.RuntimeProvidedTypes.Add(t);
        }

        // Scan helper-method and property-accessor BODIES too — a type constructed ONLY inside a helper
        // (e.g. `Money Make() => new Money(..)`) or inside a property body must still be imported, or the
        // emitted body throws "<Type> is not defined". Previously only a property's declared TYPE was added
        // (so a property happening to return its own type imported by luck), never the method/property body.
        var memberLocalNames = new HashSet<string>(component.Properties.Select(p => p.Name)) { component.Name };
        foreach (var m in component.Methods) memberLocalNames.Add(m.Name);
        foreach (var method in component.Methods)
        {
            if (method.SyntaxNode == null) continue;
            foreach (var t in CollectComponentTypesFromNode(method.SyntaxNode, asComponent: true, memberLocalNames))
                componentTypes.Add(t);
        }
        foreach (var prop in component.Properties)
        {
            if (prop.Node == null) continue;
            foreach (var t in CollectComponentTypesFromNode(prop.Node, asComponent: true, memberLocalNames))
                componentTypes.Add(t);
        }

        // A property's declared type, read as every other declaration's is.
        foreach (var prop in component.Properties)
            if (prop.Node is { } declared) CollectDeclaredTypeNames(declared.Type, componentTypes);

        // CRITICAL: Add base class to component types (for inheritance like "Column extends Flex")
        if (!string.IsNullOrEmpty(component.BaseClassName))
        {
            var baseClass = component.BaseClassName;
            // Clean generic types
            if (baseClass.Contains('<'))
            {
                baseClass = baseClass.Substring(0, baseClass.IndexOf('<'));
            }
            componentTypes.Add(baseClass);
        }

        // Runtime-provided types are a SOURCE, not just a filter: a vocabulary type referenced only
        // inside a config-object expression (`width: SizeValue.fill`) is invisible to the syntactic
        // collectors above, but the parser's semantic sweep saw it — without the import the emitted
        // module throws "<Type> is not defined" at load.
        foreach (var runtimeType in component.RuntimeProvidedTypes)
        {
            componentTypes.Add(runtimeType);
        }

        // …and the ones the parser kept OUT of that set. A type POSITION is the eighth way to name
        // a host-only symbol and the only one no expression strategy can reach — the parser's
        // semantic sweep is what sees it, and this is the first place with a diagnostics channel.
        foreach (var (named, at) in component.HostOnlyTypes)
            _converter.Report(at, ConversionSeverity.Error, "EQ2010",
                CodeGen.Extensions.HostOnlySymbolExtensions.Message(named));

        // APP-LEVEL types are a SOURCE for the same reason (the site dogfood found the hole): a
        // static helper reached only through a member access (`Brand.Violet`, `Copy.Title`) never
        // appears where the syntactic collectors look, so the module referenced it without importing
        // it and the browser threw "<Type> is not defined" — with no build error. Only names the
        // per-app scan KNOWS became modules are promoted, so this can never emit a dangling import.
        if (_dependencyResolver != null)
        {
            foreach (var appType in component.AppTypes)
            {
                if (appType == component.Name) continue;
                if (_dependencyResolver.GetRuntimeProvidedTypes().Contains(appType))
                {
                    component.RuntimeProvidedTypes.Add(appType);
                    componentTypes.Add(appType);
                    continue;
                }
                if (IsAppModule(appType)) componentTypes.Add(appType);
            }
        }

        // AUTOMATIC DEPENDENCY RESOLUTION
        // Use dependency resolver to find transitive dependencies (e.g., Row → Flex). Runtime-provided
        // names must NOT seed it: the resolver is name-keyed over the per-app scan, so a vocabulary
        // "Row" would pull the WEB Row's dependency chain (Flex) into a page that never uses it.
        if (_dependencyResolver != null)
        {
            var fallbackRuntime = _dependencyResolver.GetRuntimeProvidedTypes();
            var perAppSeeds = componentTypes
                .Where(t =>
                {
                    var simple = t.Contains('.') ? t[(t.LastIndexOf('.') + 1)..] : t;
                    return !component.RuntimeProvidedTypes.Contains(simple) && !fallbackRuntime.Contains(simple);
                })
                .ToHashSet();
            var dependencies = _dependencyResolver.ResolveDependencies(perAppSeeds);
            foreach (var dep in dependencies)
            {
                componentTypes.Add(dep);
            }
        }

        var userComponents = new List<string>();

        // The user universe, discovered by scanning — components, records, helpers, plain classes
        // (IsAppModule). Consulted twice: by the standalone fallback below, and by the authoritative
        // filter at the end. No fixed lists on either path.
        var knownRuntimeProvided = _dependencyResolver?.GetRuntimeProvidedTypes() ?? (IReadOnlySet<string>)new HashSet<string>();

        foreach (var type in componentTypes)
        {
            var cleanType = type.Trim().Replace("?", "");
            if (cleanType.Contains("<")) cleanType = cleanType.Split('<')[0];
            // Array-typed properties reference the ELEMENT type's module (DialogAction[] → DialogAction).
            while (cleanType.EndsWith("[]")) cleanType = cleanType[..^2].TrimEnd();
            // Extract simple name from fully-qualified names (e.g., "eQuantic.UI.Web.Components.Navigation.Breadcrumb" → "Breadcrumb")
            if (cleanType.Contains('.')) cleanType = cleanType.Substring(cleanType.LastIndexOf('.') + 1);

            if (string.IsNullOrEmpty(cleanType) || cleanType == "string" || cleanType == "number" || cleanType == "boolean" || cleanType == "any")
                continue;

            // C# primitives and .NET-compat types map to JS primitives or the `$eq.*` runtime, so a stray
            // reference (an `int` property type, a `DateTime`/`Math` usage) must not become
            // `import { int } from "./int"`. Unless this module names a type of the app that is called
            // so: then it is the app's own, whatever .NET calls one of its own (#888).
            if (NonImportableTypes.Contains(cleanType) && !NamesAppType(cleanType, component.ClassSyntax))
            {
                // …unless the RUNTIME provides it. The list exists to stop `import { X } from
                // "./X"` for a type no module declares; a compat value type is a different case —
                // no local module, but a real export from @equantic/runtime, and an annotation
                // that names it (`selected: DateOnly | null`) needs the name to resolve. So does a name the
                // CONVERSION wrote and said the runtime provides: `new Regex(…)` names the regex twin (#1131).
                if (IsRuntimeComponent(cleanType) || _converter.UsedRuntimeTypes.Contains(cleanType)) coreImports.Add(cleanType);
                continue;
            }

            // Skip HtmlNode - it's a type-only interface, not a runtime class
            if (cleanType == "HtmlNode")
                continue;

            // Skip runtime utilities - they're added from UsedHelpers below
            if (component.UsedHelpers.Contains(cleanType))
                continue;

            // Enum members lower to string literals — the enum type name never appears in emitted code,
            // so importing it would reference a module that doesn't exist.
            if (component.EnumTypes.Contains(cleanType))
                continue;


            // Never import the component's own name (a runtime-provided LIBRARY component referencing
            // itself would otherwise import the very class it declares).
            if (cleanType == component.Name)
                continue;

            // Exception types lower to `new Error(...)` (ObjectCreationStrategy) — the type name never
            // survives into emitted code, so importing it would reference a module that doesn't exist.
            // An exception class the app declares is a module of its own (#611), and is imported (#888).
            if (cleanType.EndsWith("Exception") && !NamesAppType(cleanType, component.ClassSyntax))
                continue;

            // Types the runtime provides (the shared vocabulary — discovered semantically by the parser,
            // see ComponentDefinition.RuntimeProvidedTypes) import from @equantic/runtime, never ./<Type>.
            if (component.RuntimeProvidedTypes.Contains(cleanType) || knownRuntimeProvided.Contains(cleanType))
            {
                coreImports.Add(cleanType);
                continue;
            }

            if (IsRuntimeComponent(cleanType))
            {
                coreImports.Add(cleanType);
            }
            // No AUTHORITATIVE semantic model ran (standalone CompileSource without the framework
            // references — the playground's mode): the user universe is what the source declares
            // plus what the scan discovered, so a referenced type outside BOTH can only be the
            // runtime vocabulary. Without this, Button/Text/Column become imports of ./Button —
            // modules that exist nowhere.
            else if (!component.ResolvedSemantically
                     && !component.DeclaredInSource.Contains(cleanType)
                     && !IsAppModule(cleanType))
            {
                coreImports.Add(cleanType);
            }
            else
            {
                userComponents.Add(cleanType);
            }
        }

        // Note: .NET-compat helpers (format, round, dec, long, dateTime, timeSpan, stringBuilder,
        // parseEnum) are emitted as `$eq.*` and provided by the global `$eq` namespace, so they are
        // NOT imported here. Only the remaining runtime utilities (e.g. StyleBuilder/ClassBuilder,
        // tracked in UsedHelpers by RuntimeUtilityStrategy) are imported.
        // `$eq` itself is imported wherever the body names it, whoever wrote the name: a strategy that
        // writes a `$eq.*` call without registering the import (a dictionary's ContainsValue handed a
        // generated tuple equality, a hydration map's `byValue`) is otherwise a module that fails to
        // load on "$eq is not defined", which this emitter has met more than once.
        if (referenced.Contains(Eq.Import)) coreImports.Add(Eq.Import);
        foreach (var helper in component.UsedHelpers)
        {
            coreImports.Add(helper);
        }

        // Create a temporary builder for imports only
        var imports = new List<JsImport>();
        imports.AddRange(RuntimeImportsOf(coreImports.Where(referenced.Contains).ToList(),
            component.ClassSyntax ?? (SyntaxNode?)component.SyntaxTree?.GetRoot()));

        // Import user types that we actually emit as their own module: UI components AND data records
        // (each gets a generated .ts file). The set is discovered by scanning the project — no fixed
        // skip-list — so any referenced type that we emit is imported, and anything else is left alone.
        foreach (var userComp in userComponents.OrderBy(x => x))
        {
            if (userComp == component.Name) continue;
            var isEmittedType = IsAppModule(userComp);
            // When a resolver is present it is authoritative: import ONLY types we actually emit
            // (records/components it discovered). This drops references that aren't modules — primitives,
            // static-field names read as ClassName.X, helper-class names, etc. — instead of inventing a
            // bogus `./X`. (Without a resolver we keep the old permissive behavior for isolated snippets.)
            if (_dependencyResolver != null && !isEmittedType)
            {
                if (referenced.Contains(userComp)) ReportIfKeptOut(userComp, component.ClassSyntax);
                continue;
            }
            if (!referenced.Contains(userComp))
                continue;
            // …and never a type this module DECLARES: the nested `Copy` classes are emitted inline
            // above the component, so `from "./Copy"` names a module nobody writes.
            if (declaredHere.Contains(userComp))
                continue;
            imports.Add(new JsImport([userComp], $"./{userComp}"));
        }

        return imports;
    }
    
    /// <summary>The JS literal for C#'s implicit <c>default(T)</c> on a FIELD with no initializer —
    /// numeric and boolean value types only; everything else stays uninitialized (≈ null).</summary>
    /// <summary>
    /// The default of a field declared without an initializer. The spelled name answers the common
    /// primitives; where it cannot — an ENUM (whose default is its zero member, a name string on
    /// this side), a <c>char</c>, or a type reached through an alias (<c>using Amount =
    /// decimal;</c>) — the SYMBOL answers, through the same table the OrDefault family reads. A
    /// field left with no default is <c>undefined</c>, so an enum field rendered as nothing where
    /// .NET renders its zero member.
    /// </summary>
    private string? ValueTypeDefault(string csharpType, TypeSyntax? typeNode)
    {
        // A NULLABLE starts null, whatever it wraps. `int?` and `bool?` began 0 and false here, where
        // C# begins them null, so `_count == null` answered the opposite on the two sides; and a
        // reference annotated `?` was left out altogether, `undefined`, which tsc refuses as never
        // assigned (TS2564) and `=== null` reads as a value.
        if (csharpType.EndsWith('?')) return "null";
        if (ImplicitValueTypeDefault(csharpType) is { } byName) return byName;
        if (typeNode is null || BindType(typeNode) is not { } symbol) return null;
        // Asked AT the declaration, as a class's and a record's fields ask it (DefaultAt): a struct the
        // build writes no twin for has no zero to write, and a component's field of one held undefined
        // where C# holds the zero, with nothing said (#823).
        var bySymbol = _converter.DefaultAt(symbol, typeNode);
        return bySymbol == "null" ? null : bySymbol;
    }

    /// <summary>
    /// The JS literal for an uninitialized VALUE-TYPE property's C# default. A field of a value type
    /// is zero in C# whether or not anyone wrote <c>= 0</c>; on the client it is <c>undefined</c>
    /// unless someone writes it, and the two are not the same value.
    /// <para>
    /// This started at enums, where the divergence is loud: an unset enum is its zero member, lowered
    /// as a string, so a <c>status === 'none'</c> test that is TRUE on the server takes the other
    /// branch after hydration. Numbers were left out because <c>undefined</c> is falsy and reads like
    /// <c>x > 0</c> behave the same — which is true right up to the first ARITHMETIC:
    /// <c>Math.max(w, undefined)</c> is NaN, and a NaN width reaches the stylesheet as
    /// <c>width:NaNpx</c>, a rule the CSS parser drops whole. It showed up on a code block, on a
    /// client-rendered page only, because SSR computes the same property in C# where it is 0.
    /// </para>
    /// <para>
    /// The value is answered by the one table (<see cref="Strategies.DefaultValue"/>), and it
    /// has to be: a `long` defaults to 0n and a `decimal` to a Decimal, and answering plain `0` for
    /// them put a NUMBER in a slot the twin declares `bigint`, so the first arithmetic on it threw
    /// "Cannot mix BigInt and other types" — in the browser only, after hydration, on a page whose
    /// server render was perfect.
    /// </para>
    /// <para>It is decided HERE, where the module's imports are, and through the converter: the
    /// parser used to write it as text, so a struct the zero constructs (<c>new Outer(new Inner(),
    /// 0)</c>) was named in a module that never imported it (found in review, #409).</para>
    /// <para>Null for reference types, where C#'s default and `undefined` really do behave alike.</para>
    /// </summary>
    /// <returns>The JS default, or null where there is none to write (a reference type, a nullable
    /// value type, an enum with no zero member — C#'s default there is null or an unnamed value,
    /// and `undefined` is the honest twin).</returns>
    private string? ImplicitDefault(PropertyDefinition property)
    {
        if (property.Node is not { } node || node.StartValue() is not null || BindType(node.Type) is not { } type) return null;

        // An enum with no zero member: C#'s default is an unnamed value, so leave the slot alone
        // rather than inventing a name for it. DefaultValue answers "0" there, which would be a
        // number in a slot the twin declares as the member-name string.
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType
            && !enumType.IsFlagsEnum()
            && Strategies.Types.EnumShape.KeyOf(enumType, 0) is null)
        {
            return null;
        }

        // A struct whose twin cannot build its zero answers `undefined`, which IS the slot left
        // alone: writing it would only emit `if (this.width === undefined) this.width = undefined`.
        var value = _converter.DefaultAt(type, node.Type);
        return value is "null" or "undefined" ? null : value;
    }

    /// <summary>
    /// What a store a property guards with <c>field</c> starts as, on a component's instance: the
    /// property's initializer, or its type's zero, a reference's null included, which reads as C#'s does
    /// where an undefined one wrote "undefined" into a text. Null for a struct whose twin cannot build its
    /// zero, whose store is left as the undefined it reads as its own default (<see cref="DefaultValue"/>).
    /// </summary>
    private string? GuardedStoreStart(PropertyDefinition property)
    {
        if (property.DefaultValueNode is { } given)
            return Initializer(given, _converter.ConvertExpression(given, property.Type));
        if (property.Node is not { } node) return null;
        return DefaultOf(node.Type) switch
        {
            "undefined" => null,
            // Said to be null where TypeScript reads the store as never null, as a member that starts at
            // null is (TwinConstructor.StartOf).
            "null" => TypeAnnotations ? "null!" : "null",
            var zero => zero,
        };
    }

    private static string? ImplicitValueTypeDefault(string csharpType) => csharpType switch
    {
        "int" or "Int32" or "short" or "Int16" or "byte" or "sbyte" or "uint" or "UInt32"
            or "ushort" or "UInt16" or "float" or "Single" or "double" or "Double" => "0",
        "bool" or "Boolean" => "false",
        "decimal" or "Decimal" => "$eq.num.dec(0)",
        "long" or "Int64" or "ulong" or "UInt64" => "$eq.num.long(0)",
        _ => null,
    };

    private bool IsRuntimeComponent(string typeName)
    {
        // Only core runtime types are exported from @equantic/runtime
        // UI components (Box, Button, Text, etc.) are generated and imported from local files
        return typeName switch
        {
            "HtmlNode" or "HtmlStyle" or "ServiceKey" or "ServiceProvider" => true,
            "Component" or "BuildContext" or "HtmlElement" => true,
            "StatefulComponent" or "StatelessComponent" => true,
            "getServerActionsClient" or "getRootServiceProvider" => true,
            // The .NET-compat VALUE TYPES — see RuntimeValueTypes.
            _ when RuntimeValueTypes.Contains(typeName) => true,
            // StyleBuilder/ClassBuilder are now emitted as `$eq.css.*` (global), not imported.
            _ => false
        };
    }

    private bool UsesFormatting(ComponentDefinition component)
    {
        if (component.SyntaxTree == null) return false;
        
        var root = component.SyntaxTree.GetRoot();
        return root.DescendantNodes()
            .OfType<InterpolatedStringExpressionSyntax>()
            .Any(i => i.Contents.OfType<InterpolationSyntax>()
                .Any(c => c.FormatClause != null || c.AlignmentClause != null));
    }

    /// <summary>
    /// Every class or struct declared in SOURCE that a type names, however deep: the type itself, an
    /// array's element, and each argument of a generic (`Func&lt;Widget, int&gt;` names Widget, and a
    /// scan that kept a generic's last argument missed it, found in review, #418). Only such a type
    /// becomes a module; a BCL or a metadata type (`string` is System.String) has none of its own.
    /// </summary>
    private static IEnumerable<INamedTypeSymbol> SourceTypesIn(ITypeSymbol type)
    {
        switch (type)
        {
            case IArrayTypeSymbol array:
                foreach (var inner in SourceTypesIn(array.ElementType)) yield return inner;
                break;
            case INamedTypeSymbol named:
                if (named.TypeKind is TypeKind.Class or TypeKind.Struct && named.Name.Length > 0
                    && named.Locations.Any(location => location.IsInSource))
                    yield return named;
                if (IsDictionaryName($"{named.Name}<>")) yield break;
                foreach (var argument in named.TypeArguments)
                    foreach (var inner in SourceTypesIn(argument)) yield return inner;
                break;
        }
    }

    /// <param name="node">The declaration, or the member, whose names to read.</param>
    /// <param name="asComponent">Whether it is a component's, whose Server Action bodies stay on the server
    /// with every <c>[ServerOnly]</c> member (<see cref="Parser.ComponentParser.StaysOnTheServer"/>): the
    /// candidates are read from what crosses, so the import net refuses nothing that never crosses (#816).</param>
    /// <param name="localNames">Names declared here, which are no type to import.</param>
    private HashSet<string> CollectComponentTypesFromNode(SyntaxNode? node, bool asComponent, HashSet<string>? localNames = null)
    {
        var types = new HashSet<string>();
        if (node == null) return types;
        var model = ModelFor(node);
        var crossing = node.DescendantNodes(child => !Parser.ComponentParser.StaysOnTheServer(child, asComponent, model)
            && !(child is InvocationExpressionSyntax invocation && invocation.IsNameOf(model))).ToList();
        
        var creations = crossing.OfType<ObjectCreationExpressionSyntax>();
        foreach (var creation in creations)
            if (NamedType(creation.Type) is { } typeName) types.Add(typeName);

        // A PARAMETER's type is written into the signature's annotation, and an app type named only
        // there was annotated without being imported: an inherited default's `Draw(Widget w)` was
        // (found in review, #418), and a class's own method's the same.
        // Asked of the model: an interface, an enum or a type parameter is annotated as something
        // else (`any`, the member string) and has no module, so importing it names a file nobody writes.
        foreach (var parameter in crossing.OfType<ParameterSyntax>())
        {
            if (parameter.Type is not { } declared || ModelFor(declared)?.GetTypeInfo(declared).Type is not { } typed)
                continue;
            foreach (var candidate in SourceTypesIn(typed))
                if (localNames == null || !localNames.Contains(candidate.Name))
                    types.Add(candidate.Name);
        }

        // A TARGET-TYPED `new(...)` states NO name — `ObjectCreationStrategy` recovers it from the
        // model and emits `new CatalogueEntry(...)`, so the import must be recovered the same way
        // (a declared type only covers the OUTERMOST creation; nested ones live inside arguments).
        foreach (var implicitCreation in crossing.OfType<ImplicitObjectCreationExpressionSyntax>())
        {
            var created = ModelFor(implicitCreation)?.GetTypeInfo(implicitCreation).Type;
            if (created is { Name.Length: > 0, TypeKind: not TypeKind.TypeParameter }) types.Add(created.Name);
        }

        // EVERY `Upper.member` access roots an import candidate — method calls AND plain static
        // property/field reads (`EquanticBrand.BtnPrimaryFrom`): a static token class referenced
        // only by properties must still import. Downstream filters drop enums, runtime-provided
        // types and anything the resolver doesn't know.
        foreach (var memberAccess in crossing.OfType<MemberAccessExpressionSyntax>())
        {
            // A name with its type arguments is written by the symbol it binds, which registers its import
            // (TypeReceiver). Its shape is read only where no model binds it: a file compiled alone (#2650).
            // A type parameter, which a static abstract member is reached through, is no type of a module (#2661).
            if (memberAccess.Expression is SimpleNameSyntax receiver
                && ModelFor(receiver)?.GetSymbolInfo(receiver).Symbol is var bound
                && (bound is null || receiver is IdentifierNameSyntax && bound is not ITypeParameterSymbol))
            {
                var name = receiver.Identifier.ValueText;
                if (!string.IsNullOrEmpty(name) && char.IsUpper(name[0])
                    && (localNames == null || !localNames.Contains(name)))
                {
                    types.Add(name);
                }
            }
        }

        // `x is Foo f` lowers to `x instanceof Foo` for component-model classes (PatternConverter) —
        // the pattern's type must import exactly like a constructed type. Non-class pattern types
        // added here are dropped by the downstream filters (enums, exceptions, resolver-unknown).
        foreach (var pattern in crossing.OfType<DeclarationPatternSyntax>())
            if (NamedType(pattern.Type) is { } typeName) types.Add(typeName);

        // DECLARED types carry the only name a TARGET-TYPED `new(...)` ever states
        // (`static readonly MenuPanel Products = new(...)` — the creation itself is nameless), so
        // field/property/local declaration types must import like constructed ones. Tuple and
        // array declarations contribute their ELEMENT type names the same way.
        foreach (var declaration in crossing.OfType<VariableDeclarationSyntax>())
            CollectDeclaredTypeNames(declaration.Type, types);
        foreach (var property in crossing.OfType<PropertyDeclarationSyntax>())
            CollectDeclaredTypeNames(property.Type, types);
        return types;
    }

    /// <summary>
    /// The simple name a type is stated by, without its namespace and its type arguments, or none for a type
    /// parameter: <c>List&lt;T&gt; next</c> made a module import <c>./T</c>, which the runtime's own build refuses,
    /// and a parameter that has the name of a type of the app's brought that type's module in (#2661). Asked of the
    /// model, which binds a type parameter in a file compiled alone too, since its declaration is in the file.
    /// </summary>
    private string? NamedType(TypeSyntax type)
    {
        if (ModelFor(type)?.GetSymbolInfo(type).Symbol is ITypeParameterSymbol) return null;
        return type switch
        {
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax aliased => aliased.Name.Identifier.ValueText,
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            _ => type.ValueText(),
        };
    }

    /// <summary>Simple type names inside a declared type — through arrays, nullable, generics and
    /// tuples (`(string Role, MenuEntry Entry)[]` contributes <c>MenuEntry</c>). Predefined
    /// keywords (string/int/…) and type parameters never surface; downstream filters drop anything unknown.</summary>
    private void CollectDeclaredTypeNames(TypeSyntax type, HashSet<string> types)
    {
        switch (type)
        {
            case ArrayTypeSyntax array: CollectDeclaredTypeNames(array.ElementType, types); break;
            case NullableTypeSyntax nullable: CollectDeclaredTypeNames(nullable.ElementType, types); break;
            case TupleTypeSyntax tuple:
                foreach (var element in tuple.Elements) CollectDeclaredTypeNames(element.Type, types);
                break;
            case GenericNameSyntax generic when !IsDictionaryName($"{generic.Identifier.ValueText}<>"):
                foreach (var argument in generic.TypeArgumentList.Arguments) CollectDeclaredTypeNames(argument, types);
                break;
            case QualifiedNameSyntax qualified: CollectDeclaredTypeNames(qualified.Right, types); break;
            case IdentifierNameSyntax identifier when char.IsUpper(identifier.Identifier.ValueText[0]) && NamedType(identifier) is { } name:
                types.Add(name);
                break;
        }
    }
    
    
    private void EmitStatelessComponent(ComponentDefinition component)
    {
        // No-op: Stateless components are fully handled by Emit()
    }
    
    /// <summary>TS names that always resolve without an import.</summary>
    private static readonly HashSet<string> IntrinsicTsTypes = new()
    {
        "string", "number", "boolean", "any", "unknown", "void", "null", "undefined", "Date",
        "object", "symbol", "bigint", "never",
    };

    /// <summary>Whether a module names <paramref name="ts"/> with no module of the app's behind it: a type
    /// of TypeScript's own, or a .NET-compat value type the runtime exports, which the import scan finds
    /// wherever the emitted text names it.</summary>
    internal static bool NamesWithoutAModule(string ts) =>
        IntrinsicTsTypes.Contains(ts) || RuntimeValueTypes.Contains(ts);

    /// <summary>
    /// The TS type for a TYPE-ONLY property declaration. A declaration must never introduce a name the
    /// emitted module cannot resolve — that would just trade a TS2339 for a TS2304 — so the type is kept
    /// only when this module is known to import it: intrinsics, runtime-provided vocabulary, and types the
    /// resolver actually emits as their own module (property types feed the import scan, see GetImports).
    /// C# enums lower to string literals and have no TS counterpart, so they degrade to <c>string</c>;
    /// anything else unresolvable degrades to <c>any</c>, which still restores checking on the rest.
    /// </summary>
    private string DeclarationType(ComponentDefinition component, string? csharpType)
    {
        var ts = Annotate(csharpType);

        // Structural forms (`X[]`, `(a: X) => void`, `Record<…>`) are only as resolvable as their parts;
        // keep them only when every bare identifier they mention resolves.
        var suffix = "";
        while (ts.EndsWith("[]"))
        {
            ts = ts[..^2];
            suffix += "[]";
        }
        if (ts.Contains('<') || ts.Contains("=>") || ts.Contains('('))
            return IsResolvableTsName(component, ts) ? ts + suffix : "any" + suffix;

        // Enum members lower to string literals — and when the enum belongs to the VOCABULARY, the
        // runtime NAMES that set of literals, which is narrower than `string` and therefore usable
        // where a vocabulary slot expects it. See EnumUnion for why the width matters.
        if (component.EnumTypes.Contains(ts)) return VocabularyEnumUnion(ts) + suffix;

        // A type the component declares inside itself is its twin, named by it (#584): `CodeMetrics`
        // inside CodeBlock is `CodeBlock$CodeMetrics`, and the bare name resolves to nothing.
        var nullable = ts.EndsWith(" | null", StringComparison.Ordinal);
        var bare = nullable ? ts[..^" | null".Length] : ts;
        if (component.ClassSyntax?.Members.OfType<BaseTypeDeclarationSyntax>()
                .FirstOrDefault(nested => nested is not EnumDeclarationSyntax && nested.Identifier.ValueText == bare) is { } declared)
            return (nullable ? OrNull(declared.TwinTypeName()) : declared.TwinTypeName()) + suffix;

        return (IsResolvableTsName(component, ts) ? ts : "any") + suffix;
    }

    /// <summary>Whether <paramref name="ts"/> resolves in the emitted module — see <see cref="DeclarationType"/>.</summary>
    private bool IsResolvableTsName(ComponentDefinition component, string ts)
    {
        if (string.IsNullOrEmpty(ts)) return false;
        if (IntrinsicTsTypes.Contains(ts)) return true;

        // A composite (`(x: Foo) => void`, `Record<string, any>`): every identifier inside must resolve.
        // A parameter's NAME inside a function type is a label and not a type, so a name followed by
        // its colon is left out: `value` in `(value: Point) => string | null` resolved nothing, the
        // whole parameter degraded to `any`, and every lambda passed to it was an implicit any.
        if (ts.Contains('<') || ts.Contains("=>") || ts.Contains('('))
        {
            var names = System.Text.RegularExpressions.Regex
                .Matches(ts, @"\b[A-Za-z_][A-Za-z0-9_]*\b(?!\s*\??:)")
                .Select(m => m.Value)
                .Where(n => n is not ("void" or "Record"));
            return names.All(n => IsResolvableTsName(component, n));
        }

        // Enum members lower to string literals, so the enum NAME has no TS counterpart to import.
        if (component.EnumTypes.Contains(ts)) return false;

        if (component.RuntimeProvidedTypes.Contains(ts) || IsRuntimeComponent(ts)) return true;

        return (_dependencyResolver?.GetAllComponents().Contains(ts) ?? false)
            || (_dependencyResolver?.GetAllRecords().Contains(ts) ?? false);
    }

    /// <summary>True for a pure auto-property (`{ get; set; }` / `{ get; init; }`) — no expression body and
    /// no accessor with a body. Auto-props flow through the base Object.assign(props); only computed/get-set
    /// properties need an emitted accessor.</summary>
    private static bool IsAutoProperty(PropertyDefinition p)
    {
        var node = p.Node;
        if (node == null) return true;
        if (node.ExpressionBody != null) return false;
        if (node.AccessorList == null) return true;
        return node.AccessorList.Accessors.All(a => a.Body == null && a.ExpressionBody == null);
    }

    /// <summary>A member body as IR: the block itself when there is one and nothing reshapes it;
    /// otherwise the text the emitter still assembles, as a raw statement the member writer places
    /// one level in.</summary>
    private JsStatement BodyOf(BlockSyntax? block, string? text) =>
        block is not null && text is null ? _converter.ConvertBlockIr(block) : JsStatement.Raw(text ?? "");

    /// <summary>Whether a component's property keeps its value in a store under accessors (<see cref="PropertyStore"/>).
    /// An <c>HtmlElement</c>'s auto-property is held under its name whatever overrides it: the twin takes its values from
    /// the props its base assigns (#1541).</summary>
    private static bool KeepsAStore(ComponentDefinition component, PropertyDeclarationSyntax property) =>
        !component.IsPrimitive && PropertyStore.KeepsAStore(property);

    /// <summary>The accessor an override leaves to its base, forwarded to it (<see cref="PropertyStore.Inherited"/>): a
    /// getter alone on the derived prototype hides the base's setter, and the base's constructor threw where it wrote the
    /// property.</summary>
    private void EmitInheritedAccessors(ComponentDefinition component, PropertyDeclarationSyntax property, TypeScriptCodeBuilder.ClassBuilder c)
    {
        if (!component.IsPrimitive && PropertyStore.Inherited(property, ModelFor(property)) is not (false, false))
            EmitCompilerAccessors(property, c);
    }

    /// <summary>
    /// Emit a component's non-auto properties as real TS members: an expression-bodied or block-bodied
    /// get-only property becomes a getter; get/set with bodies become accessors; a static auto-property
    /// becomes a static field. Pure instance auto-properties are intentionally NOT emitted — the base
    /// Object.assign(props) populates them (with the ctor applying any default).
    /// </summary>
    private void EmitComponentProperties(ComponentDefinition component, TypeScriptCodeBuilder.ClassBuilder c,
        IReadOnlySet<string> slots)
    {
        foreach (var prop in component.Properties)
        {
            var node = prop.Node;
            if (node == null) continue;
            // An explicit property that hands back what the member holding its name reads is that member
            // on the twin (#1139).
            if (ModelFor(node)?.GetDeclaredSymbol(node) is IPropertySymbol declared && ExplicitImplementations.LeavesOut(declared))
                continue;
            var name = prop.Name.ToCamelCase();
            var stat = prop.IsStatic ? "static " : "";

            // `int X => expr;`
            if (node.ExpressionBody != null)
            {
                _converter.SetCurrentClass(component.Name);
                EmitStaticStore(node, c, slots, () => StaticInitial(component, prop), () => DeclarationType(component, prop.Type));
                c.Member(JsClassMember.Getter(stat, name, "", Lowering.ExpressionBody(node.ExpressionBody.Expression, returns: true)), node);
                EmitInheritedAccessors(component, node, c);
                continue;
            }

            if (node.AccessorList != null)
            {
                var accessors = node.AccessorList.Accessors;
                var getter = accessors.FirstOrDefault(a => a.Keyword.Text == "get");
                var setter = accessors.FirstOrDefault(a => a.Keyword.Text is "set" or "init");
                var getterHasBody = getter != null && (getter.Body != null || getter.ExpressionBody != null);
                var setterHasBody = setter != null && (setter.Body != null || setter.ExpressionBody != null);

                if (getterHasBody || setterHasBody)
                {
                    _converter.SetCurrentClass(component.Name);

                    // C# 14 `field`: the property guards its own store, so the twin needs the store
                    // (type-only — the setter is what creates it, and a real field would be defined
                    // as undefined after super() under useDefineForClassFields) and, when the getter
                    // is the compiler's, a getter that reads it. Without that getter the property is
                    // WRITE-ONLY in JavaScript: every read of it answers undefined.
                    if (Strategies.Expressions.FieldExpressionStrategy.UsesBackingField(node) || KeepsAStore(component, node))
                    {
                        var slot = Strategies.Expressions.FieldExpressionStrategy.BackingSlot(node);
                        // A static one's store is the class's, where its accessors' `this` is, and
                        // holds its initializer or its type's default from the start, as a static
                        // auto-property's does: declared on the instance, the slot they wrote did not
                        // exist, and declared alone it read undefined until the first write (#483).
                        if (prop.IsStatic)
                            EmitStaticStore(node, c, slots, () => StaticInitial(component, prop), () => DeclarationType(component, prop.Type));
                        else
                            c.Field(slot, Recorded(DeclarationType(component, prop.Type), (node as BasePropertyDeclarationSyntax)?.Type), null, node, isDeclare: true);
                        if (!getterHasBody && getter != null)
                            c.Member(JsClassMember.Getter(stat, name, "", JsStatement.Return(JsExpr.ThisMember(slot))), getter);
                    }

                    if (getterHasBody)
                    {
                        var body = getter!.ExpressionBody != null
                            ? Lowering.ExpressionBody(getter.ExpressionBody.Expression, returns: true)
                            : Lowering.AccessorBody(getter.Body!);
                        c.Member(JsClassMember.Getter(stat, name, "", body), getter);
                    }
                    if (setterHasBody)
                    {
                        // C# setters use the implicit `value` parameter, which survives conversion as-is.
                        var body = setter!.ExpressionBody != null
                            ? Lowering.ExpressionBody(setter.ExpressionBody.Expression, returns: false)
                            : Lowering.AccessorBody(setter.Body!);
                        c.Member(JsClassMember.Setter(stat, name, "value", body), setter);
                    }
                    // …and a setter the compiler's own beside a getter C# writes, which had none: `{ get => field ?? "none";
                    // set; }` threw where anything set it (#2772).
                    else if (setter != null)
                        c.Member(JsClassMember.Setter(stat, name, "value",
                            JsStatement.Expression(JsExpr.Binary(
                                JsExpr.ThisMember(Strategies.Expressions.FieldExpressionStrategy.BackingSlot(node)), "=", JsExpr.Identifier("value")))), setter);
                    EmitInheritedAccessors(component, node, c);
                    continue;
                }

                // Pure auto-property. A static one carries its initializer as a real field; an INSTANCE one
                // is populated from outside the class body (base Object.assign(props) / the ctor), so it is
                // emitted TYPE-ONLY — the declaration restores type checking on `this.x` without emitting
                // runtime code that would clobber the assigned value under useDefineForClassFields.
                _converter.SetCurrentClass(component.Name);
                if (prop.IsStatic && slots.Contains(name))
                {
                    // Its slot's, in the type initializer.
                }
                else if (prop.IsStatic)
                {
                    c.Field(name, Recorded(DeclarationType(component, prop.Type), (node as BasePropertyDeclarationSyntax)?.Type), StaticInitial(component, prop), node, isStatic: true);
                }
                // One a derived type can override keeps its value in a store of its own, as a class's does: held
                // under its name, a start of one level met the accessor another declares (#2772).
                else if (KeepsAStore(component, node))
                {
                    c.Field(PropertyStore.SlotOf(node)!, Recorded(DeclarationType(component, prop.Type), node.Type), null, node, isDeclare: true);
                    EmitCompilerAccessors(node, c);
                }
                // An abstract one is the derived type's to supply, and TypeScript refuses an accessor over a property.
                else if (!component.IsPrimitive && component.IsAbstract
                         && node.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.AbstractKeyword))
                {
                    if (CanDeclareTypeOnly)
                        c.Member(JsClassMember.Field("abstract ", name, $": {Recorded(DeclarationType(component, prop.Type), node.Type)}"), node);
                }
                else
                {
                    c.Field(name, Recorded(DeclarationType(component, prop.Type), (node as BasePropertyDeclarationSyntax)?.Type), null, node, isDeclare: true);
                }
            }
        }
    }

    /// <summary>
    /// The store a static property guards with <c>field</c>, on the class that declares it and at what it starts from, its
    /// type's zero included. A store that starts at null, and one an expression body fills, was left to the first write to
    /// make: it landed in a base class's store of that name (<c>Kid</c>'s own <c>Label =&gt; field ??= "kid"</c> over
    /// <c>Bag</c>'s), and <c>Next =&gt; ++field</c> counted from undefined (#2885). One that initializes in order is its slot
    /// (<paramref name="slots"/>), which the accessors read.
    /// </summary>
    private void EmitStaticStore(PropertyDeclarationSyntax property, TypeScriptCodeBuilder.ClassBuilder c, IReadOnlySet<string> slots,
        Func<string?> start, Func<string> type)
    {
        if (!Strategies.Expressions.FieldExpressionStrategy.UsesBackingField(property)) return;
        var slot = Strategies.Expressions.FieldExpressionStrategy.BackingSlot(property);
        if (slots.Contains(slot)) return;
        var value = start() ?? "null";
        c.Field(slot, Recorded(value == "null" ? OrNullOf(type()) : type(), property.Type), value, property, isStatic: true);
    }

    /// <summary>What a class's static property starts at: its initializer, or its type's zero.</summary>
    private string StaticStart(PropertyDeclarationSyntax property) =>
        property.StartValue() is { } given ? StaticValue(given, property.Type) : DefaultOf(property.Type);

    /// <summary>The type of a member that starts at null, which its declared type may already allow.</summary>
    internal static string OrNullOf(string type) =>
        type == "any" || type.EndsWith(" | null", StringComparison.Ordinal) ? type : OrNull(type);

    /// <summary>
    /// What a static property's store holds before anything writes it: its initializer, or its
    /// type's default (a number's 0, an enum's zero member). Null for a reference type with neither,
    /// whose C# default is null. No constructor runs for a static, so the value has to be on the
    /// declaration: <c>static int Count { get; set; }</c> read undefined, where C# reads 0.
    /// </summary>
    private string? StaticInitial(ComponentDefinition component, PropertyDefinition prop)
    {
        var initial = prop.DefaultValueNode is { Parent: EqualsValueClauseSyntax given } && prop.Node is { } declared
            ? StaticValue(given, declared.Type)
            : ValueTypeDefault(prop.Type, prop.Node?.Type);
        if (initial is not null && initial.Contains("$eq.")) component.UsedHelpers.Add(Eq.Import);
        return initial;
    }

    /// <summary>
    /// Emit a C# <c>static class</c> utility as its own TS module: <c>export class X { static foo() {…}
    /// static get bar() {…} static baz = … }</c>, plus imports for any record/component/helper it uses.
    /// </summary>

    /// <summary>The class member emission (fields/getters/methods) — shared by top-level helper
    /// MODULES, by NESTED static classes embedded in their owner's module, and by a PLAIN class the
    /// developer wrote. The only difference is whether the members are static, so that is the
    /// parameter: a plain class is the same shapes without the keyword, plus its constructor.</summary>
    /// <summary>
    /// A type annotation, or nothing at all when the target is plain JavaScript.
    /// <para>
    /// <see cref="TypeScriptCodeBuilder.ClassBuilder.Field"/> asks this question for the members it
    /// writes, but the members written through <c>Raw</c> — getters, setters, abstract and declare
    /// members, a type initializer's slots — each have to ask it themselves, and for a long time none of them did.
    /// A leaked <c>: T</c> is not a cosmetic problem in that mode: the browser rejects the module at
    /// parse time, so nothing in the file runs and the only symptom is an empty frame.
    /// </para>
    /// </summary>
    private string Annotation(string type) => TypeAnnotations ? $": {type}" : "";

    /// <summary>Whether a TYPE-ONLY member (<c>abstract</c>, <c>declare</c>) can be written at all.
    /// Neither keyword exists in JavaScript, and neither carries runtime behaviour to preserve.</summary>
    private bool CanDeclareTypeOnly => TypeAnnotations;

    private void EmitStaticMembers(TypeDeclarationSyntax cls, TypeScriptCodeBuilder.ClassBuilder c,
        bool asStatic = true)
    {
        var name = cls.TwinTypeName();
        if (!asStatic) EmitInstanceConstructor(cls, c);

            // A type whose statics can observe one another starts each at its zero and initializes
            // them in declaration order on first use (TypeInitializer, #417). A static that
            // CONSTRUCTS something kept a lazy getter of its own, which survived the library's import
            // cycles (its modules import each other through one barrel, and whichever loads first
            // sees the other's class as undefined) but initialized each static on its own first read,
            // in no order, and again whenever it held null. The type initializer is lazy too, so the
            // cycle is survived as it was. The statics are collected in ONE pass, in declaration order
            // (TypeInitializer.Stores): every field and then every property ran a property's
            // initializer after a field's written below it.
            var ordered = TypeInitializer.Orders(cls, ModelFor);
            _converter.SetCurrentClass(name);
            var initialized = ordered ? TypeInitializer.Collect(cls, ModelFor, DeclaredType, DefaultOf, StaticValue) : [];
            var slots = initialized.Select(member => member.Name).ToHashSet(StringComparer.Ordinal);
            foreach (var f in cls.TwinMembers().OfType<FieldDeclarationSyntax>())
            {
                foreach (var v in f.Declaration.Variables)
                {
                    // The TYPE is emitted either way. Without it every field of a plain class is
                    // implicitly `any`, and the first thing that goes is the checking the whole
                    // two-layer design exists for.
                    // A member's OWN `static` wins over the class-level default: a plain class
                    // with `public const int StateBlockComment = 1;` needs it on the CLASS, with
                    // its value — dropping either left `CurlyBraceLanguage.stateBlockComment`
                    // undefined and every comparison against it false.
                    var isStaticMember = asStatic
                        || f.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.StaticKeyword)
                        || f.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.ConstKeyword);
                    // In its slot, which moves a case apart from a static member of its name (#1175).
                    var fieldName = v.SlotOf(ModelFor(v));
                    // A static that initializes in order is its slot's, and holds no field.
                    if (isStaticMember && slots.Contains(fieldName)) continue;
                    // An instance field is state, declared and started with the class's other state, in
                    // declaration order (InstanceState, #571, #582).
                    if (!isStaticMember) continue;
                    var def = v.Initializer is { } given ? StaticValue(given, f.Declaration.Type) : null;
                    // A static with no initializer holds its type's zero, as C# starts it (#417):
                    // `static int Count;` read undefined, and its first `++` made it NaN.
                    c.Field(fieldName, DeclaredType(f.Declaration.Type), def ?? DefaultOf(f.Declaration.Type), v, isStatic: true);
                }
            }
            foreach (var p in cls.TwinMembers().OfType<PropertyDeclarationSyntax>())
            {
                // An enumerator's explicit IEnumerator.Current beside its generic one holds its name, and
                // answers alike: written, it replaced the generic one and read itself (#612). So does an
                // explicit property that hands back what the member holding its name reads (#1139).
                if (ModelFor(p)?.GetDeclaredSymbol(p) is IPropertySymbol declaredProperty && ExplicitImplementations.LeavesOut(declaredProperty))
                    continue;
                // An ABSTRACT property is DECLARED, never emitted. The derived class supplies the
                // getter, and a field here would become an OWN property on the instance — which
                // shadows the prototype's getter, so the base would answer for every subclass.
                // `declare` is type-only: it says what the base's own methods may read, and emits
                // nothing to shadow with.
                if (p.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.AbstractKeyword))
                {
                    if (CanDeclareTypeOnly)
                        c.Member(JsClassMember.Field("abstract ", p.Identifier.ValueText.ToCamelCase(), $": {DeclaredType(p.Type)}"), p);
                    continue;
                }
                var pn = p.Identifier.ValueText.ToCamelCase();
                // The PROPERTY's own `static`, as a field's and an auto-property's already are: the
                // class-level qualifier alone wrote `static int Count => …` on a plain class as an
                // instance getter, and `Probe.count` read undefined.
                var accessorQualifier = asStatic || p.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.StaticKeyword)
                    ? "static "
                    : "";
                if (p.ExpressionBody != null)
                {
                    if (accessorQualifier.Length > 0) EmitStaticStore(p, c, slots, () => StaticStart(p), () => DeclaredType(p.Type));
                    EmitGetter(p, c, accessorQualifier);
                }
                else if (p.AccessorList != null)
                {
                    // C# 14 `field`: the property keeps its own store and the accessors guard it.
                    // The slot has to exist before the getter names it — see FieldExpressionStrategy
                    // for why it is called `$name` (a name no C# field can take).
                    var backed = Strategies.Expressions.FieldExpressionStrategy.UsesBackingField(p);
                    var isStaticProperty = accessorQualifier.Length > 0;
                    if (backed && isStaticProperty)
                    {
                        var slot = Strategies.Expressions.FieldExpressionStrategy.BackingSlot(p);
                        // The store starts as the property's initializer, which C# writes into it
                        // directly, or as its type's default. The initializer was dropped: the
                        // accessors are emitted, so nothing below writes it (#483).
                        // On the class for a static property, where its accessors' `this` is the
                        // class: on the instance, a static `field` read undefined (#483).
                        EmitStaticStore(p, c, slots, () => StaticStart(p), () => DeclaredType(p.Type));
                        // An automatic getter reads the store. Without one the class fell to the
                        // auto-property's field below, named like the property, which shadows the
                        // setter: a write skipped it, and `Total = 3` read back 3 where C# reads 6.
                        if (p.AccessorList.Accessors.FirstOrDefault(a => a.Keyword.Text == "get") is { Body: null, ExpressionBody: null })
                            c.Member(JsClassMember.Getter(accessorQualifier, pn, Annotation(DeclaredType(p.Type)),
                                JsStatement.Return(JsExpr.ThisMember(slot))), p);
                    }
                    // An instance property that keeps a store, which the constructor starts with the
                    // class's other state (InstanceState), reads and writes it through accessors
                    // (EmitCompilerAccessors, below).
                    var stored = !isStaticProperty && PropertyStore.KeepsAStore(p);

                    // A property guarding a store has its accessors, and no field of its name.
                    if (EmitGetter(p, c, accessorQualifier) || backed || stored) { }
                    // A static that initializes in order is its slot's.
                    else if (isStaticProperty && slots.Contains(pn)) { }
                    // An instance auto-property is state, declared and started with the class's other
                    // state, in declaration order (InstanceState, #582).
                    else if (!isStaticProperty) { }
                    else if (p.StartValue() is { } initial)
                        c.Field(pn, DeclaredType(p.Type), StaticValue(initial, p.Type), p, isStatic: true);
                    // A static AUTO-property — `{ get; set; }`, `{ get; private set; }`, `{ get; }` — is a
                    // field with a name, holding its type's default until something assigns it: `static
                    // bool ReadOnly { get; set; }` IS false, and undefined is not false to `===`.
                    else
                        c.Field(pn, DeclaredType(p.Type), DefaultOf(p.Type), p, isStatic: true);

                    EmitSetter(p, c, accessorQualifier);
                }
                if (accessorQualifier.Length == 0) EmitCompilerAccessors(p, c);
            }
            // `event Action<T>? Changed;` — a member the model raises and a caller subscribes to.
            // Nothing emitted it, so `this.changed?.(edit)` reached a property that did not exist.
            // A static one is a static like any other where the type initializes in order: a
            // subscription is a use of the type, which runs its static constructor first, and the
            // handlers that constructor adds come before the subscriber's, as in .NET. As a plain
            // field, it was subscribed to before the constructor ran.
            foreach (var e in cls.TwinMembers().OfType<EventFieldDeclarationSyntax>())
            {
                var isStaticEvent = asStatic || e.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.StaticKeyword);
                foreach (var v in e.Declaration.Variables)
                {
                    if (isStaticEvent && slots.Contains(v.Identifier.ValueText.ToCamelCase())) continue;
                    // An instance one is state, declared and started with the class's other state
                    // (InstanceState).
                    if (isStaticEvent) c.Field(v.Identifier.ValueText.ToCamelCase(), DeclaredType(e.Declaration.Type), "null", v, isStatic: true);
                }
            }
            // `event Action Changed { add { … } remove { … } }`, an explicit interface's always: its
            // accessors, which every subscription calls as C# compiles `+=` into a call of them (#746).
            // Nothing wrote them, so a handler subscribed through an interface landed on a key of the
            // event's name that the accessors never read.
            foreach (var e in cls.TwinMembers().OfType<EventDeclarationSyntax>())
                foreach (var member in Lowering.EventAccessors(e, DeclaredType, asStatic))
                    c.Member(member, member.Origin?.Member);
            if (ordered)
            {
                _converter.UsedHelpers.Add(Eq.Import);
                // A static generic class keeps its slots on the closed type its members were reached through (#1855).
                foreach (var member in TypeInitializer.Members(cls, StaticsHome(cls, name), initialized, _converter, Lowering, TypeAnnotations, _converter.Layout))
                    c.Member(member, member.Origin?.Member);
            }
            foreach (var m in cls.TwinMembers().OfType<MethodDeclarationSyntax>())
                EmitClassMethod(m, c, asStatic);
            foreach (var indexer in cls.TwinMembers().OfType<IndexerDeclarationSyntax>())
                EmitIndexer(indexer, c);
            // A sequence of the app's is iterable as its own GetEnumerator() says (#612).
            if (!asStatic && ModelFor(cls)?.GetDeclaredSymbol(cls) is INamedTypeSymbol sequence
                && IterableTwin.IteratorOf(sequence, _converter.UsedHelpers) is { } iterator)
                c.Member(iterator, cls);
            EmitOperators(cls, c);

            // A twin that keeps a store (PropertyStore, #591) writes it in JSON under its property's
            // name, read through the property, as System.Text.Json writes the property: JSON.stringify
            // writes an object's own properties, so a server action received `$name` and bound nothing.
            // So does one whose field moved a case apart from a member (`value$`, #396), whose own key
            // is storage no server reads. A derived class inherits it. A static's slot is the class's,
            // which no JSON of an instance writes (#1175).
            // And a twin that holds more than the serializer writes writes only what it does (#745).
            var written = !asStatic && ModelFor(cls)?.GetDeclaredSymbol(cls) is INamedTypeSymbol contract ? JsonContract.Members(contract) : null;
            if (written is not null || (!asStatic && (cls.TwinMembers().OfType<PropertyDeclarationSyntax>().Any(PropertyStore.KeepsAStore)
                    || cls.Members.OfType<FieldDeclarationSyntax>()
                        .Where(field => !field.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.StaticKeyword)
                            && !field.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.ConstKeyword))
                        .SelectMany(field => field.Declaration.Variables)
                        .Any(variable => variable.SlotOf(ModelFor(cls)).EndsWith('$')))))
            {
                _converter.UsedHelpers.Add(Eq.Import);
                c.Member(JsClassMember.Method("", "toJSON", "", "", "",
                    JsStatement.Return(written is null
                        ? JsExpr.Call(JsExpr.Opaque(Eq.Json), JsExpr.This)
                        : JsExpr.Call(JsExpr.Opaque(Eq.Json), JsExpr.This, JsExpr.Opaque(written)))), cls);
            }

            EmitExtensionBlocks(cls, c);

            // A static constructor runs before the first instance and the first use of any static
            // member, a method included, and not only before the first read of a static.
            if (ordered && TypeInitializer.HasStaticConstructor(cls))
                c.Rewrite(member => TypeInitializer.StartedIn(member, StaticsHome(cls, name), slots));
            foreach (var member in StaticsAClassHides.HandedOn(cls, ModelFor(cls), TypeAnnotations)) c.Member(member);
    }

    /// <summary>What a class's static members reach its statics through: the class, or <c>this</c> for a static
    /// generic class, whose statics are the closed type's they were reached through (<see cref="ClosedStatics"/>).</summary>
    private static string StaticsHome(TypeDeclarationSyntax cls, string name) =>
        ClosedStatics.KeepsPerClosure(cls) ? ClosedStatics.Own : name;

    /// <summary>
    /// The type parameters of a static generic class, which its members name, each an alias of <c>any</c> after the
    /// class (#1855): the class declares none, since TypeScript refuses a static member that reads them (TS2302),
    /// and every member of a static class is static. One class serves every closed type, so no one type argument is
    /// the right one. An alias only for a parameter the module names, as one it never reads is refused (TS6133); and
    /// after the class, so the lines the class's source map records stay where they are.
    /// </summary>
    private string ErasedTypeParameters(TypeDeclarationSyntax cls, string emitted)
    {
        if (!TypeAnnotations || !ClosedStatics.KeepsPerClosure(cls)) return "";
        var aliases = ClosedStatics.ParametersOf(cls)
            .Select(parameter => parameter.Identifier.ValueText.ToJsTypeParameter())
            .Distinct(StringComparer.Ordinal)
            .Where(name => NamedIn(emitted, name))
            .Select(name => $"type {name} = any;")
            .ToList();
        return aliases.Count == 0 ? "" : string.Join("\n", aliases) + "\n";
    }

    /// <summary>A static's initializer: its VALUE where C# folds it to a constant
    /// (<see cref="TypeInitializer.Constant"/>), and the expression converted otherwise.</summary>
    private string StaticValue(EqualsValueClauseSyntax initializer, TypeSyntax type) =>
        TypeInitializer.Constant(initializer, ModelFor(initializer), _converter)
        ?? Initializer(initializer.Value, type.ValueText());

    /// <summary>
    /// A property's getter where it has one with a body: its expression body, or its get
    /// accessor's. The RETURN type is emitted: a computed property is where a model's types cross
    /// from one member to the next, and an unannotated getter makes every read of it `any`, which
    /// then spreads to every lambda over what it returned.
    /// </summary>
    private bool EmitGetter(PropertyDeclarationSyntax p, TypeScriptCodeBuilder.ClassBuilder c, string qualifier)
    {
        var pn = p.Identifier.ValueText.ToCamelCase();
        // Recorded where a getter is written, and only there (#2040): an auto-property has none, and its type
        // recorded here as well was a write the module never made.
        var annotation = Annotation(DeclaredTypeOf(p.Type));
        if (p.ExpressionBody != null)
        {
            c.Member(JsClassMember.Getter(qualifier, pn, Recorded(annotation, p.Type),
                Lowering.ExpressionBody(p.ExpressionBody.Expression, returns: true)), p);
            return true;
        }
        var g = p.AccessorList?.Accessors.FirstOrDefault(a => a.Keyword.Text == "get");
        if (g?.ExpressionBody != null)
            c.Member(JsClassMember.Getter(qualifier, pn, Recorded(annotation, p.Type),
                Lowering.ExpressionBody(g.ExpressionBody.Expression, returns: true)), g);
        else if (g?.Body != null)
            c.Member(JsClassMember.Getter(qualifier, pn, Recorded(annotation, p.Type), Lowering.AccessorBody(g.Body)), g);
        else
            return false;
        return true;
    }

    /// <summary>
    /// A property's SETTER body — the guarded assignment idiom
    /// (`set { if (value == _x) return; _x = value; Raise(); }`) is where a model keeps its
    /// invariants. Emitting only the getter made every assignment to it a type error, and would
    /// have dropped the invariant if it had compiled. `init` too, and not only `set`: an init
    /// accessor is where a component states what its configuration may be
    /// (`init => field = value.Count > 3 ? throw …`), and looking only for "set" dropped that guard
    /// silently — the invariant simply did not exist in the twin.
    /// </summary>
    private void EmitSetter(PropertyDeclarationSyntax p, TypeScriptCodeBuilder.ClassBuilder c, string qualifier)
    {
        var pn = p.Identifier.ValueText.ToCamelCase();
        var setter = p.AccessorList?.Accessors.FirstOrDefault(a => a.Keyword.Text is "set" or "init");
        if (setter?.ExpressionBody != null)
            c.Member(JsClassMember.Setter(qualifier, pn, $"value{Annotation(DeclaredType(p.Type))}",
                Lowering.ExpressionBody(setter.ExpressionBody.Expression, returns: false)), setter);
        else if (setter?.Body != null)
            c.Member(JsClassMember.Setter(qualifier, pn, $"value{Annotation(DeclaredType(p.Type))}",
                Lowering.AccessorBody(setter.Body)), setter);
    }

    /// <summary>
    /// The accessors the compiler writes for an instance property (<see cref="PropertyStore.CompilerAccessors"/>,
    /// #591): over the store of one that keeps one, and the half an override inherits, forwarded to
    /// <c>super</c>. A record's twin takes the same ones. The accessors C# writes a body for are lowered by
    /// <see cref="EmitGetter"/> and <see cref="EmitSetter"/>.
    /// </summary>
    private void EmitCompilerAccessors(PropertyDeclarationSyntax p, TypeScriptCodeBuilder.ClassBuilder c)
    {
        // Each accessor carries the annotation once, the getter's return or the setter's value, so each one written
        // is a write of the type, and none is where none is written (#2040).
        var annotation = Annotation(DeclaredTypeOf(p.Type));
        foreach (var accessor in PropertyStore.CompilerAccessors(p, ModelFor(p), annotation, $"value{annotation}"))
        {
            Recorded(annotation, p.Type);
            c.Member(accessor, p);
        }
    }

    /// <summary>A method of a class module, or of a component's twin when an interface's default
    /// supplies it. One marked <c>[ServerOnly]</c> is no member of any twin, as the parser leaves it out
    /// of a component's: it was written into a class's, a static class's and a record's, and the server
    /// code in it was refused there (#816).</summary>
    private void EmitClassMethod(MethodDeclarationSyntax m, TypeScriptCodeBuilder.ClassBuilder c, bool asStatic)
    {
        if (Parser.ComponentParser.StaysOnTheServer(m, inAComponent: false, ModelFor(m))) return;
        // The non-generic IEnumerable.GetEnumerator() beside the generic one holds its name, and is the
        // same sequence: written, it replaced the generic one and called itself (#612). So does an
        // explicit implementation that hands back what the member holding its name answers (#1139).
        if (ModelFor(m)?.GetDeclaredSymbol(m) is IMethodSymbol declared && ExplicitImplementations.LeavesOut(declared)) return;
        if (m is { Body: null, ExpressionBody: null })
        {
            DeclareIfAbstract(m, c);
            return;
        }
        if (Lowering.Method(m, asStatic, DeclaredType, returns: TupleReturn) is { } member) c.Member(member, m);
    }

    /// <summary>A method with no body has no implementation to emit: the concrete subclass supplies
    /// it. An ABSTRACT one is still DECLARED where the checker reads types, whatever its
    /// accessibility, or every call the base makes to it is "Property does not exist" (#1304). The
    /// declaration is type-only, so JavaScript, which has no <c>abstract</c>, gets nothing.</summary>
    private void DeclareIfAbstract(MethodDeclarationSyntax method, TypeScriptCodeBuilder.ClassBuilder c)
    {
        if (CanDeclareTypeOnly && method.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.AbstractKeyword))
            c.Member(AbstractMethod(method), method);
    }

    /// <summary>
    /// A type's own operators and conversions, each a static of its twin. JavaScript cannot overload an operator, so a
    /// call site writes <c>a + b</c> as <c>T.opAdd(a, b)</c> whatever kind of type T is, and each kind's twin has to hold
    /// it: a plain class's had none once, and a component's until #2898, so the page compiled, the server rendered it
    /// and the browser said "T.opAdd is not a function". A record's are written by <see cref="RecordTypeEmitter"/>,
    /// which gives both their names, as it gives them to the call sites.
    /// </summary>
    private void EmitOperators(TypeDeclarationSyntax type, TypeScriptCodeBuilder.ClassBuilder c)
    {
        foreach (var op in type.TwinMembers().OfType<OperatorDeclarationSyntax>())
        {
            // A [ServerOnly] operator never crosses, as a [ServerOnly] method does not (#816).
            if (Parser.ComponentParser.StaysOnTheServer(op, inAComponent: false, ModelFor(op))) continue;
            var opName = op.ParameterList.Parameters.Count == 1
                ? RecordTypeEmitter.UnaryOperatorMethodName(op.OperatorToken.Text)
                : RecordTypeEmitter.OperatorMethodName(op.OperatorToken.Text);
            // One with no name is refused where it is applied, so a method for it is one nobody calls.
            if (opName is null) continue;
            if (OperatorBody(op) is not { } body) continue;
            var parameters = string.Join(", ", op.ParameterList.Parameters
                .Select(parameter => parameter.Identifier.ValueText.ToJsIdentifier()));
            c.Member(JsClassMember.Method("static ", opName, "", parameters, "", body), op);
        }

        foreach (var conversion in type.TwinMembers().OfType<ConversionOperatorDeclarationSyntax>())
        {
            if (Parser.ComponentParser.StaysOnTheServer(conversion, inAComponent: false, ModelFor(conversion))) continue;
            if (OperatorBody(conversion) is not { } body) continue;
            var from = conversion.Type.ValueText() == type.Identifier.ValueText;
            var name = ModelFor(conversion)?.GetDeclaredSymbol(conversion) is IMethodSymbol declared
                ? RecordTypeEmitter.ConversionNameFor(declared)
                : RecordTypeEmitter.ConversionMethodName(
                    from ? conversion.ParameterList.Parameters[0].Type!.ValueText() : conversion.Type.ValueText(), from);
            var parameter = conversion.ParameterList.Parameters[0].Identifier.ValueText.ToJsIdentifier();
            c.Member(JsClassMember.Method("static ", name, "", parameter, "", body), conversion);
        }
    }

    /// <summary>
    /// An instance indexer as the methods every element access bound to it calls, <c>item</c> and
    /// <c>setItem</c> (#427), in a class, a component, or a default an interface supplies. It was
    /// written into no twin, and `grid[3]` read a property named "3" that nothing had.
    /// </summary>
    private void EmitIndexer(IndexerDeclarationSyntax indexer, TypeScriptCodeBuilder.ClassBuilder c)
    {
        foreach (var member in Lowering.Indexer(indexer, DeclaredType)) c.Member(member, member.Origin?.Member ?? indexer);
    }

    /// <summary>The declarations of the defaults a class takes (see <see cref="EmitInheritedDefaults"/>),
    /// for the scans that decide the module's imports: a default names types its class never does.</summary>
    private IEnumerable<MemberDeclarationSyntax> InheritedDeclarations(TypeDeclarationSyntax? declaration) =>
        declaration is not null && ModelFor(declaration) is { } model
            && model.GetDeclaredSymbol(declaration) is INamedTypeSymbol self
            ? DefaultInterfaceMembers.Of(self, model.Compilation).Select(member => member.Declaration).OfType<MemberDeclarationSyntax>()
            : [];

    /// <summary>
    /// The DEFAULT INTERFACE MEMBERS the class relies on (#414), written into its twin: JavaScript
    /// has no interface to hold them, so a class that did not declare one had no such member at all,
    /// and <c>PlainTextLanguage</c>'s twin answered <c>rules</c> with undefined. Each body converts
    /// under its interface's file, where its names resolve, through the one dispatch both emitters share
    /// (<see cref="DefaultMemberWriter"/>).
    /// </summary>
    private void EmitInheritedDefaults(TypeDeclarationSyntax? declaration, TypeScriptCodeBuilder.ClassBuilder c)
    {
        if (declaration is not null) new ClassDefaults(this, c).WriteAll(declaration);
    }

    /// <summary>The defaults a class or a component takes, written as its own members are.</summary>
    private sealed class ClassDefaults(TypeScriptEmitter emitter, TypeScriptCodeBuilder.ClassBuilder c)
        : DefaultMemberWriter(emitter._converter, emitter.ModelFor)
    {
        protected override void Method(MethodDeclarationSyntax method) => emitter.EmitClassMethod(method, c, asStatic: false);

        protected override void Property(PropertyDeclarationSyntax property)
        {
            emitter.EmitGetter(property, c, "");
            emitter.EmitSetter(property, c, "");
        }

        protected override void Indexer(IndexerDeclarationSyntax indexer) => emitter.EmitIndexer(indexer, c);

        protected override void Event(EventDeclarationSyntax e)
        {
            foreach (var member in emitter.Lowering.EventAccessors(e, emitter.DeclaredType, asStatic: false))
                c.Member(member, member.Origin?.Member);
        }

        protected override void Delegated(ISymbol implementation, string name, IReadOnlyList<string> parameters, string call)
        {
            var body = JsStatement.Block([JsStatement.Return(JsExpr.Callish(call))]);
            if (implementation is IMethodSymbol)
                c.Member(JsClassMember.Method("", name, "",
                    string.Join(", ", parameters.Select(parameter => emitter.TypeAnnotations ? $"{parameter}: any" : parameter)), "", body));
            else
                c.Member(JsClassMember.Getter("", name, "", body));
        }
    }

    /// <summary>
    /// An operator's body in either spelling, or null where it has neither — `extern`, or a
    /// declaration in an interface — and there is nothing to write.
    /// <para>
    /// It is a method's body, built as one: each statement maps to its line (#293) and declares
    /// what its expressions declare. `int.TryParse(s, out var n)` inside an operator emits `n = …`,
    /// and with nothing declaring `n` in a strict ES module the operator threw a ReferenceError the
    /// first time it ran instead of returning a value.
    /// </para>
    /// </summary>
    private JsStatement? OperatorBody(BaseMethodDeclarationSyntax op) =>
        op.Body is null && op.ExpressionBody is null
            ? null
            : Lowering.Body(op.Body, op.ExpressionBody?.Expression);

    /// <summary>An extension property's or indexer's getter: its expression, or its block lowered as
    /// an accessor's is, an iterator's included (#432).</summary>
    private JsStatement ExtensionGetter(BlockSyntax? block, ExpressionSyntax? expression) =>
        block is not null ? Lowering.AccessorBody(block) : Lowering.Body(null, expression);

    /// <summary>
    /// C# 14 extension blocks (<c>extension(T receiver) { … }</c>): every member lowers to a
    /// STATIC on the declaring class with the receiver as the first parameter — the same lowering
    /// classic extensions always had, now covering properties (a static call:
    /// <c>SeqExtensions.isEmpty(sequence)</c>) and C# 15 extension indexers (<c>item(receiver, i)</c>).
    /// A receiver-TYPE-only block declares static extension members; those take no receiver.
    /// The call-site strategies route here by the member symbol's IsExtension containing type.
    /// Before this, an extension block emitted NOTHING — the class shipped empty and every use
    /// site died in the browser.
    /// </summary>
    private void EmitExtensionBlocks(TypeDeclarationSyntax cls, TypeScriptCodeBuilder.ClassBuilder c)
    {
        foreach (var block in cls.Members.OfType<ExtensionBlockDeclarationSyntax>())
        {
            var receiverParameter = block.ParameterList?.Parameters.FirstOrDefault();
            var receiverName = receiverParameter?.Identifier.ValueText is { Length: > 0 } named
                ? named.ToJsIdentifier()
                : null;
            var receiverType = VariableReference.Type(receiverParameter, receiverParameter?.Type is { } rt ? DeclaredType(rt) : "any");
            // A static member of the block is called on no receiver, and its twin takes none.
            Func<string, string> Taking(MemberDeclarationSyntax member) =>
                receiverName is null || member.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.StaticKeyword) ? rest => rest : WithReceiver;
            string WithReceiver(string rest) => receiverName is null
                ? rest
                : rest.Length == 0 ? Lowering.Param(receiverName, receiverType) : $"{Lowering.Param(receiverName, receiverType)}, {rest}";

            foreach (var member in block.Members)
            {
                switch (member)
                {
                    case PropertyDeclarationSyntax property:
                    {
                        var body = property.ExpressionBody?.Expression
                            ?? property.AccessorList?.Accessors.FirstOrDefault(a => a.Keyword.Text == "get")?.ExpressionBody?.Expression;
                        var getterBlock = property.AccessorList?.Accessors.FirstOrDefault(a => a.Keyword.Text == "get")?.Body;
                        if (body is null && getterBlock is null)
                        {
                            _converter.Report(property, ConversionSeverity.Error, "EQ2008",
                                $"extension property '{property.Identifier.ValueText}' has no getter body the compiler can lower — auto-accessors have no store on a receiver.");
                            break;
                        }
                        c.Member(JsClassMember.Method("static ", property.Identifier.ValueText.ToCamelCase(), "", Taking(property)(""),
                            Annotation(DeclaredType(property.Type)), ExtensionGetter(getterBlock, body)), property);
                        ReportExtensionSetter(property.AccessorList?.Accessors, property.Identifier.ValueText);
                        break;
                    }

                    case IndexerDeclarationSyntax indexer:
                    {
                        var body = indexer.ExpressionBody?.Expression
                            ?? indexer.AccessorList?.Accessors.FirstOrDefault(a => a.Keyword.Text == "get")?.ExpressionBody?.Expression;
                        var getterBlock = indexer.AccessorList?.Accessors.FirstOrDefault(a => a.Keyword.Text == "get")?.Body;
                        var pars = string.Join(", ", indexer.ParameterList.Parameters
                            .Select(pp => Lowering.Param(pp.Identifier.ValueText.ToJsIdentifier(), DeclaredType(pp.Type))));
                        if (body is null && getterBlock is null)
                        {
                            _converter.Report(indexer, ConversionSeverity.Error, "EQ2008",
                                "extension indexer has no getter body the compiler can lower.");
                            break;
                        }
                        c.Member(JsClassMember.Method("static ", Strategies.Expressions.Indexer.Get, "", WithReceiver(pars),
                            Annotation(DeclaredType(indexer.Type)), ExtensionGetter(getterBlock, body)), indexer);
                        ReportExtensionSetter(indexer.AccessorList?.Accessors, "this[]");
                        break;
                    }

                    case MethodDeclarationSyntax method:
                    {
                        // The one method lowering, its receiver in front (#432): it wrote `yield` outside
                        // a generator for an iterator, and asked the return type's name whether it was async.
                        if (Lowering.Method(method, asStatic: true, DeclaredType, Taking(method), TupleReturn) is { } lowered)
                            c.Member(lowered, method);
                        break;
                    }

                    default:
                        _converter.Report(member, ConversionSeverity.Error, "EQ2008",
                            $"extension member '{member.Kind()}' has no JavaScript lowering yet (operators and events pend).");
                        break;
                }
            }
        }
    }

    private void ReportExtensionSetter(IEnumerable<AccessorDeclarationSyntax>? accessors, string name)
    {
        if (accessors?.Any(a => a.Keyword.Text is "set" or "init") == true)
        {
            _converter.Report(accessors!.First(a => a.Keyword.Text is "set" or "init"),
                ConversionSeverity.Error, "EQ2008",
                $"extension setter on '{name}' is not lowered yet — assignment through an extension member has no call-site translation.");
        }
    }

    /// <summary>The type a component declares, as the model knows it.</summary>
    private INamedTypeSymbol? SymbolOf(ComponentDefinition component) =>
        component.ClassSyntax is { } declaration ? ModelFor(declaration)?.GetDeclaredSymbol(declaration) as INamedTypeSymbol : null;

    /// <summary>
    /// The call a component's constructor makes to its base's (#2246): with the arguments of its <c>: base(…)</c>, or of a
    /// primary constructor's base clause, as the bound tree binds them, each where its parameter is and evaluated in the order
    /// it is written, with the constructor's parameters in scope and <c>this</c> not yet readable. With none where it writes
    /// none, as over the framework's own components, whose twins take none. A component over a base of its own wrote
    /// <c>super()</c> whatever it handed, so the base's constructor never received its arguments. A base that takes a service
    /// is handed what C# hands it, in its place, the <c>null</c> of one the call leaves out included
    /// (<see cref="ServicePlaces"/>): the base asked the container for it whatever the derived class passed (#2868, #3041).
    /// </summary>
    private IReadOnlyList<JsStatement> ComponentSuper(MethodDefinition? constructor, ComponentDefinition component)
    {
        (ArgumentListSyntax List, SyntaxNode At)? call = DeclarationOf(constructor) switch
        {
            { Initializer: { } chain }
                when chain.ThisOrBaseKeyword.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.BaseKeyword) => (chain.ArgumentList, chain),
            _ when constructor?.IsPrimaryConstructor == true
                   && component.ClassSyntax?.BaseList?.Types.FirstOrDefault() is PrimaryConstructorBaseTypeSyntax clause
                => (clause.ArgumentList, clause),
            _ => null,
        };
        if (call is not { } found) return [Super(HandedWithNoCall(component))];
        var called = ModelFor(found.At)?.GetOperation(found.At);
        var invoked = called as Microsoft.CodeAnalysis.Operations.IInvocationOperation;
        JsStatement Super(IReadOnlyList<JsExpr> arguments) => JsStatement.Expression(JsExpr.Call(JsExpr.Identifier("super"), arguments));
        JsStatement Reached(IReadOnlyList<JsExpr> arguments) => Super(ComponentConstructors.Called(invoked?.TargetMethod, arguments));
        var services = invoked is not null ? ServicePlaces.Of(invoked.TargetMethod) : null;
        JsExpr Convert(ExpressionSyntax argument)
        {
            JsExpr Written() => _converter.InConstructor(ConstructorPhase.BeforeTheBase, () => _converter.ConvertConstructorArgument(argument));
            // Found among what the call binds: the model answers nothing of `mark!` by itself.
            return services is not null
                && invoked!.Arguments.FirstOrDefault(bound => bound.ArgumentKind == Microsoft.CodeAnalysis.Operations.ArgumentKind.Explicit
                    && bound.Value.Syntax == argument) is { Parameter: { } parameter } handed
                    ? services.Handed(handed.Value, parameter, Written)
                    : Written();
        }
        var bound = BoundArguments.Of(called, Convert);
        if (bound is null)
            return [Reached(found.List.Arguments.Select(argument => Convert(argument.Expression)).ToList())];
        if (services is not null)
        {
            // Written in the signature's order, each where it goes; in any other, each runs where it is written.
            if (bound.InWrittenOrder) return [Reached(services.Passed(bound.ByParameter, written => bound.Written[written]))];
            return
            [
                .. bound.Written.Select((value, i) => JsStatement.Const($"$s{i}", value)),
                Reached(services.Passed(bound.ByParameter, written => JsExpr.Identifier($"$s{written}"))),
            ];
        }
        if (bound.InWrittenOrder) return [Reached(bound.InParameterOrder())];
        // Named out of the signature's order: each runs where it is written, into a temporary, and lands in its place.
        var statements = bound.Written.Select((value, i) => JsStatement.Const($"$s{i}", value)).ToList();
        statements.Add(Reached(bound.InParameterOrder(i => JsExpr.Identifier($"$s{i}"))));
        return statements;
    }

    /// <summary>What C# hands a component's base where no call is written: the <c>null</c> of each service, and no element for
    /// a params parameter, after the name of the one it calls. Any other default is the twin's own.</summary>
    private IReadOnlyList<JsExpr> HandedWithNoCall(ComponentDefinition component)
    {
        var type = SymbolOf(component);
        var called = BoundArguments.ImplicitBase(type);
        return ComponentConstructors.Called(called, called is not null && ServicePlaces.Of(called) is { } services
            ? services.Passed(new IReadOnlyList<BoundArguments.Slot>?[called.Parameters.Length], _ => JsExpr.Identifier("undefined"))
            : BoundArguments.ToImplicitBase(type));
    }

    /// <summary>Whether a component with no constructor of its own has to write the call C# makes for it: over a base whose
    /// twin takes arguments. A class with none forwards what it is given, and what a construction gives this one is its
    /// config object alone, which landed in the base's first parameter: <c>new Leaf { Tone = "w" }</c>, and every
    /// <c>Leaf()</c> of a generated factory, which hands the key so.</summary>
    private bool HasToCallItsBase(ComponentDefinition component) =>
        BoundArguments.ImplicitBase(SymbolOf(component)) is { } called && called.ContainingType.IsUiComponent()
        && (!called.Parameters.IsEmpty || ComponentConstructors.NameOf(called) is not null);

    /// <summary>
    /// A plain class's constructor: its C# constructors as the twin's one (<see cref="TwinConstructor"/>,
    /// #583), the builder a record's twin is built with, which starts the class's state
    /// (<see cref="InstanceState"/>) and runs its base's constructor with its own arguments. It kept the
    /// widest constructor, a trailing config object assigned last and a `super()` with no arguments:
    /// `Money() : this(100)` built a Money of no cents, `: base(x * 2)` passed the base nothing, and a
    /// primary constructor was not read at all, its first argument taken for the config. An object
    /// initializer is applied by the construction site once the constructor returns, as C# applies it.
    /// </summary>
    private void EmitInstanceConstructor(TypeDeclarationSyntax cls, TypeScriptCodeBuilder.ClassBuilder c)
    {
        var twin = new TwinConstructor(_converter, Lowering, ModelFor, TypeAnnotations, _converter.Layout, DeclaredType);
        var clause = cls.BaseList?.Types.OfType<PrimaryConstructorBaseTypeSyntax>().FirstOrDefault();
        var state = InstanceState(cls);
        var hasBase = HasEmittedBase(cls);
        var hands = hasBase && HandedStarts.AreHandedBy(ModelFor(cls)?.GetDeclaredSymbol(cls) as INamedTypeSymbol);
        var starts = state.Select(member => (Member: member, Start: twin.StartOf(member.Slot, member.Declaration, member.TsType, hasBase)))
            .Select(started => started.Member.OfAnOverride || hands ? started : started with { Start = started.Start.Declared() }).ToList();
        c.Member(twin.Build(cls, starts.Select(started => started.Start).ToList(), hasBase, hasBase ? clause : null, first: null), cls);
        // The same members, each a class field JavaScript defines on the instance, with the constant it starts at or
        // before the constructor writes it, so no write reaches an accessor of its name (ClassBuilder.State). An override's
        // store is declared for TypeScript only: defined, it would be undefined once `super()` returned,
        // whatever the base's constructor had written to the property. So is every member a base's constructor is
        // handed (HandedStarts), which is written before `super()` returns.
        foreach (var (member, start) in starts)
        {
            if (member.OfAnOverride || hands) c.Field(member.Slot, member.TsType, null, member.Declaration, isDeclare: true);
            else if (start.DeclaredWith is { } constant) c.Field(member.Slot, member.TsType, constant, member.Declaration);
            else c.State(member.Slot, member.TsType, member.Declaration);
        }
    }

    /// <summary>One member of a plain class's instance state: the slot it lives in on each instance, what
    /// TypeScript reads it as, the C# that declares it, and whether it is the store of an override, which the
    /// base's constructor may write before the type's own starts it.</summary>
    private readonly record struct InstanceMember(string Slot, string TsType, SyntaxNode Declaration, bool OfAnOverride = false);

    /// <summary>
    /// What a plain class's constructor starts, in the order C# starts it (#571, #582): the primary
    /// constructor's parameters a member reads, which C# holds before anything runs, then each instance
    /// field, auto-property, store of a property that keeps one (<see cref="PropertyStore"/>), and
    /// field-like event, in declaration order, its initializer or its type's default. A field's and a
    /// property's alike: the property's was a class field with its initializer, which ran before every
    /// field's initializer the constructor wrote, and in a derived class after its base's constructor.
    /// </summary>
    private IReadOnlyList<InstanceMember> InstanceState(TypeDeclarationSyntax cls)
    {
        var state = new List<InstanceMember>();
        var model = ModelFor(cls);
        foreach (var parameter in cls.ParameterList?.Parameters ?? default)
            if (cls.HoldsParameter(parameter, model))
                state.Add(new(parameter.HeldSlot(model), DeclaredType(parameter.Type), parameter));
        foreach (var member in cls.TwinMembers())
        {
            if (member.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.StaticKeyword)
                || member.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.ConstKeyword)) continue;
            switch (member)
            {
                case FieldDeclarationSyntax field:
                    foreach (var variable in field.Declaration.Variables)
                        state.Add(new(variable.SlotOf(model), DeclaredType(field.Declaration.Type), variable));
                    break;
                case EventFieldDeclarationSyntax handler:
                    foreach (var variable in handler.Declaration.Variables)
                        state.Add(new(variable.Identifier.ValueText.ToCamelCase(), DeclaredType(handler.Declaration.Type), variable));
                    break;
                case PropertyDeclarationSyntax property when PropertyStore.SlotOf(property) is { } slot:
                    state.Add(new(slot, DeclaredType(property.Type), property, PropertyStore.KeepsAnOverridesStore(property)));
                    break;
            }
        }
        return state;
    }

    /// <summary>
    /// Whether <paramref name="method"/> reads <paramref name="parameter"/>. Asked of the model where
    /// there is one, since the name alone is a member's too (`this.ctx` beside a parameter `ctx`), and
    /// of the syntax otherwise: a name that is not a member access's, a binding's or an initializer's.
    /// A short name like `c` is a substring of nearly any body, so the text is never asked.
    /// </summary>
    private bool ReadsParameter(SyntaxNode method, ParameterSyntax parameter)
    {
        var name = parameter.Identifier.ValueText;
        var named = method.DescendantNodes().OfType<IdentifierNameSyntax>()
            .Where(id => id.Identifier.ValueText == name);
        if (ModelFor(method) is { } model && model.GetDeclaredSymbol(parameter) is { } symbol)
            return named.Any(id => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(id).Symbol, symbol));
        return named.Any(id => id.Parent switch
        {
            MemberAccessExpressionSyntax access => access.Expression == id,
            MemberBindingExpressionSyntax or NameColonSyntax or NameEqualsSyntax => false,
            _ => true,
        });
    }

    /// <summary>
    /// The name of the config object a constructor takes last: <c>props</c>, or <c>$props</c> where
    /// the constructor already binds <c>props</c>, which no C# binding and no renamed local function
    /// can be. Its parameters are asked, and every binding of the constructor <paramref name="inside"/>
    /// belongs to: its body shares the parameters' block, so a local `props` beside the parameter was
    /// "Identifier 'props' has already been declared".
    /// </summary>
    private static string ConfigParameter(IEnumerable<string> parameterNames, SyntaxNode? inside) =>
        parameterNames.Contains("props", StringComparer.Ordinal)
            || (inside is not null && LocalFunctionName.MemberDeclares(inside, "props"))
            ? "$props"
            : "props";


    /// <summary>
    /// The TS annotation for a declared type, asking the semantic model what KIND of thing it is
    /// before falling back to the name. The name alone is not enough for the two shapes that have
    /// no TypeScript twin to name: an enum (its runtime form is the member string) and an interface
    /// (the compiler emits no module for one, so importing the name asks for a file that does not
    /// exist — `Cannot find name 'ICodeLanguage'`).
    /// </summary>
    private string DeclaredType(TypeSyntax? type) => Recorded(DeclaredTypeOf(type), type);

    private string DeclaredTypeOf(TypeSyntax? type)
    {
        if (type is null) return "any";
        // Ask about the type ITSELF. `IThing?` is a NullableTypeSyntax WRAPPER: Roslyn answers
        // nothing about the wrapper, and the mapper answers "IThing | null" for it — which is not
        // the name, so nothing downstream could tell an echoed name from a translated one.
        var nullable = type is NullableTypeSyntax;
        var asked = nullable ? ((NullableTypeSyntax)type).ElementType : type;
        // Compare against the NORMALISED spelling: a generated signature writes
        // `global::Ns.Thing`, and comparing the mapper's output to the raw text would call every
        // qualified name "translated" and skip the enum/interface handling below.
        var askedName = NormalizeQualification(asked.ValueText());
        var mapped = Annotate(askedName);
        var echoed = mapped == askedName;

        // The model of the type's OWN file: an interface's default is written into a class declared
        // in another one (#414), and a model throws for a node outside its tree.
        var model = ModelFor(asked);
        var resolvedRaw = (model?.GetSymbolInfo(asked).Symbol as ITypeSymbol)
            ?? model?.GetTypeInfo(asked).Type;
        var resolved = resolvedRaw is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } lifted
            ? lifted.TypeArguments[0]
            : resolvedRaw;

        // A type parameter is named as its declaration names it: `@class` is declared `class$`, a name
        // TypeScript takes, and a parameter of that type said `class`, which it does not (#467).
        if (resolved is ITypeParameterSymbol typeParameter)
        {
            var named = typeParameter.Name.ToJsTypeParameter();
            return nullable ? OrNull(named) : named;
        }

        // A generic's TYPE ARGUMENTS are symbols here even when the string mapper already rewrote
        // the shape around them (`Action<IPainter>` → `(iPainter: IPainter) => void`). An interface
        // among them must answer the same `any` a bare interface parameter does, or the module
        // names something the runtime can export no value for — an interface has none. Asked of
        // the symbol, so there is no state to keep, evict, or share between compilations.
        //
        // AN ENUM among them needs the same repair for the same reason, and it is the same defect
        // one type kind along: the string mapper leaves the C# spelling, and the runtime exports no
        // `NavigableMove` — it mirrors a vocabulary enum as the `<Enum>Value` union, or as `number`
        // when it is [Flags]. `Action<NavigableMove>` emitted `(navigableMove: NavigableMove) =>
        // void`, which named nothing and failed the emitted module's own type check. It surfaced
        // only when a factory first took a delegate over a vocabulary enum (UI.Navigable, #251):
        // every earlier one took a primitive, and a BARE enum parameter had always gone down the
        // `core` switch below, which has answered this correctly all along.
        // NESTED, not just the outer generic's own arguments: `Action<IReadOnlyList<NavigableMove>>`
        // maps to `NavigableMove[]` before this runs, and the enum is one level further in than a
        // single pass over TypeArguments can see. Walking only the top level left that emitting the
        // C# spelling with no import — the exact defect this block exists to end, one nesting down.
        // And inside an array, echoed or not, since the mapper keeps an array's element as C# spells it:
        // `CodeCommand[]` named an enum no module exports, and the runtime's tsc refused the twin (#1064).
        if (resolved is IArrayTypeSymbol || !echoed && resolved is INamedTypeSymbol { TypeArguments.Length: > 0 })
            mapped = StandInsInside(mapped, resolved, _converter.UsedRuntimeTypes);

        // ...and at any depth: `IReadOnlyList<@class>` and `@class[]` mapped to `@class[]`, which
        // TypeScript cannot parse, and a parameter named like a global (`Math`) named the global.
        foreach (var parameter in TypeParametersIn(resolved))
        {
            var named = parameter.Name.ToJsTypeParameter();
            if (named == parameter.Name) continue;
            mapped = System.Text.RegularExpressions.Regex.Replace(mapped,
                $@"(?<![\w$.])@?{System.Text.RegularExpressions.Regex.Escape(parameter.Name)}(?![\w$])", named);
        }
        // A nested type inside an array or a generic is its twin too, echoed or not: the mapper
        // reduced `Outer.Inner[]` to `Inner[]`, which names nothing (#584).
        if (resolved is IArrayTypeSymbol or INamedTypeSymbol { TypeArguments.Length: > 0 })
            mapped = NestedTwinsInside(mapped, resolved, Annotated);
        // The runtime's builder inside an array or a generic, `StringBuilder[]` or `List<StringBuilder>`, is imported
        // as a bare one is, asked of the symbol too (Copilot on #1079).
        if (resolved is IArrayTypeSymbol or INamedTypeSymbol { TypeArguments.Length: > 0 } && NamesABuilder(resolved))
            _converter.UsedRuntimeTypes.Add("StringBuilder");

        var core = (echoed ? resolved : null) switch
        {
            // An enum crosses as its member STRING (or the number a [Flags] one combines into), an
            // interface as any, an exception as Error and a delegate as its function: TsStandIn.
            { } kind when TsStandIn.For(kind, _converter.UsedRuntimeTypes) is { } standIn => standIn,
            { TypeKind: TypeKind.TypeParameter } => resolved!.Name,
            // A nested type is its twin, named by its owner (#584).
            INamedTypeSymbol nested when nested.RenamedTwin() is { } twin => Annotated(nested, twin),
            // .NET's builder (utils/string-builder.ts), built through `$eq.text.stringBuilder` and named by a field
            // or a parameter that holds one: imported where a member names it (#1074). Asked of the symbol, so an
            // app's own `StringBuilder` stays the app's (Copilot on #1079).
            INamedTypeSymbol { Name: "StringBuilder" } builder
                when builder.ContainingNamespace?.ToDisplayString() == "System.Text" => RuntimeBuilder(),
            // A name nothing here can VERIFY is a name the module may not resolve. Annotating with
            // it trades a missing type for a broken one, so it stays open.
            null when echoed && !Resolvable(mapped) => "any",
            _ => mapped,
        };
        if (!nullable || core == "any") return core;
        return OrNull(core);
    }

    /// <summary>Whether <paramref name="type"/> is .NET's builder, or holds one as an array's element or a
    /// generic's argument, at any depth.</summary>
    private static bool NamesABuilder(ITypeSymbol? type) => type switch
    {
        IArrayTypeSymbol array => NamesABuilder(array.ElementType),
        INamedTypeSymbol { Name: "StringBuilder" } builder when builder.ContainingNamespace?.ToDisplayString() == "System.Text" => true,
        INamedTypeSymbol generic => generic.TypeArguments.Any(NamesABuilder),
        _ => false,
    };

    /// <summary>The runtime's builder named in an annotation, which the module imports from the runtime.</summary>
    private string RuntimeBuilder()
    {
        _converter.UsedRuntimeTypes.Add("StringBuilder");
        return "StringBuilder";
    }

    /// <summary>
    /// A nested type's twin named in an annotation, which the module imports as it imports any type
    /// an annotation names alone (#418), from the runtime where the runtime carries it.
    /// </summary>
    private string Annotated(INamedTypeSymbol nested, string twin)
    {
        (nested.IsRuntimeProvided() ? _converter.UsedRuntimeTypes : _converter.UsedAppTypes).Add(twin);
        return twin;
    }

    /// <summary>
    /// <paramref name="mapped"/> with each type inside <paramref name="resolved"/> (an array's element, a generic's arguments, to any
    /// depth) whose C# name names nothing in TypeScript written as what it crosses as (<see cref="TsStandIn"/>). The one rule a
    /// signature and a record's member both read: a record's <c>IReadOnlyList&lt;CodeAsk&gt;</c> was declared <c>CodeAsk[]</c>, a name no
    /// module exports, where a class's was its union (#2937).
    /// </summary>
    internal static string StandInsInside(string mapped, ITypeSymbol? resolved, ISet<string>? imports = null)
    {
        var inside = resolved switch
        {
            IArrayTypeSymbol array => Nested(array.ElementType),
            INamedTypeSymbol generic => generic.TypeArguments.SelectMany(Nested),
            _ => [],
        };
        foreach (var argument in inside)
        {
            // An exception and a delegate are the same defect two kinds along (TsStandIn):
            // `Action<Exception>` named an `Exception` no module defines.
            if (TsStandIn.Inside(argument, imports) is not { } crossesAs) continue;
            mapped = System.Text.RegularExpressions.Regex.Replace(
                mapped, $@"\b{System.Text.RegularExpressions.Regex.Escape(argument.Name)}\b", crossesAs.Replace("$", "$$"));
        }
        return mapped;
    }

    /// <summary>
    /// <paramref name="mapped"/> with each nested type inside <paramref name="resolved"/> (an array's
    /// element, a generic's arguments, to any depth) written as its twin (<c>Outer$Inner</c>), where the
    /// mapper had left the simple name it reduces every qualified one to (#584). Each name is taken in
    /// the order the type spells its parts, which the mapper keeps, so <c>Dictionary&lt;A.Inner,
    /// B.Inner&gt;</c> names two twins, and a top-level <c>Inner</c> beside a nested one keeps its own.
    /// </summary>
    internal static string NestedTwinsInside(string mapped, ITypeSymbol? resolved,
        Func<INamedTypeSymbol, string, string>? named = null)
    {
        var from = 0;
        foreach (var part in Parts(resolved))
        {
            var at = new System.Text.RegularExpressions.Regex(
                $@"(?<![\w$]){System.Text.RegularExpressions.Regex.Escape(part.Name)}(?![\w$])").Match(mapped, from);
            if (!at.Success) continue;
            var twin = part.RenamedTwin() is { } nested ? named?.Invoke(part, nested) ?? nested : part.Name;
            mapped = mapped[..at.Index] + twin + mapped[(at.Index + at.Length)..];
            from = at.Index + twin.Length;
        }
        return mapped;

        static IEnumerable<INamedTypeSymbol> Parts(ITypeSymbol? type) => type switch
        {
            IArrayTypeSymbol array => Parts(array.ElementType),
            INamedTypeSymbol generic => generic.TypeArguments.SelectMany(Parts).Prepend(generic),
            _ => [],
        };
    }

    /// <summary>
    /// <paramref name="type"/> or null. A function type is PARENTHESISED before the union, or the
    /// `| null` binds to its RETURN: `(e: Edit) => void | null` says the handler may return null, not
    /// that the handler itself may be absent. Every emitter writes a nullable union through here: the
    /// record path wrote its own, and a record's `Func&lt;int, string&gt;? foldLabel` came out a
    /// function that returns null rather than a function that may be missing.
    /// </summary>
    internal static string OrNull(string type) => Or(type, "null");

    /// <summary><paramref name="type"/> or <paramref name="other"/>, a function type in its parentheses (<see cref="OrNull"/>).</summary>
    private static string Or(string type, string other) => type.Contains("=>") ? $"({type}) | {other}" : $"{type} | {other}";

    /// <summary>The type parameters <paramref name="type"/> names, to any depth: in its type
    /// arguments and in an array's element.</summary>
    private static IEnumerable<ITypeParameterSymbol> TypeParametersIn(ITypeSymbol? type) => type switch
    {
        ITypeParameterSymbol parameter => [parameter],
        IArrayTypeSymbol array => TypeParametersIn(array.ElementType),
        INamedTypeSymbol { TypeArguments.Length: > 0 } generic => generic.TypeArguments.SelectMany(TypeParametersIn).Distinct<ITypeParameterSymbol>(SymbolEqualityComparer.Default),
        _ => [],
    };

    /// <summary>
    /// A type and every type argument BELOW it, to any depth — `IReadOnlyList&lt;NavigableMove&gt;`
    /// yields itself and the enum inside it. What the rewrite above needs, because the string
    /// mapper has already flattened the shape (`NavigableMove[]`) and only the NAME inside it is
    /// still the C# one.
    /// </summary>
    private static IEnumerable<ITypeSymbol> Nested(ITypeSymbol type)
    {
        // An array's element is one level further in, as a generic's argument is (#1064).
        if (type is IArrayTypeSymbol array)
        {
            foreach (var inner in Nested(array.ElementType)) yield return inner;
            yield break;
        }
        yield return type;
        if (type is not INamedTypeSymbol { TypeArguments.Length: > 0 } generic) yield break;
        foreach (var argument in generic.TypeArguments)
            foreach (var inner in Nested(argument))
                yield return inner;
    }

    /// <summary>
    /// What a non-flags VOCABULARY enum is called on the other side, or null when the enum is an
    /// app's own, the one question every emission path asks (TsStandIn). The runtime mirrors every
    /// vocabulary enum as a string union named <c>&lt;Enum&gt;Value</c>, and declaring that union
    /// instead of a bare <c>string</c> is what lets a component FORWARD its own enum property into a
    /// vocabulary slot: `string` is wider than the slot, so the twin stopped compiling the first time
    /// a component passed one on (a rail's alignment, straight into a Column's `main`). Comparing
    /// against enum MEMBERS never needed it, which is why it took this long to surface.
    /// <para>
    /// An APP's own enum has no union in the runtime — it crosses as its member string, which is
    /// exactly what it is.
    /// </para>
    /// <para>
    /// Only an enum the runtime writes a union for is named by one (#2203): a top-level enum, as
    /// <c>EnumUnionsTsGenerator.UnionsIn</c> chooses them. A nested enum is its owner's and has no union, and a
    /// <c>file</c> enum's name is no TypeScript name, so each crosses as the member string it is: a private
    /// <c>Kind</c> nested in a sheet's class was annotated and imported as a <c>$KindValue</c> nothing declares,
    /// which the runtime's type check refused.
    /// </para>
    /// </summary>
    internal static string? VocabularyUnionFor(ITypeSymbol type) =>
        type.IsVocabulary() && type is INamedTypeSymbol { ContainingType: null, IsFileLocal: false }
            ? UnionName(type.Name)
            : null;

    /// <summary>
    /// The name a module imports a vocabulary enum's union by: <c>$DensityValue</c> for <c>Density</c>.
    /// The <c>$</c> is a character C# cannot spell, so no type an app or the vocabulary declares ever
    /// meets it. Named <c>DensityValue</c>, an app's own <c>record DensityValue</c> was taken for the union
    /// and imported from the runtime, which has no such value, and the page did not load (#1427). The
    /// runtime's own code keeps the plain name; <c>enums.generated.ts</c> exports each union under both.
    /// </summary>
    internal static string UnionName(string enumName) => $"${enumName}Value";

    /// <summary>
    /// The union names the emitted TEXT mentions, verified against the vocabulary. They exist only
    /// in the TypeScript — no scan of the C# syntax could have found them — and an annotation
    /// naming something the module never imported is a broken type, not a missing one.
    /// </summary>
    internal static void SeedEnumUnions(string emitted, Compilation? compilation, HashSet<string> runtimeProvided)
    {
        if (compilation is null) return;
        // Only the `$` name: a name C# can spell is a type of the app's or the vocabulary's own (#1427).
        foreach (System.Text.RegularExpressions.Match match in
                 System.Text.RegularExpressions.Regex.Matches(emitted, @"(?<![\w$])\$([A-Z][A-Za-z0-9]*)Value(?![\w$])"))
        {
            var name = match.Groups[1].Value;
            if (VocabularyEnum(compilation, name) is not null)
                runtimeProvided.Add(UnionName(name));
        }
    }

    /// <summary>
    /// The same rule asked by NAME: a component knows its enums as names rather than symbols, so
    /// the question goes to the compilation — does the vocabulary declare an enum called this? A
    /// [Flags] enum answers <c>number</c> here as it does on the symbol path: its runtime value IS
    /// a number, and calling it a string was a latent lie this pass found.
    /// </summary>
    private string VocabularyEnumUnion(string name)
    {
        var symbol = _semanticModel is null ? null : VocabularyEnum(_semanticModel.Compilation, name);
        if (symbol is null) return "string";
        return IsFlags(symbol) ? "number" : Union(name);
    }

    /// <summary>The union's name, registered so it travels with the module — an annotation naming
    /// something the file never imported is a broken type, not a missing one.</summary>
    private string Union(string enumName)
    {
        _converter.UsedRuntimeTypes.Add(UnionName(enumName));
        return UnionName(enumName);
    }

    /// <summary>The vocabulary enum called <paramref name="name"/>, looked for in every namespace whose
    /// enums the runtime mirrors as string unions — or null when no vocabulary declares one.</summary>
    private static INamedTypeSymbol? VocabularyEnum(Compilation compilation, string name)
    {
        foreach (var ns in RuntimeProvidedTypeScanner.VocabularyNamespaces)
        {
            if (compilation.GetTypeByMetadataName($"{ns}.{name}") is { TypeKind: TypeKind.Enum } symbol)
                return symbol;
        }
        return null;
    }

    /// <summary>A [Flags] enum is a SET of members, and a set of members is a number.</summary>
    private static bool IsFlags(ITypeSymbol type) =>
        type.GetAttributes().Any(a => a.AttributeClass?.Name == "FlagsAttribute");

    /// <summary>The base CLASS of a declaration, or null. An interface in the base list is not one,
    /// and a generic base loses its arguments — TypeScript needs none of them to extend. An exception
    /// class of the app's over one of .NET's, which has no twin, extends the runtime's exception base
    /// (<see cref="Eq.ExceptionBase"/>, #611), and a class over one of .NET's that gives it nothing, an event's
    /// <c>EventArgs</c>, extends none (<see cref="TwinBase.GivesNothing"/>, #3099).</summary>
    private string? BaseClassOf(TypeDeclarationSyntax cls)
    {
        if (cls.BaseList is null || cls is InterfaceDeclarationSyntax) return null;
        foreach (var entry in cls.BaseList.Types)
        {
            // Named as its twin: a namespace in the spelling is no name the module has (#479).
            var candidate = entry.Type.TwinTypeName(_semanticModel);
            var resolved = _semanticModel?.GetSymbolInfo(entry.Type).Symbol as INamedTypeSymbol;
            if (resolved is not null && ExceptionTypes.Is(resolved) && !ExceptionTypes.HasTwin(resolved))
                return Eq.ExceptionBase;
            if (resolved is { TypeKind: TypeKind.Class } && TwinBase.GivesNothing(resolved)) return null;
            if (resolved is not null ? resolved.TypeKind == TypeKind.Class : Resolvable(candidate))
                return candidate;
        }
        return null;
    }

    /// <summary>
    /// Whether the class's base comes through the runtime rather than from a sibling module. A HAND-WRITTEN twin of
    /// the visual vocabulary (a table's axis, <c>TableSpans</c>) always does: the first such base was imported from
    /// <c>./TableSpans</c>, a module nobody writes, and the runtime failed to build. A twin the runtime transpiles
    /// (<c>[TwinIsTranspiled]</c>, <c>GestureRecognizer</c>) is a sibling of the runtime's own modules, and comes through
    /// the runtime to every other one, an app's recognizer among them: the mark says how the twin is written, and
    /// where the module that extends it lives says where it is imported from (#1993).
    /// </summary>
    private bool BaseComesThroughTheRuntime(TypeDeclarationSyntax cls)
    {
        if (cls.BaseList is null || _semanticModel is null) return false;
        foreach (var entry in cls.BaseList.Types)
        {
            if (_semanticModel.GetSymbolInfo(entry.Type).Symbol is not INamedTypeSymbol { TypeKind: TypeKind.Class } resolved)
                continue;
            if (!resolved.IsVocabulary()) return false;
            // Hand-written: through the runtime, always. Transpiled, by its namespace (the code editor's engine,
            // `CurlyBraceLanguage`) or by its mark: a sibling of the runtime's own modules, and the runtime's to any other.
            if (!resolved.IsTranspiledRuntime()
                && !resolved.GetAttributes().Any(a => a.AttributeClass?.Name == "TwinIsTranspiledAttribute"))
                return true;
            return _semanticModel.GetDeclaredSymbol(cls) is not INamedTypeSymbol { } self || !self.IsRuntimeProvided();
        }
        return false;
    }

    /// <summary>Whether the class extends one this compilation EMITS — an interface in the base
    /// list is not a base class, and calling super() for one would call Object's.</summary>
    private bool HasEmittedBase(TypeDeclarationSyntax cls) => BaseClassOf(cls) is not null;

    /// <summary>Whether the per-app scan knows this name became one of the app's OWN modules — the
    /// only kind a <c>./Name</c> import may point at.</summary>
    private bool IsAppModule(string name) => _dependencyResolver?.IsModule(name) == true || Referenced.IsModule(name, _converter.WrittenTwins);

    /// <summary>
    /// Whether the module being written names a type the build writes a module for, under a name .NET
    /// also uses. Such a name is both at once in an app that declares a class <c>Math</c> and calls
    /// <c>System.Math</c> from another file, and only the symbol tells which one a file means: taken by
    /// the name, the file that calls <c>System.Math</c> imported the app's <c>Math</c>, which hides
    /// JavaScript's own inside that module (#888). A type of a referenced project is known by symbol
    /// already (<see cref="Referenced"/>), and so is a name the conversion itself wrote for a type of
    /// the app: an extension call reduced to <c>Math.twice(2)</c> names no <c>Math</c> in the source
    /// at all, so no identifier of it can be asked. With no model to ask, the scan's word is all
    /// there is.
    /// </summary>
    private bool NamesAppType(string name, SyntaxNode? scope)
    {
        if (Referenced.IsModule(name, _converter.WrittenTwins)) return true;
        if (_dependencyResolver?.IsModule(name) != true) return false;
        if (_converter.UsedAppTypes.Contains(name)) return true;
        if (_semanticModel is not { } model || scope is null || scope.SyntaxTree != model.SyntaxTree) return true;
        return scope.DescendantNodes().OfType<SimpleNameSyntax>()
            .Where(named => named.Identifier.ValueText == name)
            .Any(named => model.GetSymbolInfo(named).Symbol is INamedTypeSymbol { DeclaringSyntaxReferences.Length: > 0 });
    }

    /// <summary>What the module being written names of the projects the app references: a type of
    /// one is a sibling module too, where a symbol of this module names it (#624). The compiler sets
    /// it for each module, and a build with no referenced project leaves it naming none.</summary>
    internal Services.ReferencedNames Referenced { get; set; } = Services.ReferencedNames.None;
    /// <summary>Each twin the module's writers wrote, by its symbol (#830): what its sibling imports mean.</summary>
    internal WrittenTwins WrittenTwins => _converter.WrittenTwins;

    /// <summary>
    /// <paramref name="ts"/>, the annotation of a declaration of <paramref name="declared"/>, recorded as a
    /// write of each type of the source it names (#830). Nothing is written, and nothing recorded, where the
    /// module is JavaScript.
    /// </summary>
    private string Recorded(string ts, TypeSyntax? declared)
    {
        if (TypeAnnotations && declared is not null && ModelFor(declared) is { } model)
            _converter.WrittenTwins.Wrote(model.GetSymbolInfo(declared).Symbol as ITypeSymbol ?? model.GetTypeInfo(declared).Type, ts);
        return ts;
    }

    /// <summary>
    /// The net under every fence (#584): a twin this module would import that the build writes no
    /// module for, because the type sits inside one that never crosses, reaches the browser as a name
    /// nothing declares. The fences say EQ2010 where an expression names the type; a path that meets
    /// none (a field's zero, a name a later strategy introduces) arrives here, where every reference a
    /// module makes is imported, and is said at the declaration that holds it.
    /// </summary>
    private bool ReportIfKeptOut(string name, SyntaxNode? at)
    {
        if (at is null || (_dependencyResolver?.IsKeptOut(name) != true && !Referenced.IsKeptOut(name, _converter.WrittenTwins))) return false;
        // A fence that refused it where the code named it said it there already.
        if (!_converter.RefusedTwins.Contains(name))
            _converter.Report(at, ConversionSeverity.Error, "EQ2010",
                CodeGen.Extensions.HostOnlySymbolExtensions.KeptOutMessage(name.Replace('$', '.')));
        return true;
    }

    /// <summary>Whether <paramref name="emitted"/> names <paramref name="name"/> as a whole
    /// identifier outside string literals. Lookarounds rather than <c>\b</c>: a twin's name can hold a
    /// <c>$</c>.</summary>
    internal static bool NamedIn(string emitted, string name) =>
        System.Text.RegularExpressions.Regex.IsMatch(WithoutStrings(emitted),
            $@"(?<![\w$]){System.Text.RegularExpressions.Regex.Escape(name)}(?![\w$])");

    /// <summary>Replaces the literal text of single-, double- and backtick-quoted strings with spaces,
    /// leaving template interpolation holes (<c>${…}</c>) intact, so a string literal never counts as a
    /// type or identifier reference.</summary>
    internal static string WithoutStrings(string emitted)
    {
        var chars = emitted.ToCharArray();
        BlankRange(chars, 0, chars.Length);
        return new string(chars);

        static void BlankRange(char[] chars, int start, int end)
        {
            for (var i = start; i < end; i++)
            {
                var c = chars[i];
                if (c is '\'' or '"')
                {
                    for (i++; i < end && chars[i] != c; i++)
                    {
                        if (chars[i] == '\\' && i + 1 < end) { chars[i] = ' '; i++; }
                        chars[i] = ' ';
                    }
                }
                else if (c == '`')
                {
                    for (i++; i < end && chars[i] != '`'; i++)
                    {
                        if (chars[i] == '\\' && i + 1 < end) { chars[i] = ' '; i++; chars[i] = ' '; continue; }
                        if (chars[i] == '$' && i + 1 < end && chars[i + 1] == '{')
                        {
                            var holeStart = i + 2;
                            var depth = 1;
                            for (i = holeStart; i < end && depth > 0; i++)
                            {
                                if (chars[i] is '\'' or '"' or '`')
                                {
                                    var q = chars[i];
                                    for (i++; i < end && chars[i] != q; i++)
                                        if (chars[i] == '\\') i++;
                                }
                                else if (chars[i] == '{') depth++;
                                else if (chars[i] == '}') depth--;
                            }
                            i--;
                            BlankRange(chars, holeStart, i);
                            continue;
                        }
                        chars[i] = ' ';
                    }
                }
            }
        }
    }

    /// <summary>Whether the per-app scan knows this name at all: one of the app's own modules, or a
    /// type the app declares <c>[RuntimeProvided]</c>, which the runtime exports instead.</summary>
    private bool Resolvable(string name) =>
        IsAppModule(name) || _dependencyResolver?.GetRuntimeProvidedTypes().Contains(name) == true;

    /// <summary>
    /// What a class's module asks whether a name it imports became a module: the per-app scan when the
    /// build has one, and otherwise the same rules over the compilation in hand, as a record's module
    /// already asks. A class compiled with no scan (<c>CompileSource</c>, the playground, the runtime's
    /// own transpiled modules) imported none of the app types it names besides its base, so a
    /// parameter's type and the target of a downcast were names nothing defined (#1303). The scan is
    /// made once per compilation, since every class of one compile shares it.
    /// </summary>
    private ComponentDependencyResolver? ModulesFor(SemanticModel? semanticModel)
    {
        if (_dependencyResolver is not null) return _dependencyResolver;
        if (semanticModel?.Compilation is not { } compilation) return null;
        if (_scanOfTheCompilation is not { } scan || !ReferenceEquals(scan.Compilation, compilation))
            _scanOfTheCompilation = scan = (compilation, ComponentDependencyResolver.From(compilation));
        return scan.Modules;
    }

    public string EmitPlainClassModule(ClassDeclarationSyntax cls, SemanticModel? semanticModel) =>
        EmitClassModule(cls, semanticModel, asStatic: false);

    public string EmitStaticHelperModule(TypeDeclarationSyntax cls, SemanticModel? semanticModel) =>
        EmitClassModule(cls, semanticModel, asStatic: true);

    /// <summary>
    /// The module of ONE member of a static class that crosses as functions (<see cref="StaticFunctions"/>, #2196):
    /// <c>export function Class$method(…) { … }</c>, or <c>export const Class$name = …;</c> for a constant. It imports
    /// what that member names and nothing the rest of its class does, so a page that calls one factory of the
    /// declarative surface reaches that factory alone. The class around it is gone: a call to the method is the call
    /// of the function, which every call and method group the model binds to it writes (<see cref="StaticFunctions.Reach"/>).
    /// </summary>
    /// <param name="name">The function's name, which is its module's (<see cref="StaticFunctions.FunctionName"/>).</param>
    /// <param name="member">The method, or the declarator of the constant.</param>
    /// <param name="semanticModel">The model of the member's file.</param>
    public string EmitStaticFunctionModule(string name, SyntaxNode member, SemanticModel? semanticModel)
    {
        BeginModule(semanticModel, name);
        var owner = member.Ancestors().OfType<ClassDeclarationSyntax>().First();
        _converter.SetCurrentClass(owner.TwinTypeName());
        var builder = new TypeScriptCodeBuilder { TypeAnnotations = TypeAnnotations, Layout = _converter.Layout };
        switch (member)
        {
            case MethodDeclarationSyntax method:
                if (Lowering.Method(method, asStatic: true, DeclaredType, returns: TupleReturn, function: name) is { } function)
                    builder.Declare(function with { Origin = new JsOrigin(method) });
                break;
            case VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax declaration } constant:
                var value = constant.Initializer is { } given ? StaticValue(given, declaration.Type) : DefaultOf(declaration.Type);
                builder.Declare(JsClassMember.Field("export const ", name, Annotation(DeclaredType(declaration.Type)), value)
                    with { Origin = new JsOrigin(constant) });
                break;
        }
        var emitted = builder.ToString();
        // The mappings were recorded against the module's own text, as a class module's are.
        _builder = builder;

        // What the member names: the runtime's types the scan and the conversion found, the enum unions, the value
        // types .NET names, and then the app's and the referenced projects' modules, each only where the text
        // names it. A class module imports what its whole class names, which is what this is for.
        var core = new HashSet<string>(_converter.UsedHelpers);
        var runtimeProvided = new HashSet<string>();
        var referencedEnums = new HashSet<string>();
        var hostOnlyInSignatures = new Dictionary<string, SyntaxNode>();
        if (semanticModel != null)
            Services.RuntimeProvidedTypeScanner.Collect(member, semanticModel, asComponent: false, runtimeProvided,
                referencedEnums, appTypes: null, hostOnly: hostOnlyInSignatures);
        if (_dependencyResolver != null && (semanticModel == null || _converter.ProjectCompilation is null))
            runtimeProvided.UnionWith(_dependencyResolver.GetRuntimeProvidedTypes());
        runtimeProvided.UnionWith(_converter.UsedRuntimeTypes);
        foreach (var (named, at) in hostOnlyInSignatures)
            _converter.Report(at, ConversionSeverity.Error, "EQ2010", CodeGen.Extensions.HostOnlySymbolExtensions.Message(named));
        runtimeProvided.Remove(name);
        SeedEnumUnions(emitted, semanticModel?.Compilation, runtimeProvided);
        foreach (var compat in RuntimeValueTypes) runtimeProvided.Add(compat);
        runtimeProvided.Add(Eq.Import);
        runtimeProvided.RemoveWhere(referenced => !NamedIn(emitted, referenced));
        core.UnionWith(runtimeProvided);
        var imports = new List<JsImport>();
        if (core.Count > 0) imports.AddRange(RuntimeImportsOf(core.ToList(), member));
        foreach (var t in CollectComponentTypesFromNode(member, asComponent: false, new HashSet<string> { name })
                     .Concat(_converter.UsedAppTypes).Distinct().OrderBy(x => x, StringComparer.Ordinal))
        {
            var ct = t.Trim().TrimEnd('?');
            if (ct.Contains('<')) ct = ct.Split('<')[0];
            if (ct.Contains('.')) ct = ct.Substring(ct.LastIndexOf('.') + 1);
            if (string.IsNullOrEmpty(ct) || ct == name || ct == "HtmlNode"
                || NonImportableTypes.Contains(ct) && !NamesAppType(ct, member)) continue;
            if (runtimeProvided.Contains(ct) || referencedEnums.Contains(ct)) continue;
            if (NamedIn(emitted, ct)
                && (_dependencyResolver?.IsModule(ct) == true
                    || _dependencyResolver is null && ModulesFor(semanticModel)?.IsModule(ct) == true
                    || Referenced.IsModule(ct, _converter.WrittenTwins)))
                imports.Add(new JsImport([ct], $"./{ct}"));
            else if (!Referenced.IsModule(ct, _converter.WrittenTwins)) ReportIfKeptOut(ct, member);
        }
        var module = Answering(new JsModule(imports, builder.ToString()), name, member);
        builder.ShiftMappings(JsModuleWriter.BodyLine(module));
        return JsModuleWriter.Write(module);
    }

    /// <summary>
    /// An interface's twin (#1878): a module holding <c>export interface</c>, each member under the name the twin of a class
    /// implementing it gives it and with the type an annotation writes, <c>readonly</c> where the property has no setter,
    /// so a type parameter's constraint can name it (<c>T extends IShaped</c>). Beside it a value of the same name, as a
    /// union's alias module holds one, so a plain import resolves whether or not the bundler elides it, with
    /// <c>isolatedModules</c> on; plain JavaScript writes the value alone. Its imports are what its text names, read as
    /// the class module reads them. Which interface gets one is <see cref="InterfaceTwin.CanBeWritten(InterfaceDeclarationSyntax)"/>.
    /// </summary>
    public string EmitInterfaceModule(InterfaceDeclarationSyntax face, SemanticModel? semanticModel)
    {
        var name = face.TwinTypeName();
        BeginModule(semanticModel, name);
        if (!TypeAnnotations) return $"export const {name} = undefined;\n";

        var body = new System.Text.StringBuilder($"export interface {name} {{\n");
        foreach (var member in face.Members)
        {
            if (member is PropertyDeclarationSyntax property)
            {
                var settable = property.AccessorList!.Accessors.Any(accessor =>
                    accessor.Keyword.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.SetKeyword)
                    || accessor.Keyword.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.InitKeyword));
                body.Append($"    {(settable ? "" : "readonly ")}{property.Identifier.ValueText.ToCamelCase()}: {DeclaredType(property.Type)};\n");
            }
            else if (member is MethodDeclarationSyntax method)
            {
                var (head, returns) = MethodSignature(method);
                body.Append($"    {head}: {returns};\n");
            }
        }
        body.Append("}\n\n");
        body.Append($"export const {name} = undefined;\n");
        var emitted = body.ToString();

        // What the members' types name, as the class module takes it: the runtime's types the scan and the conversion
        // found, the value types .NET names, the vocabulary's enum unions, then the app's and its referenced projects'
        // modules, each only where the text names it.
        var runtimeProvided = new HashSet<string>(_converter.UsedRuntimeTypes, StringComparer.Ordinal);
        var referencedEnums = new HashSet<string>(StringComparer.Ordinal);
        if (semanticModel != null)
            Services.RuntimeProvidedTypeScanner.Collect(face, semanticModel, asComponent: false, runtimeProvided, referencedEnums);
        runtimeProvided.Add(Decimal);
        runtimeProvided.UnionWith(RuntimeValueTypes);
        SeedEnumUnions(emitted, semanticModel?.Compilation, runtimeProvided);
        runtimeProvided.Remove(name);
        runtimeProvided.RemoveWhere(referenced => !NamedIn(emitted, referenced));
        var imports = new List<JsImport>();
        if (runtimeProvided.Count > 0)
            imports.AddRange(RuntimeImportsOf(runtimeProvided.OrderBy(n => n, StringComparer.Ordinal).ToList(), face));
        foreach (var t in CollectComponentTypesFromNode(face, asComponent: false, new HashSet<string> { name })
                     .Concat(_converter.UsedAppTypes).Distinct().OrderBy(x => x, StringComparer.Ordinal))
        {
            var ct = t.Trim().TrimEnd('?');
            if (ct.Contains('<')) ct = ct.Split('<')[0];
            if (ct.Contains('.')) ct = ct.Substring(ct.LastIndexOf('.') + 1);
            if (string.IsNullOrEmpty(ct) || ct == name || runtimeProvided.Contains(ct) || referencedEnums.Contains(ct)
                || !NamedIn(emitted, ct))
                continue;
            if (_dependencyResolver?.IsModule(ct) == true
                || _dependencyResolver is null && ModulesFor(semanticModel)?.IsModule(ct) == true
                || Referenced.IsModule(ct, _converter.WrittenTwins))
                imports.Add(new JsImport([ct], $"./{ct}"));
        }
        return JsModuleWriter.Write(new JsModule(imports, emitted));
    }

    private string EmitClassModule(TypeDeclarationSyntax cls, SemanticModel? semanticModel, bool asStatic)
    {
        // Its twin's name, its owners' and its own (#584): a nested class is a module of its own too.
        var name = cls.TwinTypeName();
        BeginModule(semanticModel, name);
        TwinOwnMembers.RefuseKeptOnTheServer(cls, semanticModel, _converter);
        TwinBase.RefuseOneWithNoTwin(cls, semanticModel, _converter);
        DefaultText.RefuseANameNotHeld(cls, semanticModel, _converter);

        // The BASE class travels. Dropping it is how `CSharpLanguage : CurlyBraceLanguage` came out
        // as an empty class that answered "tokenize is not a function" — from very far away from the
        // declaration that lost it.
        var builder = new TypeScriptCodeBuilder { TypeAnnotations = TypeAnnotations, Layout = _converter.Layout };
        var baseOf = BaseClassOf(cls);
        // The base is a write of the type it names (#830).
        if (_semanticModel?.GetDeclaredSymbol(cls) is INamedTypeSymbol { BaseType: { } plainBase })
            _converter.WrittenTwins.WroteBase(plainBase, baseOf);
        builder.Class(name, baseOf, c =>
            {
                // An exception class of the app's says the .NET types it is, which the runtime's base
                // reads off the class an exception is constructed as, for a typed catch (#611).
                if (!asStatic && semanticModel?.GetDeclaredSymbol(cls) is INamedTypeSymbol self && ExceptionTypes.HasTwin(self))
                    c.Field("$types", null, JsExprWriter.Write(ExceptionTypes.TypesOf(self)), cls, isStatic: true);
                // Each interface typed Equals the class answers, to the method answering it, which holds a name
                // of its own on the twin: what a call through the interface, a collection of the type and generic
                // code ask, by the contract (utils/key-equality.ts).
                if (!asStatic && semanticModel?.GetDeclaredSymbol(cls) is INamedTypeSymbol equatable
                    && Strategies.ElementEquality.ContractMap(equatable) is { } contracts)
                {
                    c.Field("$equatable", null, contracts, cls, isStatic: true);
                    if (_converter.ContractTests(equatable) is { } tests) c.Field("$equatableBy", null, tests, cls, isStatic: true);
                }
                // The interfaces a type test can ask of its values, which JavaScript cannot (#1464).
                if (!asStatic && semanticModel?.GetDeclaredSymbol(cls) is INamedTypeSymbol implementing
                    && Strategies.InterfaceTests.DeclaredBy(implementing) is { } interfaces)
                    c.Field("$interfaces", null, JsExprWriter.Write(interfaces), cls, isStatic: true);
                EmitStaticMembers(cls, c, asStatic);
                if (!asStatic) EmitInheritedDefaults(cls, c);
                // A class that never says what its text is writes its full name, as Object.ToString
                // does: the twin wrote JavaScript's `[object Object]` (#570).
                if (!asStatic && semanticModel?.GetDeclaredSymbol(cls) is INamedTypeSymbol declared
                    && DefaultText.Of(declared) is { } fullName)
                    c.Member(JsClassMember.Method("", "toString", "", "", TypeAnnotations ? ": string" : "",
                        JsStatement.Block([JsStatement.Return(JsExpr.Literal(JsStringLiteral.Quote(fullName)))])), cls);
                // What `base.ToString()` answers of it, where the class or a base of it writes one (#2985).
                if (!asStatic && semanticModel?.GetDeclaredSymbol(cls) is INamedTypeSymbol named
                    && DefaultText.NameAsked(named) is { } asked)
                    c.Member(JsClassMember.Method("", DefaultText.NameMember, "", "", TypeAnnotations ? ": string" : "",
                        JsStatement.Block([JsStatement.Return(JsExpr.Literal(JsStringLiteral.Quote(asked)))])), cls);
            },
            // A static class has no instance, and TypeScript refuses a static member that reads its class's type
            // parameters (TS2302), so a static generic class declares none (#1855): ErasedTypeParameters below.
            typeParameters: ClosedStatics.KeepsPerClosure(cls) ? [] : cls.TwinTypeParameters(ConstraintType),
            isAbstract: cls.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.AbstractKeyword));
        var emitted = builder.ToString();
        // This module used a LOCAL builder, so the mappings it recorded never reached
        // GetLastMappings — which is why a static helper (an app's frame, say) shipped
        // with no source map while every component beside it had one: the error overlay could
        // walk a page's frame back to C# and had to stop dead on a helper's.
        _builder = builder;

        // Imports: $eq (if used) + runtime-provided references (the same semantic routing components
        // get — a static helper composing the shared vocabulary/library imports it from the runtime)
        // + any record/component/static-helper this class references as per-app modules.
        var imports = new List<JsImport>();
        var core = new HashSet<string>(_converter.UsedHelpers);
        var runtimeProvided = new HashSet<string>();
        var referencedEnums = new HashSet<string>();
        var hostOnlyInSignatures = new Dictionary<string, SyntaxNode>();
        var inheritedDefaults = asStatic ? [] : InheritedDeclarations(cls).ToList();
        if (semanticModel != null)
        {
            foreach (var written in InterfaceStatics.Written(cls))
                Services.RuntimeProvidedTypeScanner.Collect(written, semanticModel, asComponent: false, runtimeProvided,
                    referencedEnums, appTypes: null, hostOnly: hostOnlyInSignatures);
            // The defaults the class takes from its interfaces (#414) name types the class never does.
            foreach (var inherited in inheritedDefaults)
                if (ModelFor(inherited) is { } inheritedModel)
                    Services.RuntimeProvidedTypeScanner.Collect(inherited, inheritedModel, asComponent: false, runtimeProvided,
                        referencedEnums, appTypes: null, hostOnly: hostOnlyInSignatures);
        }
        // A class with no model, and one in a host with no project's compilation, whose model is of this
        // file alone and binds no [RuntimeProvided] type of another: the scan of the resolver answers, as it
        // does for a component. What the module does not name is taken out below.
        if (_dependencyResolver != null && (semanticModel == null || _converter.ProjectCompilation is null))
            runtimeProvided.UnionWith(_dependencyResolver.GetRuntimeProvidedTypes());
        // Names the CONVERSION introduced that the runtime provides — a reduced extension call sent
        // home (`VisualNodeExtensions.centered(node)`). The scanner above walks SYNTAX, and the home
        // appears in none: the call is written on the receiver. `UsedAppTypes` is merged below for
        // the app-declared half of exactly this; this is the runtime-provided half, and without it a
        // helper emitted the qualified call with no import and died on "is not defined" at load.
        // Measured on `public static VisualNode Boxed() => new Text("x").Centered();`.
        runtimeProvided.UnionWith(_converter.UsedRuntimeTypes);
        // A TYPE POSITION is the eighth way to name a host-only symbol and the one no expression
        // strategy can reach: `public Matrix2D Placement { get; init; }` on a component compiled,
        // emitted `import { Matrix2D } from "@equantic/runtime"`, and took the page down at
        // hydration. Measured. The scanner keeps the name out of the import list; this is where it
        // gets said, in the same words the other seven use.
        foreach (var (named, at) in hostOnlyInSignatures)
            _converter.Report(at, ConversionSeverity.Error, "EQ2010",
                CodeGen.Extensions.HostOnlySymbolExtensions.Message(named));
        runtimeProvided.Remove(name);
        // The BASE class never comes through the aggregator. `extends` dereferences while the module
        // is EVALUATING, and the library's modules import each other through one barrel — so the
        // aggregator's binding is still undefined and the class fails to define at all. A method
        // body is fine through it (it dereferences when called); a base class is not.
        var baseName = BaseClassOf(cls);
        // …unless it comes through the runtime: a HAND-WRITTEN twin of the vocabulary, which the runtime's own modules
        // define before any transpiled module evaluates, and a twin the runtime transpiles extended by any module but
        // the runtime's own, an app's recognizer among them. For either, `./Base` names a module nobody writes.
        var baseThroughTheRuntime = baseName is not null && BaseComesThroughTheRuntime(cls);
        if (baseName is not null && !baseThroughTheRuntime) runtimeProvided.Remove(baseName);
        if (baseThroughTheRuntime) runtimeProvided.Add(baseName!);
        // The runtime's exception base is reached through `$eq`, which the module imports, and is no
        // module of its own (#611).
        if (baseName == Eq.ExceptionBase)
        {
            core.Add(Eq.Import);
            baseName = null;
        }
        // Only what the emitted text NAMES. A type the C# mentions and the emission erases (an
        // interface, an enum) would otherwise import a name nothing uses — which the runtime's own
        // build rejects. Lookarounds rather than `\b`: `$eq` starts with a non-word character.
        SeedEnumUnions(emitted, semanticModel?.Compilation, runtimeProvided);
        // A compat value type is not in an eQuantic namespace, so the scanner above never buckets
        // it — but a factory's `DateOnly? selected` annotates with the name all the same.
        foreach (var compat in RuntimeValueTypes) runtimeProvided.Add(compat);
        // `$eq` is a candidate of every class module, as it is of a record's and a component's, and stays where the
        // emitted text names it: the import follows from what the module writes, whoever wrote it. It came only from
        // the strategies that registered it, and `Uri.EscapeDataString` wrote `$eq.uri.escapeData(…)` without doing
        // so, which a static class whose one runtime call it was shipped with no import: the page threw
        // "$eq is not defined" the first time the method ran, after hydration (#1882).
        runtimeProvided.Add(Eq.Import);
        runtimeProvided.RemoveWhere(referenced => !NamedIn(emitted, referenced));
        core.UnionWith(runtimeProvided);
        if (core.Count > 0) imports.AddRange(RuntimeImportsOf(core.ToList(), cls));
        // The base class is imported whether or not the syntax scanner noticed it: `extends` is the
        // one reference that must resolve before this module's first statement runs.
        if (baseName is not null && !baseThroughTheRuntime) imports.Add(new JsImport([baseName], $"./{baseName}"));
        foreach (var t in InterfaceStatics.Written(cls)
                     .SelectMany(written => CollectComponentTypesFromNode(written, asComponent: false, new HashSet<string> { name }))
                     .Concat(inheritedDefaults.SelectMany(inherited => CollectComponentTypesFromNode(inherited, asComponent: false, new HashSet<string> { name })))
                     .Concat(_converter.UsedAppTypes) // conversion-introduced names (reduced extension calls)
                     .Distinct().OrderBy(x => x))
        {
            var ct = t.Trim().TrimEnd('?');
            if (ct.Contains('<')) ct = ct.Split('<')[0];
            if (ct.Contains('.')) ct = ct.Substring(ct.LastIndexOf('.') + 1);
            if (string.IsNullOrEmpty(ct) || ct == name || ct == baseName
                || ct == "HtmlNode" || NonImportableTypes.Contains(ct) && !NamesAppType(ct, cls)) continue;
            if (runtimeProvided.Contains(ct) || referencedEnums.Contains(ct)) continue;
            // A type of a referenced project is imported where the emitted text names it, as the
            // component and the record paths import: a constant read off one is inlined and leaves
            // no reference, and importing it there compiled a whole class of another project for a
            // literal. Measured on an app's `const string Serif = Theme.Serif;` (#624).
            // With no per-app scan, the scan of the compilation answers for a name the emitted text
            // NAMES, as a referenced project's does: the syntax walk erases a generic to its bare name,
            // and `List<string>`, written `string[]`, asked for the library's `List` component (#1303).
            // An interface erases, so the module of its statics is imported where the emitted text names it too: a field
            // typed `IStore` compiled the statics of a contract the class only holds a value of (#2655).
            if (_dependencyResolver?.IsModule(ct) == true && (!_dependencyResolver.HoldsStaticsAlone(ct) || NamedIn(emitted, ct))
                || _dependencyResolver is null && ModulesFor(semanticModel)?.IsModule(ct) == true && NamedIn(emitted, ct)
                || Referenced.IsModule(ct, _converter.WrittenTwins) && NamedIn(emitted, ct))
                imports.Add(new JsImport([ct], $"./{ct}"));
            else if (!Referenced.IsModule(ct, _converter.WrittenTwins)) ReportIfKeptOut(ct, cls);
        }
        var erased = ErasedTypeParameters(cls, emitted);
        var module = Answering(new JsModule(imports, erased.Length == 0 ? builder.ToString() : builder.ToString().TrimEnd('\n') + "\n\n" + erased), name, cls);
        // The class's mappings were recorded against its own text; the imports stand above it.
        builder.ShiftMappings(JsModuleWriter.BodyLine(module));
        return JsModuleWriter.Write(module);
    }

    private void EmitMethod(MethodDefinition method, TypeScriptCodeBuilder.ClassBuilder c, ComponentDefinition component, string? className = null)
    {
        // A method with no body is declared when abstract, and otherwise has nothing to emit.
        if (method.SyntaxNode is { Body: null, ExpressionBody: null } bodiless)
        {
            DeclareIfAbstract(bodiless, c);
            return;
        }
        // An explicit implementation that hands back what the member holding its name answers is that
        // member on the twin (#1139).
        if (method.SyntaxNode is { } node && ModelFor(node)?.GetDeclaredSymbol(node) is IMethodSymbol symbol
            && ExplicitImplementations.LeavesOut(symbol))
            return;

        // Same resolvability contract as property declarations: a signature must never introduce a
        // name the module cannot import (enums degrade to string — their runtime representation).
        // Params the body never mentions get the TS underscore convention (noUnusedParameters), by the
        // rule every function's parameters take (UnreadParameters).
        var names = method.SyntaxNode is { } declaredMethod
            ? UnreadParameters.Of(declaredMethod.ParameterList.Parameters,
                (SyntaxNode?)declaredMethod.Body ?? declaredMethod.ExpressionBody,
                node => ModelFor(node)?.GetSymbolInfo(node).Symbol, node => ModelFor(node)?.GetDeclaredSymbol(node))
            : null;
        // OPTIONAL parameters keep their default in the signature — C# lets a caller omit them, and
        // a call site the compiler cannot see (another module, a callback) would otherwise pass
        // `undefined` straight into the body. The syntax carries the default; the converter turns
        // it into the same literal the rest of the emit uses (enums → their member string, consts
        // inlined).
        var syntaxParameters = method.SyntaxNode?.ParameterList.Parameters;
        var parameters = string.Join(", ", method.Parameters.Select((p, index) =>
        {
            var name = names is not null && syntaxParameters is { } declaredList && index < declaredList.Count
                ? names.NameOf(declaredList[index])
                : p.Name.ToJsIdentifier();
            var defaultValue = syntaxParameters is { } list && index < list.Count
                ? list[index].Default?.Value
                : null;
            var isRest = syntaxParameters is { } paramList && index < paramList.Count
                && Strategies.BoundArguments.IsRest(paramList[index], _converter.Compilation);
            var declaredAs = syntaxParameters is { } typed && index < typed.Count ? typed[index] : null;
            return Lowering.ParamWithDefault(name,
                VariableReference.Type(declaredAs, Recorded(DeclarationType(component, p.Type), declaredAs?.Type)),
                defaultValue is null ? null : VariableReference.Default(declaredAs!, _converter.ConvertExpression(defaultValue)), isRest);
        }));
        // The name every call bound to it reaches: a method that hides one holds a name of its own (#563).
        var methodName = method.SyntaxNode is { } declared
            ? TwinMethodName.Of(declared, ModelFor(declared))
            : method.Name.ToCamelCase();

        // The lifecycle keeps its own name across the crossing. It used to arrive as `onInit`, from
        // the days when the only base was the legacy page state, and that name is the reason
        // OnMount had never once run on the web: `StatefulComponent` — what every write-once
        // component extends — declares `onMount`, calls it from `notifyMounted`, and has no
        // `onInit` at all, so the override landed on nothing. The legacy `onInit` is also skipped
        // for any page that HYDRATED, which is every server-rendered page there is.
        
        var returnType = Annotate(method.ReturnType ?? "void");
        
        // async is a MODIFIER, not a return type: `async void` handlers (the C# event-handler
        // idiom — hover intent timers et al.) must emit `async` too, or their awaits are syntax
        // errors in the bundle. Task-returning methods keep emitting async either way.
        var isAsync = method.SyntaxNode is { } declaration
            ? Lowering.IsAsync(declaration)
            : method.ReturnType != null && method.ReturnType.StartsWith("Task");
        var asyncPrefix = isAsync ? "async " : "";
        var promiseReturnType = isAsync && returnType == "void" ? "Promise<void>" : 
                                 isAsync ? $"Promise<{returnType}>" : returnType;

        if (method.SyntaxNode != null)
        {
            _converter.SetCurrentClass(className);
            var body = Lowering.Body(method.SyntaxNode.Body, method.SyntaxNode.ExpressionBody?.Expression);
            c.Member(JsClassMember.Method((method.IsStatic ? "static " : "") + asyncPrefix, methodName,
                Lowering.TypeParameters(method.SyntaxNode), parameters,
                Lowering.Returns(method.SyntaxNode, DeclaredType, TupleReturn), body), method.SyntaxNode);
        }
        else
        {
            // There is no second way to emit a method. This branch re-parsed `method.Body` as a
            // STRING and called the result "legacy parsing (should happen rarely now)" — measured
            // with a throw in its place across the compiler, web and conformance suites (2,769
            // tests): never once. A parser that hands the emitter a method hands it a syntax node.
            throw new InvalidOperationException(
                $"{className}.{methodName} reached the emitter with no syntax node. Every method "
                + "comes from ComponentParser with one; a null marks a CONSTRUCTOR, which is "
                + "emitted elsewhere. Fix whatever produced this definition rather than re-parsing "
                + "its body as text.");
        }
    }
    
    /// <summary>
    /// The type-only declaration of an abstract method: its name as every call reaches it, its
    /// parameters typed as an override's are (an optional one marked optional, since a declaration
    /// carries no default, or as one that may be undefined ahead of a params array), and its return as C# declares it. An override that is
    /// `async` answers a promise, so a task-shaped return is declared as one; `async` itself is not
    /// legal on an abstract member.
    /// </summary>
    private JsClassMember AbstractMethod(MethodDeclarationSyntax method)
    {
        var (head, returns) = MethodSignature(method);
        return JsClassMember.Field("abstract ", head, $": {returns}");
    }

    /// <summary>A body-less method's TypeScript signature, as <see cref="AbstractMethod"/> declares it: its name, its
    /// type parameters and its parameters, then its return. An interface twin's method is declared the same way (#1878).</summary>
    private (string Head, string Returns) MethodSignature(MethodDeclarationSyntax method)
    {
        var model = ModelFor(method);
        // The array of a params parameter is always passed, and TypeScript refuses a required parameter after an optional
        // one (TS1016): an optional parameter before it is one that may be handed undefined.
        var packs = method.ParameterList.Parameters.Any(p => p.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.ParamsKeyword)
            && !Strategies.BoundArguments.IsRest(p, _converter.Compilation));
        var parameters = string.Join(", ", method.ParameterList.Parameters
            .Select(p => packs && p.Default is not null
                ? Lowering.Param(p.Identifier.ValueText.ToJsIdentifier(), Or(VariableReference.Type(p, DeclaredType(p.Type)), "undefined"))
                : Lowering.ParamWithDefault(p.Identifier.ValueText.ToJsIdentifier(), VariableReference.Type(p, DeclaredType(p.Type)),
                    // A declaration takes no initializer (TS2371): an optional parameter is optional.
                    p.Default is null ? null : "undefined",
                    Strategies.BoundArguments.IsRest(p, _converter.Compilation))));
        return (TwinMethodName.Of(method, model) + Lowering.TypeParameters(method) + $"({parameters})", AbstractReturn(method.ReturnType, model));
    }

    /// <summary>What an abstract method's caller receives: a task as the promise its override answers.</summary>
    private string AbstractReturn(TypeSyntax returnType, SemanticModel? model)
    {
        if (model?.GetTypeInfo(returnType).Type is INamedTypeSymbol { ContainingNamespace: var ns } task
            && ns?.ToDisplayString() == "System.Threading.Tasks" && task.Name is "Task" or "ValueTask")
        {
            var generic = returnType as GenericNameSyntax ?? (returnType as QualifiedNameSyntax)?.Right as GenericNameSyntax;
            var inner = generic is { TypeArgumentList.Arguments: [var argument] } ? DeclaredType(argument) : "void";
            return $"Promise<{inner}>";
        }
        return returnType is PredefinedTypeSyntax { Keyword.ValueText: "void" } ? "void" : DeclaredType(returnType);
    }

    /// <summary>
    /// The return annotation of a method that returns a TUPLE, and nothing for any other: a tuple
    /// crosses as an array literal, which TypeScript reads as an array of the union of its elements,
    /// so a pair of lists of different things destructured into two lists of either and the
    /// runtime's own build refused every use of them. Every other return is left to inference,
    /// which reads the value it returns right, but for a method that reaches itself
    /// (<see cref="MethodLowering.Returns"/>). A nullable tuple may be null. Written the way a
    /// declared type is, which asks what each element IS: an enum among them crosses as its member
    /// string, where the name alone wrote its C# spelling, a type TypeScript does not have.
    /// </summary>
    private string TupleReturn(TypeSyntax returnType) =>
        TypeAnnotations && returnType is TupleTypeSyntax or NullableTypeSyntax { ElementType: TupleTypeSyntax }
            && DeclaredType(returnType) is var annotation && annotation != "any"
            ? $": {annotation}"
            : "";

    /// <summary>
    /// Drops NAMESPACE qualification from a type name, keeping generics and arrays intact:
    /// <c>global::eQuantic.UI.Primitives.VisualNode</c> → <c>VisualNode</c>,
    /// <c>System.Collections.Generic.List&lt;A.B.Foo&gt;</c> → <c>List&lt;Foo&gt;</c>.
    /// <para>
    /// A TypeScript module binds SIMPLE names — the import is `import { VisualNode }`, and there is
    /// no namespace object to reach through — so a qualified name echoed into an annotation is not
    /// merely ugly, it does not parse: `global::` is a syntax error the bundler dies on, and it is
    /// exactly how a SOURCE GENERATOR writes types, since qualifying is how generated code avoids
    /// ambiguity. The name-based special cases below (List, Dictionary, Action…) also only ever
    /// matched unqualified spellings, so this is what makes `System.Action&lt;T&gt;` map at all.
    /// </para>
    /// </summary>
    internal static string NormalizeQualification(string? typeName)
    {
        if (string.IsNullOrEmpty(typeName)) return typeName ?? "";
        if (!typeName!.Contains('.') && !typeName.Contains("::")) return typeName;

        // Each alias (`global::`, or one of the file's) and each run of `Namespace.` that PRECEDES an identifier is
        // qualification; the identifier that survives is the type's own name. A type of the global namespace has the
        // alias alone in front of it (`global::Kid`, #2986). Applied everywhere in the string, so generic arguments
        // normalise with the same pass.
        return System.Text.RegularExpressions.Regex.Replace(
            typeName, @"[^\W\d]\w*::(?:[^\W\d]\w*\.)*|(?:[^\W\d]\w*\.)+", "");
    }

    internal static string CSharpTypeToTypeScript(string? csharpType)
    {
        if (string.IsNullOrEmpty(csharpType)) return "any";
        csharpType = NormalizeQualification(csharpType);

        // Handle Nullable<T> or T?
        var isNullable = csharpType.EndsWith("?");
        var baseType = isNullable ? csharpType.Substring(0, csharpType.Length - 1) : csharpType;

        // A RECTANGULAR array (`int[,]`, spelled `int[*,*]` by the symbol) is the runtime's class, declared as
        // the other collections it holds as a class are. The outermost rank is the FIRST one written, so
        // `int[,][]` is one and `int[][,]` is an array of them (#2651).
        if (System.Text.RegularExpressions.Regex.Match(baseType, @"(?:\[[,*]*\])+$") is { Success: true } ranks
            && ranks.Value.Contains(','))
        {
            var outer = ranks.Value.IndexOf(']') + 1;
            if (outer > 2) return "any";
            return Nullable(ArrayOf(CSharpTypeToTypeScript(baseType[..ranks.Index] + ranks.Value[outer..]), 1));
        }

        // C# tuples ARE arrays at runtime (the deconstruction strategies bank on it), so a tuple
        // TYPE — named or not, arrays included — lowers to a TS tuple type with the names erased:
        // `(string Role, string Href)[]` → `[string, string][]`.
        if (baseType.StartsWith("("))
        {
            var arrayDepth = 0;
            var core = baseType.Trim();
            while (core.EndsWith("[]")) { arrayDepth++; core = core[..^2].Trim(); }
            if (core.StartsWith("(") && core.EndsWith(")"))
            {
                var elements = SplitTopLevel(core[1..^1]).Select(element =>
                {
                    var text = element.Trim();
                    // Drop the element NAME (a trailing identifier after the type).
                    var lastSpace = text.LastIndexOf(' ');
                    if (lastSpace > 0 && text[(lastSpace + 1)..].All(ch => char.IsLetterOrDigit(ch) || ch == '_'))
                        text = text[..lastSpace];
                    return CSharpTypeToTypeScript(text.Trim());
                });
                return Nullable($"[{string.Join(", ", elements)}]" + string.Concat(Enumerable.Repeat("[]", arrayDepth)));
            }
        }
        
        // A plain ARRAY maps by its element at any depth — `int[]` is `number[]`, `int[][]` is
        // `number[][]`. Without this the scalar switch below saw `int[]` whole, matched nothing,
        // and the C# spelling reached TypeScript verbatim (a parameter typed `int[]` broke the
        // runtime's own build the first time a shared method took one).
        if (baseType.EndsWith("[]"))
        {
            var arrayDepth = 0;
            var element = baseType;
            while (element.EndsWith("[]"))
            {
                arrayDepth++;
                element = element[..^2].Trim();
            }
            return Nullable(ArrayOf(CSharpTypeToTypeScript(element), arrayDepth));
        }

        if (baseType.StartsWith("Nullable<") && baseType.EndsWith(">"))
        {
            baseType = baseType.Substring(9, baseType.Length - 10);
        }

        string tsType = baseType switch
        {
            "string" or "char" => "string",
            // Every integer that is not 64 bits is a JS number, as a float and a double are. A narrow
            // one reached TypeScript verbatim (`static get top(): byte`), naming nothing there.
            "int" or "double" or "float" or "number" or "uint" or "short" or "ushort" or "byte" or "sbyte" => "number",
            // NOT `number`, either of them. A long is a JS bigint on this side and a decimal is the
            // runtime's Decimal class — `$eq.num.long(0)` and `$eq.num.dec(0)` are what the emitter
            // writes for their literals, and a `number` annotation over either is a lie the rest of
            // the file then typechecks against: `unit.mul(...)` on a "number" is the shape it takes.
            "long" or "ulong" or "nint" or "nuint" => "bigint",
            "decimal" => Decimal,
            "bool" or "boolean" => "boolean",
            "void" => "void",
            "object" => "any",
            // NOT the JS `Date`. The runtime carries its own DateTime — ticks, .NET's epoch, and
            // the kind — exported beside DateOnly and TimeOnly, which reach here correctly only
            // because nothing rewrote them. Emitting `Date` typed the generated factory surface
            // for a class the framework never passes, and told any consumer reading it to hand
            // over the wrong one.
            "DateTime" => "DateTime",
            "Guid" => "string",
            "Task" => "void",
            // C# names the build argument `ComponentContext`; the runtime declares one interface
            // for it, and exports it to modules as `BuildContext`, which a component's `build` is
            // annotated with. Emitting the C# name asked for a second, incompatible type with the
            // same meaning, and the interface's own name is exported to apps alone: a helper class
            // of the shared library that took the context annotated it with a name its module
            // could not import.
            "ComponentContext" or "BuildContext" => "BuildContext",
            _ => baseType
        };

        // Handle Generics (limited support)
        // EVERY sequence is a JS array at runtime, so every name for one annotates as `T[]`. The
        // read-only interfaces were the hole: `IReadOnlyList<int>` reached TypeScript verbatim, and
        // a `foreach` over it typed its variable `unknown` — a type error in the runtime's own build
        // and, worse, a lie in an app's editor.
        if (SequenceOf(tsType) is { } sequenceItem)
        {
            tsType = ArrayOf(CSharpTypeToTypeScript(sequenceItem), 1);
        }
        else if (SetOf(tsType) is { } setItem)
        {
            // The runtime representation IS a JS Set (HashSetStrategy constructs `new Set()`).
            tsType = $"Set<{CSharpTypeToTypeScript(setItem)}>";
        }
        else if (tsType.StartsWith("Task<") && tsType.EndsWith(">"))
        {
            var itemType = tsType.Substring(5, tsType.Length - 6);
            tsType = CSharpTypeToTypeScript(itemType);
        }
        else if (tsType.StartsWith("Action<") && tsType.EndsWith(">"))
        {
            // TWO OR MORE type arguments are parameters each, as `Func<…>`'s below are: this branch read
            // `Action<TreeNode, bool>` as ONE type named `TreeNode, bool` and emitted
            // `(value: TreeNode, bool) => void`, a parameter `bool` of no type that the runtime's own
            // build refuses (#1530).
            var actionArguments = SplitTopLevel(tsType[7..^1]);
            string parameters;
            if (actionArguments.Count > 1)
            {
                parameters = string.Join(", ", actionArguments.Select((argument, index) =>
                    $"arg{index + 1}: {CSharpTypeToTypeScript(argument.Trim())}"));
            }
            else
            {
                var itemType = tsType.Substring(7, tsType.Length - 8);
                // The NAME comes from the type only while the type IS a name. `Action<IReadOnlyList<T>>`
                // otherwise produced `iReadOnlyList<T>` in the parameter position — not an identifier at
                // all, so the emitted module did not parse. `Func<…>` below has always answered `value`
                // rather than deriving anything, which is the same answer asked of the same problem.
                //
                // A trailing `?` is not what makes a type composite: `Action<CodeEdit?>` has always
                // named its parameter `codeEdit` and still should, so nullability comes off before the
                // question is asked. Testing the raw string instead cost that name for nothing.
                var named = itemType.TrimEnd('?');
                var parameter = named.Length > 0
                    && named.All(character => char.IsLetterOrDigit(character) || character == '_')
                    ? named.ToCamelCase()
                    : "value";
                parameters = $"{parameter}: {CSharpTypeToTypeScript(itemType)}";
            }
            tsType = $"({parameters}) => void";
        }
        else if (tsType == "Action")
        {
            tsType = "() => void";
        }
        // `Func<…>` is the same shape with an answer: the LAST type argument is the return, the
        // rest are parameters. Missing here, the C# spelling reached TypeScript verbatim — a
        // shared method taking a `Func<string, bool>` emitted `holds: Func<string, bool>`, which
        // names nothing in TS and fails the emitted module's own type check. (`Action<T>` was
        // taught this the same way, by the first shared method that took one.)
        else if (tsType.StartsWith("Func<") && tsType.EndsWith(">"))
        {
            var arguments = SplitTopLevel(tsType[5..^1]).Select(argument => argument.Trim()).ToList();
            var result = CSharpTypeToTypeScript(arguments[^1]);
            var parameters = arguments[..^1].Select((argument, index) =>
                $"{(arguments.Count == 2 ? "value" : "arg" + (index + 1))}: {CSharpTypeToTypeScript(argument)}");
            tsType = $"({string.Join(", ", parameters)}) => {result}";
        }
        // A dictionary is the runtime's dictionary class, which no `Record` describes, so every
        // name for one degrades to `any` alike: the interfaces and the sorted ones reached
        // TypeScript verbatim, naming types that exist nowhere there.
        else if (IsDictionaryName(tsType) || IsRuntimeCollectionName(tsType))
        {
            tsType = "any";
        }

        return Nullable(tsType);

        // A NULLABLE C# type is nullable in TypeScript too. The flag was computed and then dropped,
        // so `Action?` annotated as `() => void` and passing the null its own signature invites was
        // a type error. A function type needs the parentheses: `() => void | null` parses as a
        // function RETURNING `void | null`. The tuple and array forms answer early, and answer
        // through here too: `(int, int)?` was annotated as a tuple that is never null.
        string Nullable(string mapped) =>
            !isNullable || mapped is "any" or "void" ? mapped : OrNull(mapped);
    }

    /// <summary>
    /// An array of <paramref name="element"/>, <paramref name="depth"/> deep. TypeScript binds `[]`
    /// tighter than `|` and `=>`, so an element that is a union or a function is parenthesized:
    /// `string | null[]` is a string or an array of nulls, and `() => void[]` a function returning an
    /// array. A nullable element is the common case (<c>List&lt;string?&gt;</c>).
    /// </summary>
    private static string ArrayOf(string element, int depth)
    {
        var bound = element.Contains('|') || element.Contains("=>") ? $"({element})" : element;
        return bound + string.Concat(Enumerable.Repeat("[]", depth));
    }

    /// <summary>Every C# name for an ordered sequence — all of them are a JS array.</summary>
    private static string? SequenceOf(string tsType)
    {
        string[] names = ["List<", "IList<", "ICollection<", "IEnumerable<", "IReadOnlyList<",
            "IReadOnlyCollection<"];
        return Unwrap(tsType, names);
    }

    /// <summary>The set family — a JS Set.</summary>
    private static string? SetOf(string tsType) => Unwrap(tsType, ["HashSet<", "ISet<", "IReadOnlySet<"]);

    /// <summary>
    /// A collection the runtime holds as a class of its own that no module imports by its C# name: a queue,
    /// a stack, a linked list and its node, a sorted set and a priority queue. A field of one is declared
    /// <c>any</c>, as a dictionary's is: its C# name reached TypeScript verbatim, `_waiting!: Queue&lt;Shape&gt;`,
    /// a name the module never imported (#1866), and the runtime's collection stack is exported under
    /// another name, since the vocabulary's <c>Stack</c> owns it. A local of one keeps its element type
    /// through its factory's type argument (<see cref="TsNamedType.TypeArguments"/>).
    /// </summary>
    internal static bool IsRuntimeCollectionName(string tsType) =>
        Unwrap(tsType, ["Queue<", "Stack<", "LinkedList<", "LinkedListNode<", "SortedSet<", "PriorityQueue<"]) is not null;

    /// <summary>Every C# name for a dictionary: each is a runtime dictionary class on this side.</summary>
    internal static bool IsDictionaryName(string tsType) =>
        Unwrap(tsType, ["Dictionary<", "IDictionary<", "IReadOnlyDictionary<", "SortedDictionary<", "SortedList<"]) is not null;

    private static string? Unwrap(string tsType, string[] prefixes)
    {
        if (!tsType.EndsWith(">")) return null;
        foreach (var prefix in prefixes)
        {
            if (tsType.StartsWith(prefix))
                return tsType.Substring(prefix.Length, tsType.Length - prefix.Length - 1);
        }

        return null;
    }

    /// <summary>Splits a type argument list on TOP-LEVEL commas (nested <c>&lt;&gt;</c>/<c>()</c>/<c>[]</c> stay whole).</summary>
    private static List<string> SplitTopLevel(string text)
    {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '<' or '(' or '[': depth++; break;
                case '>' or ')' or ']': depth--; break;
                case ',' when depth == 0:
                    parts.Add(text[start..i]);
                    start = i + 1;
                    break;
            }
        }
        parts.Add(text[start..]);
        return parts;
    }
}
