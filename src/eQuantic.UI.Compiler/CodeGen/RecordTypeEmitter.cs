using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.CodeGen.Strategies.Types;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Emits a user value type — a record (positional or with a body) or a struct — as a named JS class
/// with full value semantics: the C# constructors (a branch each on how many arguments arrive, which
/// sets every member as C# does and runs the body, #413), a structural <c>equals</c> (which
/// <c>$eq.equals</c> delegates to automatically) and its hash, a prototype-preserving <c>with</c>, a
/// struct's <c>$zero()</c>, a .NET-style <c>toString</c>, and the type's user-declared instance methods
/// (the thing a plain-object representation can't carry). Member names are camelCased.
/// </summary>
public class RecordTypeEmitter
{
    private readonly CSharpToJsConverter _converter;
    private readonly Services.ComponentDependencyResolver? _modules;

    /// <summary>What the record being written names of the projects the app references, which are
    /// sibling modules as the app's own types are (#624). The compiler sets it for a build that has
    /// such projects, and it names none otherwise.</summary>
    internal Services.ReferencedNames Referenced { get; init; } = Services.ReferencedNames.None;
    private readonly MethodLowering _lowering;

    /// <summary>The runtime's manifest, when the build was handed one: see <see cref="TypeScriptEmitter.RuntimeModules"/>.</summary>
    internal Services.RuntimeModules? RuntimeModules { get; init; }

    private RuntimeImports? _runtimeImports;

    /// <summary>What a build says of a name the runtime's set holds no module for.</summary>
    internal static string RuntimeSetRefusal(string name) =>
        $"The runtime's set holds no module that exports '{name}'. The set is written by the Server's build, and this build was handed one without it: build the SDK's runtime again, or build with the SDK that ships the type.";

    /// <summary>Whether this emission writes TypeScript: set by <see cref="Emit"/>, read wherever the
    /// variables an expression declares are declared, since <c>let n: any;</c> does not parse as
    /// JavaScript.</summary>
    private bool _annotations;

    /// <param name="converter">The converter the bodies go through.</param>
    /// <param name="modules">The per-app scan, which knows which of the app's own types became
    /// modules. Without one, no app type is imported — the rule the component and class paths hold,
    /// so an import never names a module nobody wrote.</param>
    public RecordTypeEmitter(CSharpToJsConverter converter, Services.ComponentDependencyResolver? modules = null)
    {
        _converter = converter;
        _modules = modules;
        _lowering = new MethodLowering(converter, () => _annotations, ModelFor);
    }

    /// <summary>
    /// True for the value types this emitter handles: every record and every struct, whatever it
    /// declares (#428). What a type declares has nothing to do with whether the browser can name it: a
    /// record that declares only methods, only computed properties, only an indexer, or nothing at all
    /// is still constructed, compared and extended, and the rule that asked for a value member, a static
    /// surface or a base list left `new Animal()` naming a class nothing wrote, and every record over it
    /// unextended. A PARTIAL declaration that declares nothing beside another declaration of its type
    /// is one exception, as it is for a class (PlainClassModule): the other carries the type's members,
    /// and the empty one written first would leave the twin without them. Alone, it is the whole type
    /// (`partial` asks for no second declaration), and it was refused all the same, so a lone
    /// `partial struct Nothing { }` had no twin and no zero (found by Copilot's review of #608).
    /// <para>
    /// A type marked <c>[ServerOnly]</c> is the other, as a class is: it never crosses, so it has no
    /// twin, and the code in it may use the whole server surface. Every record and struct got a twin
    /// whatever it was marked, so `[ServerOnly] struct TokenHasher` over HMACSHA256 failed the build
    /// with EQ2004, whose own message says to mark the type [ServerOnly]. Asked of the declaration,
    /// and of <paramref name="symbol"/>'s whole chain: the partial declaration another of whose
    /// declarations carries the attribute (C# allows it on one of them only), and a record over a
    /// server-only record, which inherits the attribute (a derived record got a twin over a base
    /// nothing wrote, its inheritance dropped in silence). Null where the host has no compilation,
    /// which then reads the declaration alone.
    /// </para>
    /// </summary>
    public static bool CanEmit(TypeDeclarationSyntax type, INamedTypeSymbol? symbol) =>
        type is RecordDeclarationSyntax or StructDeclarationSyntax
        && !(type.Modifiers.Any(SyntaxKind.PartialKeyword) && type.Members.Count == 0 && type.ParameterList is null
             && HasAnotherDeclaration(type, symbol))
        && !type.AttributeLists.SelectMany(list => list.Attributes).Any(attribute => attribute.IsNamed("ServerOnly"))
        && !(symbol is not null && Services.PlainClassModule.ServerOnlyAlongChain(symbol))
        && Services.PlainClassModule.OwnersCross(type)
        && !(symbol is not null && Services.PlainClassModule.OwnerKeptOut(symbol));

    /// <summary>Whether the type of <paramref name="declaration"/> has another declaration: by its symbol,
    /// or, where the host has no compilation, in the declaration's own file.</summary>
    private static bool HasAnotherDeclaration(TypeDeclarationSyntax declaration, INamedTypeSymbol? symbol) =>
        symbol is not null
            ? symbol.DeclaringSyntaxReferences.Length > 1
            : declaration.SyntaxTree.GetRoot()
                .DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax)
                .OfType<TypeDeclarationSyntax>()
                .Any(other => other != declaration && other.Identifier.ValueText == declaration.Identifier.ValueText
                    && other.Modifiers.Any(SyntaxKind.PartialKeyword));

    /// <summary>
    /// Whether this emitter writes a twin for <paramref name="type"/>: declared in source, by a
    /// declaration <see cref="CanEmit"/> accepts. The rule every path that NAMES the twin asks — a
    /// type test (<c>instanceof</c>) and a default (<c>new T()</c>) may only name a class that exists,
    /// and a type declared only by an empty partial declaration has none, nor one marked
    /// <c>[ServerOnly]</c>.
    /// </summary>
    public static bool EmitsTwin(INamedTypeSymbol type) =>
        type.ReadDeclarations().Any(reference =>
            reference.GetSyntax() is TypeDeclarationSyntax declaration && CanEmit(declaration, type));

    /// <summary>A type parameter's constraint as the header writes it (#1854): a class that is not generic and has a twin,
    /// as a downcast asks it, or an interface with a twin (#1878), and null for any other one, a class the server keeps
    /// included.</summary>
    private string? ConstraintType(TypeSyntax type)
    {
        if (ModelFor(type)?.GetTypeInfo(type).Type is not INamedTypeSymbol bound) return null;
        // An interface's twin is named by its own name, which no annotation writes (it writes an interface as any), and
        // imported as a name the conversion introduced (#1878).
        if (InterfaceTwin.NameOf(bound) is { } face)
        {
            (bound.IsRuntimeProvided() ? _converter.UsedRuntimeTypes : _converter.UsedAppTypes).Add(face);
            // And a write of it, recorded (#830).
            _converter.WrittenTwins.Wrote(bound);
            return face;
        }
        return bound is { TypeKind: TypeKind.Class, IsGenericType: false } && Strategies.Expressions.CastExpressionStrategy.NamesATwin(bound)
            ? TsTypeOf(type)
            : null;
    }

    /// <summary>A model that can answer about THIS declaration. Roslyn throws for a node from
    /// another tree, so the COMPILATION is asked for that tree's own model; when even it does not
    /// know the tree, the literal rules still apply.</summary>
    private SemanticModel? ModelFor(SyntaxNode node)
    {
        if (_converter.Model is not { } model) return null;
        if (ReferenceEquals(node.SyntaxTree, model.SyntaxTree)) return model;
        return model.Compilation.ModelOf(node.SyntaxTree);
    }

    /// <summary>
    /// The default of a declared type, asked of the SYMBOL where one is available. The syntax-only
    /// fallback cannot see through a name: it answers <c>null</c> for <c>char</c> and for every
    /// enum, where C# gives <c>'\0'</c> and the zero-valued member. A static of either type would
    /// then hold a different value in the twin than on the server, silently. It goes through the
    /// converter, which registers every struct the zero constructs for this module's imports.
    /// </summary>
    private string DefaultOf(TypeSyntax type, Func<ITypeParameterSymbol, string?>? typeParameter = null) =>
        ModelFor(type)?.GetTypeInfo(type).Type is { } symbol
            ? _converter.DefaultAt(symbol, type, typeParameter)
            : TypeDeclarationExtensions.DefaultFor(type);

    /// <summary>
    /// Emits the type as a standalone TypeScript module — the structural <c>equals</c>/<c>with</c> use
    /// <c>$eq</c>, imported from the runtime, and the class is exported so components can import it.
    /// </summary>
    /// <param name="type">The record (or struct) to emit a twin module for.</param>
    /// <param name="tsTypeDeclarations">TypeScript output. FALSE is plain JavaScript, and it has to
    /// reach here: a record emitted with `declare x: string` and `constructor(x: any = null)` is a
    /// TypeScript file, so a consumer that runs the module directly — the playground, which asks
    /// the compiler for plain JS — gets "Unexpected identifier" at import time. That failure is
    /// invisible from the outside: compilation reports success, and the page renders a blank
    /// frame.</param>
    public string EmitModule(TypeDeclarationSyntax type, bool tsTypeDeclarations = true)
    {
        // A module starts from a converter that holds nothing of the one written before it, as the
        // class and component modules do (TypeScriptEmitter.BeginModule, #1138): its temporaries
        // number from `$n0`. The caller's model stays, which a reset never touches. `Emit` does not
        // reset: it writes one class, and a host may write several into one module (the conformance
        // harness writes a prelude's records together, and reads their diagnostics after the last).
        _converter.Reset();
        // What the BODIES reference, not just what the members declare: a computed property
        // (`InsertedRange => new CodeRange(new CodePosition(…))`) names types the positional
        // members never mention, and an unimported name is `Cannot find name 'CodePosition'`.
        var runtimeProvided = new HashSet<string> { "$eq" };
        var appTypes = new HashSet<string>();
        if (ModelFor(type) is { } model)
        {
            Services.RuntimeProvidedTypeScanner.Collect(type, model, asComponent: false, runtimeProvided, new HashSet<string>(), appTypes);
            // The defaults the type takes from its interfaces (#414) name types the type never does.
            if (model.GetDeclaredSymbol(type) is INamedTypeSymbol self)
                foreach (var inherited in DefaultInterfaceMembers.Of(self, model.Compilation))
                    if (inherited.Declaration is { } declaration && ModelFor(declaration) is { } inheritedModel)
                        Services.RuntimeProvidedTypeScanner.Collect(declaration, inheritedModel, asComponent: false, runtimeProvided,
                            new HashSet<string>(), appTypes);
        }

        // What the hydration map names, split by where it comes from: this compilation's own twins
        // are sibling modules, and the vocabulary's (`of: Rect`) join the runtime import.
        var specReferences = new HashSet<string>();
        var specRuntime = new HashSet<string>();
        var declared = ModelFor(type)?.GetDeclaredSymbol(type) as INamedTypeSymbol;
        if (declared is not null) HydrationSpec.Members(declared, specReferences, specRuntime);
        runtimeProvided.UnionWith(specRuntime);

        var body = Emit(type, tsTypeDeclarations);
        // Names the CONVERSION introduced, which is why this reads AFTER `Emit`: a reduced extension
        // call sent home (`VisualNodeExtensions.centered(node)`) is written on the RECEIVER, so the
        // home's name appears in no syntax the scanner above walks. The component and static-helper
        // paths merge the same two sets for the same reason; this one did not, and measured on
        // `public VisualNode Boxed() => new Text(Title).Centered();` it emitted
        // `import { $eq, Text }` beside `VisualNodeExtensions.centered(...)` — a qualified call to a
        // name the module never imports, which fails at LOAD rather than at the call.
        runtimeProvided.UnionWith(_converter.UsedRuntimeTypes);
        // The one runtime name the TRANSLATION invents (`decimal` is `Decimal` on the other side), so
        // no scan of the C# can see it: a member or a tuple return typed decimal named a class the
        // module never imported, and the runtime's own build refused it. It is a candidate like the
        // rest, kept only where the emitted text names it (TypeScriptEmitter.Annotate is the class
        // path's twin).
        runtimeProvided.Add(TypeScriptEmitter.Decimal);
        // The .NET-compat value types the runtime exports by .NET's names, as the class path takes them:
        // the scan above routes by namespace and never buckets one, and a record's method that takes a
        // culture's NumberFormatInfo annotated a name it never imported (#1765).
        runtimeProvided.UnionWith(TypeScriptEmitter.RuntimeValueTypes);
        // A match and a group of .NET's regular expressions are annotated with the runtime's class for each, whose name no C# spells
        // (#2937).
        if (body.Contains(RegexStrategy.Twin, StringComparison.Ordinal))
            runtimeProvided.UnionWith(type.DescendantNodes().OfType<TypeSyntax>()
                .Select(named => RegexStrategy.TwinOf(ModelFor(named)?.GetTypeInfo(named).Type)).OfType<string>());
        // A vocabulary enum member is annotated with its UNION, a name that exists only in the
        // emitted TypeScript — the scanner above walks C# syntax and could never have seen it.
        TypeScriptEmitter.SeedEnumUnions(body, ModelFor(type)?.Compilation, runtimeProvided);
        // A module declares its own name and never imports it, whoever added it: struck here, after
        // every set above has been merged in. It was struck right after the scan, and the names the
        // conversion introduced put it back: a runtime-provided record calling its own static helper
        // (`CodeDiffLayout.addGaps(…)`) imported itself, which TypeScript refuses as a conflict.
        runtimeProvided.Remove(type.TwinTypeName());
        // Only what the emitted text actually NAMES: a type mentioned in the C# and erased on the
        // way out (an interface, an enum) would otherwise import a name nothing uses, which the
        // runtime's own build rejects.
        // Lookarounds, not `\b`: `$eq` starts with a non-word character, so a word boundary never
        // matches it and the one import every module needs would be the first to go.
        var code = TypeScriptEmitter.WithoutStrings(body);
        bool Names(string name) => System.Text.RegularExpressions.Regex.IsMatch(code,
            $@"(?<![\w$]){System.Text.RegularExpressions.Regex.Escape(name)}(?![\w$])");
        var used = runtimeProvided
            .Where(Names)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        IReadOnlyList<JsImport> FromTheRuntime(IEnumerable<string> names) =>
            (_runtimeImports ??= new RuntimeImports(() => RuntimeModules, () => _converter.ProjectCompilation, () => _converter.Capabilities)).Of(names,
                name => _converter.Report(type, ConversionSeverity.Error, "EQ0003", RuntimeSetRefusal(name)));
        var imports = new List<JsImport>(FromTheRuntime(used));
        // A base record is emitted as its own module — import it so `extends` resolves.
        var (baseName, _) = BaseInfo(type);
        if (baseName != null) imports.Add(new JsImport([baseName], $"./{baseName}"));
        // Records the hydration map references by NAME (`price: Money`) are their own modules too;
        // the map is the only place the emitted JS names them (types erase), so import them here.
        if (declared is not null)
        {
            // The net under the fences, as a class's and a component's module has it (TypeScriptEmitter):
            // a twin the build writes no module for, which the body names, is reported, never imported
            // (#584). Said once: a fence that refused it where the code named it said it there.
            bool ReportIfKeptOut(string name)
            {
                if (_modules?.IsKeptOut(name) != true && !Referenced.IsKeptOut(name, _converter.WrittenTwins)) return false;
                if (!_converter.RefusedTwins.Contains(name))
                    _converter.Report(type, ConversionSeverity.Error, "EQ2010",
                        Extensions.HostOnlySymbolExtensions.KeptOutMessage(name.Replace('$', '.')));
                return true;
            }
            // The APP-declared half of the same thing: an extension home the app itself owns is its
            // own module, and the call names it without ever mentioning it in the C#.
            foreach (var introduced in _converter.UsedAppTypes)
                if (Names(introduced) && !ReportIfKeptOut(introduced))
                    specReferences.Add(introduced);
            // And the app's own types the BODY names: a sibling record a method constructs, and a
            // struct member's zero (`span: any = new Span2()`), which the constructor writes for a
            // member that has no default of its own. This path imported only what the hydration map
            // named, so both were a name the module never imported — `new Holder()` on the web threw
            // where C# built a zeroed Span2. A member's annotation (`declare ledger: Ledger`) names its
            // type too, and one that never crosses is the net's (#823): it was refused by its zero
            // alone, which for a class is null and names nothing.
            foreach (var appType in appTypes)
            {
                if (!Names(appType)) continue;
                if (_modules?.IsModule(appType) == true || Referenced.IsModule(appType, _converter.WrittenTwins)) specReferences.Add(appType);
                else ReportIfKeptOut(appType);
            }
            specReferences.Remove(type.TwinTypeName());
            if (baseName != null) specReferences.Remove(baseName);
            // A reference the RUNTIME provides is imported from there already, and a second import
            // of the same name from a sibling module is a duplicate identifier. Latent until a
            // runtime-provided record first needed a hydration spec: `BarRect`'s floats hydrate as
            // singles, so `BarChartGeometry`'s map names it — and the runtime ships both.
            specReferences.ExceptWith(used);
            foreach (var reference in specReferences.OrderBy(n => n, StringComparer.Ordinal))
                imports.Add(new JsImport([reference], $"./{reference}"));
        }
        var module = _converter.AppCapabilities(RuntimeModules, FromTheRuntime)
            .Answering(new JsModule(imports, $"\nexport {body}\n"), type.TwinTypeName(), type);
        var text = new StringBuilder();
        foreach (var import in module.Imports) text.Append($"import {{ {string.Join(", ", import.Names)} }} from \"{import.From}\";\n");
        if (module.Opening.Count > 0) text.Append('\n').AppendJoin('\n', module.Opening).Append('\n');
        return text.Append(module.Body).ToString();
    }

    /// <summary>A static's initializer: its VALUE where C# folds it to a constant
    /// (<see cref="TypeInitializer.Constant"/>), and the expression converted otherwise.</summary>
    private string StaticValue(EqualsValueClauseSyntax initializer, TypeSyntax type) =>
        TypeInitializer.Constant(initializer, ModelFor(initializer), _converter)
        ?? _converter.ConvertInitializer(initializer.Value, () => _converter.ConvertExpression(initializer.Value, type.ValueText()), _annotations);

    /// <summary>
    /// The annotation of a static that STARTS as null, in the TypeScript emission: its declared type
    /// with the null, which TypeScript cannot infer from the null alone. Unannotated, <c>static _score
    /// = null</c> was a field of type null, and the assignment that grows it was refused (the code
    /// engine's search tables, #296). A static that starts as a value is inferred from it, as it
    /// always was.
    /// </summary>
    private string NullStartAnnotation(string value, TypeSyntax type)
    {
        if (!_annotations || value != "null") return "";
        var ts = TsTypeOf(type);
        return $": {TypeScriptEmitter.OrNullOf(ts)}";
    }

    /// <summary>The type a member's declaration declares: a positional parameter's, a property's or a field's.</summary>
    private ITypeSymbol? DeclaredTypeOf(SyntaxNode declaration) => ModelFor(declaration)?.GetDeclaredSymbol(declaration) switch
    {
        IParameterSymbol parameter => parameter.Type,
        IPropertySymbol property => property.Type,
        IFieldSymbol field => field.Type,
        _ => null,
    };

    /// <summary>The TS annotation for a declared type, by the rule a member's type takes
    /// (<see cref="TypeDeclarationExtensions.TsTypeFor"/>): a parameter's and a member's were two
    /// rules, and the parameter's called every enum a string, a [Flags] one included, and named an
    /// exception by its C# name.</summary>
    private string TsTypeOf(TypeSyntax? type)
    {
        if (type is null) return "any";
        var model = ModelFor(type);
        var ts = TypeDeclarationExtensions.TsTypeFor(type, model);
        // An annotation is a write of each type of the source it names, where the module is TypeScript (#830).
        if (_annotations && model is not null)
            _converter.WrittenTwins.Wrote(model.GetSymbolInfo(type).Symbol as ITypeSymbol ?? model.GetTypeInfo(type).Type, ts);
        return ts;
    }

    /// <param name="type">The record/struct declaration to emit.</param>
    /// <param name="tsTypeDeclarations">Emit the TYPE-ONLY <c>declare</c> member declarations. They are
    /// TypeScript syntax (no runtime code — they restore checking on <c>record.x</c> for the .ts module
    /// path) and MUST stay off for plain-JS consumers: the conformance harness executes the emitted
    /// class as <c>.mjs</c>, where <c>declare</c> is a parse error.</param>
    public string Emit(TypeDeclarationSyntax type, bool tsTypeDeclarations = false)
    {
        _converter.EmitTypeAnnotations(tsTypeDeclarations);
        _annotations = tsTypeDeclarations;
        // The twin's name, its owners' and its own (#584), which every reference writes; the text of a
        // record prints its C# name, as .NET's does.
        var name = type.TwinTypeName();
        var printedName = type.Identifier.ValueText;
        _startsInitialization = TypeInitializer.HasStaticConstructor(type) ? name : null;
        TwinOwnMembers.RefuseKeptOnTheServer(type, ModelFor(type), _converter);
        TwinBase.RefuseOneWithNoTwin(type, ModelFor(type), _converter);
        DefaultText.RefuseANameNotHeld(type, ModelFor(type), _converter);
        GenericCode.RefuseABase(type, ModelFor(type), _converter);
        var members = type.ValueMembers(ModelFor(type));
        var (baseName, clause) = BaseInfo(type);

        var sb = new StringBuilder();
        // Its type parameters, in TypeScript only, from the list every class's module reads (#1845): the members name
        // them, and a class that declares none is one the runtime's tsc refuses.
        var classTypeParameters = _annotations ? type.TwinTypeParameters() : [];
        var generics = classTypeParameters.Count > 0 ? $"<{string.Join(", ", classTypeParameters)}>" : "";
        // The header declares each parameter with the constraint it can name (#1854); a member names the closure by the
        // names alone.
        var declaredTypeParameters = _annotations ? type.TwinTypeParameters(ConstraintType) : [];
        var headerGenerics = declaredTypeParameters.Count > 0 ? $"<{string.Join(", ", declaredTypeParameters)}>" : "";
        // What a member's annotation names the type by: the instance's own closure, and on a static member, which
        // TypeScript forbids to read a class's type parameters, every one of them open.
        var instanceType = name + generics;
        var staticType = classTypeParameters.Count > 0 ? $"{name}<{string.Join(", ", classTypeParameters.Select(_ => "any"))}>" : name;
        // The base is a write of the type it names (#830).
        if (baseName is not null && ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol { BaseType: { } writtenBase })
            _converter.WrittenTwins.WroteBase(writtenBase, baseName);
        sb.Append($"class {name}{headerGenerics}{(baseName != null ? $" extends {baseName}" : "")} {{ ");

        // TYPE-ONLY member declarations: they restore checking on `record.x` without emitting any runtime
        // code (the constructor below does the assigning). Only OWN members are declared — a positional
        // parameter its base already has a property for is the base's, declared by the base module.
        if (tsTypeDeclarations)
            foreach (var m in members)
            {
                // A write of each type of the source the annotation names (#830).
                _converter.WrittenTwins.Wrote(DeclaredTypeOf(m.Declaration), m.TsType);
                sb.Append($"declare {m.Store}: {m.TsType}; ");
            }

        // The C# constructors, as the one the twin has (TwinConstructor, #413): the same builder a plain
        // class's constructor comes from, so the two reach, chain and base alike.
        var twin = new TwinConstructor(_converter, _lowering, ModelFor, _annotations, JsLayout.Compact);
        sb.Append(Written(twin.Build(type,
            members.Select(member => twin.StartOf(member.Store, member.Declaration, member.TsType, hasBase: baseName is not null)).ToList(),
            hasBase: baseName is not null, clause,
            TypeInitializer.HasStaticConstructor(type) ? TypeInitializer.Start(name) : null)));

        // VALUE semantics belong to records and structs. A plain class is IDENTITY: giving it a
        // structural `equals` would make two different buckets compare equal, and a `with` would
        // hand back a copy where the caller expects the same object.
        if (type is RecordDeclarationSyntax or StructDeclarationSyntax)
        {
            // Structural equality — $eq.equals(a, b) delegates here when `a` is an instance. A record
            // compares as C# compares it: the same runtime type (its EqualityContract), what its base
            // compares, then its own members, each by the slot it lives in, a property's store included,
            // as .NET compares backing fields, so a computed override does not change what two records
            // compare (#591). `o instanceof Animal` alone made a Dog equal to an Animal with the same
            // members, once a record could extend one that declares no value (#428).
            // Param annotations are TS-only (the plain-JS path must stay parseable as .mjs).
            // A record that declares its own typed Equals has C# write its Equals(object) over it, as
            // `Equals(obj as R)` for a class and `obj is R r && Equals(r)` for a struct: the typed one holds
            // a name of its own (TwinMethodName.TypedEquals), and the twin's `equals` asks it, where it
            // compared the members C#'s own would have (Copilot's second review of #947).
            var recordSymbol = type is RecordDeclarationSyntax ? ModelFor(type)?.GetDeclaredSymbol(type) as INamedTypeSymbol : null;
            var ownTyped = recordSymbol is not null ? ElementEquality.SelfMethod(recordSymbol) : null;
            // The base record's own typed Equals, where it declares one: C#'s synthesized Equals of a derived record
            // asks it as `base.Equals(other)`, without a virtual dispatch, and overrides it with
            // `sealed override bool Equals(Base? other) => Equals((object?)other)`, so a call bound to the base's
            // reaches what the value is. It held a name of its own, and a derived value answered by the base's
            // method alone, its own members and type unread, in a call, a contract and a List<Base> alike.
            var baseTyped = recordSymbol is { BaseType: { IsRecord: true } recordBase } ? ElementEquality.SelfMethod(recordBase) : null;
            // A struct that overrides Equals(object) has its own written with its methods, in place of this one,
            // as getHashCode's is below: both were written, and the browser kept the later (#1146).
            var writesEquals = !TwinOwnMembers.OverriddenIn(type, nameof(Equals), ModelFor(type));
            // The same comparison under a name of its own, where the struct's code asks for ValueType's.
            var asksFields = IsStruct(type) && ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol asking && BaseCalls.Of(asking, nameof(Equals)).Any();
            var writesFields = writesEquals && ownTyped is null;
            if (asksFields && writesFields)
                sb.Append(tsTypeDeclarations ? $"{Strategies.Types.StructuralEqualsStrategy.FieldsMember}(o: unknown): boolean {{ return this.equals(o); }} "
                    : $"{Strategies.Types.StructuralEqualsStrategy.FieldsMember}(o) {{ return this.equals(o); }} ");
            if (writesEquals && ownTyped is not null)
            {
                var typedName = TwinMethodName.Of(ownTyped);
                var head = tsTypeDeclarations ? "equals(o: unknown): boolean" : "equals(o)";
                // A generic one's closed type as its synthesized equality compares it: one twin class serves
                // every type argument, and `obj as R<int>` is null for an R<string> (Copilot's third review).
                var ours = type.TypeParameterList is { Parameters.Count: > 0 }
                    ? $"o instanceof {name} && {Eq.SameClosure}(this, o)"
                    : $"o instanceof {name}";
                sb.Append(IsStruct(type)
                    ? $"{head} {{ return {ours} && this.{typedName}(o); }} "
                    : $"{head} {{ return this.{typedName}({ours} ? o : null); }} ");
            }
            if (writesFields || asksFields)
            {
                var slot = writesFields ? "equals" : Strategies.Types.StructuralEqualsStrategy.FieldsMember;
                sb.Append(tsTypeDeclarations ? $"{slot}(o: unknown) {{ return o instanceof {name}"
                    : $"{slot}(o) {{ return o instanceof {name}");
                if (baseName != null) sb.Append(baseTyped is not null ? $" && super.{TwinMethodName.Of(baseTyped)}(o)" : " && super.equals(o)");
                else if (type is RecordDeclarationSyntax) sb.Append(" && o.constructor === this.constructor");
                // A generic one's closed type too: one twin class serves every type argument, so `Box<int>`
                // equalled `Box<double>` holding the same 1 (#651). The build marks each value C# names the
                // type arguments of, and an unmarked one is not taken for another type.
                if (type.TypeParameterList is { Parameters.Count: > 0 }) sb.Append($" && {Eq.SameClosure}(this, o)");
                // Each member as EqualityComparer<T>.Default compares its type (ElementEquality): an array
                // by reference, where `$eq.equals` walked it element by element (#554). A comparison
                // generated from a tuple's element types is made once, a static of the twin, where it was
                // looked up again on every call.
                var generated = new List<string>();
                string Hoist(string equality)
                {
                    generated.Add(equality);
                    return $"{name}.$equality{generated.Count - 1}";
                }
                foreach (var m in members) sb.Append($" && {ElementEquality.Compare(TypeOf(m), $"this.{m.Store}", $"o.{m.Store}", Hoist)}");
                sb.Append("; } ");
                for (var i = 0; i < generated.Count; i++)
                    sb.Append($"static $equality{i} = {generated[i]}; ");
            }
            if (baseTyped is not null)
            {
                var slot = TwinMethodName.Of(baseTyped);
                sb.Append(tsTypeDeclarations ? $"{slot}(o: unknown): boolean {{ return this.equals(o); }} " : $"{slot}(o) {{ return this.equals(o); }} ");
            }

            // with(patch): a COPY, onto the prototype (a spread would drop the methods), then the
            // members the patch names. C# copies the fields and runs no initializer, and building it
            // through the constructor ran every one of them again (#413). A record whose chain declares
            // a copy constructor copies through it, as C#'s `with` does: each level of the chain
            // carries the step its copy constructor takes (#589).
            // A copy of a GENERIC one is marked as its source was: built without the constructor, it went
            // unmarked, and an unmarked value is never taken for another closed type, so a copied
            // `Pair<double>` equalled a `Pair<int>` (#751). Marked where it is allocated, before a copy
            // constructor's body or a patch's `init` accessor runs on it: .NET's copy is of its closed
            // type throughout, and a body that compares the copy met an unmarked one (found by Copilot's
            // review of #752).
            string Closed(string allocated) =>
                type.TypeParameterList is { Parameters.Count: > 0 } ? $"{Eq.ClosingLike}({allocated}, this)" : allocated;
            if (type is RecordDeclarationSyntax record && !IsStruct(type)
                && ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol copied && ChainDeclaresCopy(copied))
            {
                sb.Append(tsTypeDeclarations
                    ? $"with(patch: any): {instanceType} {{ const $copied: any = {Closed("Object.create(Object.getPrototypeOf(this))")}; $copied.$copy(this); return Object.assign($copied, patch); }} "
                    : $"with(patch) {{ const $copied = {Closed("Object.create(Object.getPrototypeOf(this))")}; $copied.$copy(this); return Object.assign($copied, patch); }} ");
                _converter.InFileOf(record, () => sb.Append(Written(CopyStep(copied, members, baseName is not null))));
            }
            else
                sb.Append(tsTypeDeclarations ? $"with(patch: any): {instanceType} {{ return {Eq.With}(this, patch); }} "
                    : $"with(patch) {{ return {Eq.With}(this, patch); }} ");

            // The twin of a record or a struct SAYS so, which no method can: `with` and `equals` are
            // names any class may declare (an `Equals` override, a `With(...)` of its own), and a hot
            // reload carries a value's twin as its data while it leaves a class's object to its
            // initializer (dev/hot-reload-state.ts).
            sb.Append("static $record = true; ");
            // A value from the wire is built through its constructor where it holds what the wire does not carry, a
            // private field or the store of a property a derived record overrides: its initializer may read the
            // parameters, and equality compares it (hydrate.ts, #590, #2772, #2902).
            if (type is RecordDeclarationSyntax revived
                && ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol held && HoldsWhatTheWireLeavesOut(held)
                && BuiltFromTheWireWith(revived, held) is { } parameters)
                sb.Append($"static $primary = [{string.Join(", ", parameters.Select(parameter => $"'{parameter.ToCamelCase()}'"))}]; ");
            if (type is RecordDeclarationSyntax && ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol answering
                && ClassTwin.AnsweredAlone(answering) is { Count: > 0 } answered)
                sb.Append($"static $stores = {{ {string.Join(", ", answered.Select(property => $"{property.Name.ToCamelCase()}: null"))} }}; ");
            // Each interface typed Equals the type answers, to the method answering it: what a call through the
            // interface, a collection of the type and generic code ask, by the contract.
            if (ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol equatable
                && ElementEquality.ContractMap(equatable) is { } contracts)
            {
                sb.Append($"static $equatable = {contracts}; ");
                if (_converter.ContractTests(equatable) is { } tests) sb.Append($"static $equatableBy = {tests}; ");
            }
            // The interfaces a type test can ask of its values, which JavaScript cannot (#1464).
            if (ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol implementing
                && InterfaceTests.DeclaredBy(implementing) is { } interfaces)
                sb.Append($"static $interfaces = {JsExprWriter.Write(interfaces)}; ");

            // The zero C# gives a struct: `default(S)`, an array's slot, an OrDefault, and `new S()`
            // where S declares no parameterless constructor. Every struct twin carries it, built
            // without the constructor, which runs no initializer, no constructor and no static
            // constructor for a zero (C# 16.4.10): written only where the constructor did more than
            // zero, the struct's zero was a bare `new S()` everywhere else, which ran an all-optional
            // constructor (`P(int a = 1) : this(a, a)` made `default(P)` a (1, 1)) and started the
            // type's initialization, and a struct twin from another assembly zeroed through its
            // constructor's defaults (`CodeCollapse`'s Placeholder true where .NET has false).
            // Member by member: measured in bun, 2.9 ns, where Object.assign over Object.create took 40.
            // A GENERIC struct's zero takes the zero of each type argument from its caller, which alone
            // knows the closed type (`Pair.$zero(0)` for a `Pair<int>`): a member of type `T` is that
            // zero, and a `Pair<T>` passes it on. The open declaration's `T` gave null, so
            // `default(Pair<int>).First == 0` was false (found by Copilot's review of #608).
            // A mutable struct's copy, which ValueCopies takes before a write (#560): member by member,
            // shallow, as a value inside is copied when it is written in turn, and of its source's
            // closed type.
            if (IsStruct(type) && ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol valueType
                && Strategies.ValueCopies.IsMutableValue(valueType))
            {
                sb.Append(tsTypeDeclarations
                    ? $"$clone(): {instanceType} {{ const $copied: any = {Closed($"Object.create({name}.prototype)")}; "
                    : $"$clone() {{ const $copied = {Closed($"Object.create({name}.prototype)")}; ");
                foreach (var m in members) sb.Append($"$copied.{m.Store} = this.{m.Store}; ");
                sb.Append("return $copied; } ");
            }

            if (IsStruct(type))
            {
                var typeParameters = type.TypeParameterList?.Parameters.Select(parameter => parameter.Identifier.ValueText).ToList() ?? [];
                var zeros = string.Join(", ", typeParameters.Select(parameter =>
                    $"$z{parameter}{(tsTypeDeclarations ? ": any" : "")} = null"));
                sb.Append(tsTypeDeclarations
                    ? $"static $zero({zeros}): {staticType} {{ const $self: any = Object.create({name}.prototype); "
                    : $"static $zero({zeros}) {{ const $self = Object.create({name}.prototype); ");
                foreach (var m in members)
                    sb.Append($"$self.{m.Store} = {ZeroOf(m, typeParameters.Count == 0 ? null : parameter => typeParameters.Contains(parameter.Name) && parameter.TypeParameterKind == TypeParameterKind.Type ? $"$z{parameter.Name}" : null)}; ");
                sb.Append("return $self; } ");
            }

            // getHashCode: the members `equals` reads, combined, as the record's synthesized GetHashCode
            // and a struct's ValueType.GetHashCode hash them, so two values `equals` finds equal hash
            // alike by construction (#519). One the app wrote OVERRIDING it is its own, emitted with
            // its methods: a static one, or one that hides it, leaves the synthesized one in place, as
            // .NET does. A record derived from a record of this compilation combines its base's hash
            // first, which is the base's own override where it wrote one, as .NET's synthesized hash
            // calls it.
            if (!TwinOwnMembers.OverriddenIn(type, nameof(GetHashCode), ModelFor(type)))
            {
                var hashed = members.Select(m => $"this.{m.Store}");
                if (ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol { BaseType: { IsRecord: true } baseRecord }
                    && baseRecord.Locations.Any(location => location.IsInSource))
                    hashed = hashed.Prepend("super.getHashCode()");
                sb.Append(tsTypeDeclarations ? "getHashCode(): number { return $eq.hash.combine(" : "getHashCode() { return $eq.hash.combine(")
                    .Append(string.Join(", ", hashed))
                    .Append("); } ");
            }

            // The twin's own TYPED BOUNDARY: which members hydrate off the wire, and as what —
            // `$eq.hydrate` rebuilds a payload object on this prototype and coerces by this map.
            if (ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol symbol
                && HydrationSpec.Members(symbol, new HashSet<string>(), new HashSet<string>(), _converter.WrittenTwins.Wrote,
                    _converter.PairParts) is { } hydration)
            {
                if (HydrationSpec.NamesItself(hydration)) _converter.UsedHelpers.Add(Eq.Import);
                // A getter, for the reason TypeScriptEmitter's map is one: a static initializer
                // naming another class runs before an import cycle has defined it.
                sb.Append($"static get $hydration() {{ return {hydration}; }} ");
            }

            // A member kept in a store (PropertyStore, #591, #615) is written in JSON under its
            // property's name, read through the property, as System.Text.Json writes the property:
            // JSON.stringify writes an object's own properties, so a server action received `$name`
            // and bound nothing. A derived record inherits it.
            // And it writes only what the serializer writes, where it holds more (JsonContract, #745).
            var written = ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol contract ? JsonContract.Members(contract) : null;
            if (written is not null || members.Any(member => member.Store != member.Js))
            {
                var json = written is null ? $"{Eq.Json}(this)" : $"{Eq.Json}(this, {written})";
                sb.Append(tsTypeDeclarations
                    ? $"toJSON(): Record<string, unknown> {{ return {json}; }} "
                    : $"toJSON() {{ return {json}; }} ");
            }
        }

        // User-declared methods — a STATIC one keeps its modifier: a record's factory
        // (`LegalBlock.P(…)`, `Money.Zero()`) is called on the CLASS, and emitting it as an
        // instance method turns every call site into "X.p is not a function" at hydration.
        foreach (var method in type.Members.OfType<MethodDeclarationSyntax>())
        {
            // A [ServerOnly] method is no member of the twin, as a component's and a class's are not:
            // the server code in it was refused as the record's (#816).
            if (Parser.ComponentParser.StaysOnTheServer(method, inAComponent: false, ModelFor(method))) continue;
            // The non-generic IEnumerable.GetEnumerator() beside the generic one holds its name, and is
            // the same sequence (#612), and so is an explicit implementation that hands back what the
            // member holding its name answers (#1139).
            if (ModelFor(method)?.GetDeclaredSymbol(method) is IMethodSymbol declared && ExplicitImplementations.LeavesOut(declared)) continue;
            sb.Append(EmitMethod(method, name));
        }

        // A sequence is iterable as its own GetEnumerator() says (#612).
        if (ModelFor(type)?.GetDeclaredSymbol(type) is INamedTypeSymbol sequence
            && IterableTwin.IteratorOf(sequence, _converter.UsedHelpers) is { } iterator)
            sb.Append(Written(iterator));

        // An INSTANCE INDEXER, as the methods every element access bound to it calls (#427). It was
        // written into no twin, and `new Grid()[3]` read a property named "3" that nothing had.
        foreach (var indexer in type.TwinMembers().OfType<IndexerDeclarationSyntax>())
        {
            _converter.SetCurrentClass(name);
            foreach (var member in _lowering.Indexer(indexer, TsTypeOf)) sb.Append(Written(member));
        }

        // An event declared with accessors, as the methods every subscription to it calls (#1445).
        _converter.SetCurrentClass(name);
        foreach (var e in type.TwinMembers().OfType<EventDeclarationSyntax>())
            foreach (var member in _lowering.EventAccessors(e, TsTypeOf, asStatic: false)) sb.Append(Written(member));

        // OPERATOR overloads. JavaScript cannot overload `+`, so the operator becomes a static
        // method and the call site is rewritten to call it — dropping it silently made `a + b` on
        // two objects concatenate their toString()s, which is wrong output with nothing to see.
        foreach (var op in type.Members.OfType<OperatorDeclarationSyntax>())
        {
            if (Parser.ComponentParser.StaysOnTheServer(op, inAComponent: false, ModelFor(op))) continue;
            var opName = op.ParameterList.Parameters.Count == 1
                ? UnaryOperatorMethodName(op.OperatorToken.Text)
                : OperatorMethodName(op.OperatorToken.Text);
            if (opName is null) continue;
            var pars = string.Join(", ", op.ParameterList.Parameters
                .Select(p => _lowering.Param(p.Identifier.ValueText.ToJsIdentifier(), TsTypeOf(p.Type))));
            // The body is lowered as a method's (#432): an `out var` inside it is declared in front,
            // and so is a variable an expression body's pattern binds, where an ES module is strict.
            sb.Append(StaticMember(opName, pars, op.Body, op.ExpressionBody));
        }

        // CONVERSION operators — `implicit operator Money(int v)`, `explicit operator int(Money m)`.
        // A static method named for the direction: `Money.fromInt(5)`, `Money.toInt(m)`. The call
        // sites reach it through the bound tree (ValueFlow for an implicit one, the cast strategy
        // for an explicit one); without it the value crossed RAW, an int where a Money was expected.
        foreach (var conversion in type.Members.OfType<ConversionOperatorDeclarationSyntax>())
        {
            if (Parser.ComponentParser.StaysOnTheServer(conversion, inAComponent: false, ModelFor(conversion))) continue;
            var parameter = conversion.ParameterList.Parameters[0];
            // The NAME comes from the symbol wherever there is one, through the same function the
            // call site uses. The two used to compute it apart — this side compared type SYNTAX
            // (`conversion.Type.ToString() == name`) and the call site compared SYMBOLS — so a
            // conversion written with a qualified name emitted `toMoney` and was called as
            // `fromInt`. Undefined at runtime, with a green build.
            var opName = ModelFor(conversion)?.GetDeclaredSymbol(conversion) is { } symbol
                ? ConversionNameFor(symbol)
                : ConversionMethodName(
                    conversion.Type.ValueText() == name ? parameter.Type!.ValueText() : conversion.Type.ValueText(),
                    from: conversion.Type.ValueText() == name);
            var par = _lowering.Param(parameter.Identifier.ValueText.ToJsIdentifier(), TsTypeOf(parameter.Type));
            sb.Append(StaticMember(opName, par, conversion.Body, conversion.ExpressionBody));
        }

        // Static STORES — `public static readonly CodePosition Start = new(0, 0);`, the other half of
        // the "well-known value" idiom, which nothing emitted: `CodePosition.start` was undefined, so
        // every comparison against the origin silently failed. A field, an auto-property (one with a
        // custom setter is behaviour, which a plain field would throw away, so it keeps its own
        // accessors below), the store a property guards with `field` (#483), and a field-like event,
        // in SOURCE ORDER (TypeInitializer.Stores), which is the order C# initializes them in.
        //
        // Absent an initialiser the member takes its TYPE's default, not `undefined`: C# gives
        // `static int Count { get; set; }` a 0, and a twin answering undefined disagrees with the
        // server about a number.
        //
        // And when one of them can observe another (an initializer that is not a constant, a zero that
        // constructs, or a static constructor), every static starts at its zero and the initializers
        // run in declaration order, on first use (TypeInitializer, #417): written in place,
        // `static first = new Early()` ran Early's constructor before `static seed = 3` was defined, and
        // read NaN. A constant is its value wherever it stands, and never initializes.
        var ordered = TypeInitializer.Orders(type, ModelFor);
        _converter.SetCurrentClass(name);
        foreach (var member in type.TwinMembers())
        {
            if (member is FieldDeclarationSyntax constant && constant.Modifiers.Any(SyntaxKind.ConstKeyword))
                foreach (var variable in constant.Declaration.Variables)
                    sb.Append($"static {variable.SlotOf(ModelFor(variable))} = "
                        + $"{(variable.Initializer is { } init ? StaticValue(init, constant.Declaration.Type) : DefaultOf(constant.Declaration.Type))}; ");
            else if (!ordered)
                foreach (var store in TypeInitializer.StoresOf(member, ModelFor))
                {
                    var value = store.Initializer is { } init ? StaticValue(init, store.Type) : DefaultOf(store.Type);
                    sb.Append($"static {store.Name}{NullStartAnnotation(value, store.Type)} = {value}; ");
                }
        }
        if (ordered)
            foreach (var member in TypeInitializer.Members(type, name, TypeInitializer.Collect(type, ModelFor, TsTypeOf, typeSyntax => DefaultOf(typeSyntax), StaticValue),
                         _converter, _lowering, _annotations, JsLayout.Compact))
                sb.Append(Written(member));
        foreach (var member in StaticsAClassHides.HandedOn(type, ModelFor(type), _annotations)) sb.Append(Written(member));

        // PROPERTIES with a body — computed, on the instance (`Start => Anchor <= Focus ? … : …`)
        // or static (`static Foo Empty => …`, the factory idiom). A record is a value with
        // BEHAVIOUR; emitting only its positional members threw the behaviour away.
        foreach (var property in type.TwinMembers().OfType<PropertyDeclarationSyntax>())
        {
            // An enumerator's explicit IEnumerator.Current beside its generic one holds its name (#612), and
            // so does a member an explicit property hands off to (#1139).
            if (ModelFor(property)?.GetDeclaredSymbol(property) is IPropertySymbol declared && ExplicitImplementations.LeavesOut(declared)) continue;
            sb.Append(ComputedProperty(property, name));
        }

        // The DEFAULT INTERFACE MEMBERS the type relies on (#414): JavaScript has no interface to
        // hold them, so a record or a struct that did not declare one had no such member at all.
        new RecordDefaults(this, sb, name, tsTypeDeclarations).WriteAll(type);

        // .NET record ToString ("Name { X = …, Y = … }") unless the user overrode it (any other member
        // named ToString is EQ1007's, #1146, where it took this one's place in silence): the members
        // PrintMembers writes, a base's first, each once (#546), and `Name { }` for none, as .NET
        // writes it, where the twin wrote two spaces. The runtime's record text writes it, each member
        // as a concatenation would (#454): a template hole wrote JavaScript's own text of each. A
        // plain struct is no record: it writes its full name, as ValueType.ToString does (#570). A
        // record whose PrintMembers is the app's own writes what that one prints (OwnPrintMembers, #3176), and
        // one over a record whose ToString is sealed is given none, and inherits that one's.
        var self = ModelFor(type)?.GetDeclaredSymbol(type) as INamedTypeSymbol;
        if (!TwinOwnMembers.OverriddenIn(type, nameof(ToString), ModelFor(type)) && !DefaultText.IsSealedInABase(self))
        {
            var plainStruct = type is StructDeclarationSyntax
                && self is not null
                    ? DefaultText.Answered(self, _converter.UsedHelpers)
                    : null;
            sb.Append(plainStruct is not null
                ? $"toString(){(tsTypeDeclarations ? ": string" : "")} {{ return {JsExprWriter.Write(plainStruct)}; }} "
                : OwnPrintMembers.CalledBy(self) is { } printed
                    ? $"toString() {{ {Through(printed, JsStringLiteral.Quote(printedName + " { "))} }} "
                    : $"toString() {{ return {_converter.RecordText("this", printedName, Printed(type))}; }} ");
        }
        sb.Append(PrintMembers(type, self, tsTypeDeclarations));
        // What `base.ToString()` answers of it, where the type or a base of it writes one (#2985).
        if (self is not null)
        {
            if (DefaultText.NameAsked(self) is { } asked)
                sb.Append($"{DefaultText.NameMember}(){(tsTypeDeclarations ? ": string" : "")} {{ return {JsStringLiteral.Quote(asked)}; }} ");
            if (DefaultText.ArePrintedAsked(self))
                sb.Append($"{DefaultText.PrintedMember}({_lowering.Param("$n", "string")}){(tsTypeDeclarations ? ": string" : "")} "
                    + $"{{ {(OwnPrintMembers.CalledBy(self) is { } prints ? Through(prints, "$n + ' { '") : $"return {_converter.RecordTextUnder("$n", "this", Printed(type))};")} }} ");
        }

        sb.Append('}');
        return sb.ToString();
    }

    /// <summary>A record's text by the <c>PrintMembers</c> it goes through, <paramref name="printed"/>, over
    /// <paramref name="opening"/>: the name it is written under and the brace.</summary>
    private static string Through(IMethodSymbol printed, string opening) =>
        $"const $b = {Eq.StringBuilder}({opening}); if (this.{TwinMethodName.Of(printed)}($b)) $b.append(' '); return $b.append('}}').toString();";

    /// <summary>
    /// The <c>PrintMembers</c> C# writes for a record that declares none, where its twin has to hold one (<see cref="OwnPrintMembers"/>):
    /// the base's first, by the base's own where that one is held too, and then the record's. Nothing for a record with
    /// none of its own to print, which has its base's.
    /// </summary>
    private string PrintMembers(TypeDeclarationSyntax type, INamedTypeSymbol? self, bool tsTypeDeclarations)
    {
        if (self is null || OwnPrintMembers.CalledBy(self) is not { } method || OwnPrintMembers.DeclaredIn(self)) return "";
        var throughBase = OwnPrintMembers.CalledBy(self.BaseType) is not null;
        var members = (throughBase ? PrintedOwn(self) : Printed(type)).ToList();
        if (members.Count == 0 && throughBase) return "";
        var name = TwinMethodName.Of(method);
        var before = throughBase ? $"if (super.{name}($b)) $b.append(', '); " : "";
        var own = members.Count == 0 ? "return false;" : $"$b.append({_converter.MembersText("this", members)}); return true;";
        return $"{name}({_lowering.Param("$b", "any")}){(tsTypeDeclarations ? ": boolean" : "")} {{ {before}{own} }} ";
    }

    /// <summary>
    /// The members a record's text prints, as PrintMembers writes them: its base's first, then its
    /// own, as the symbol lists them (TypeSymbolExtensions.PrintedMembers, which the runtime's text of a
    /// data twin reads too): every public instance field, and every public instance property with a
    /// getter, whatever the getter's own accessibility, a computed one included, the positional ones in
    /// their parameters' order. An override of a property its base declares is the base's to print.
    /// The twin dropped `{ private get; set; }` (.NET prints it) and printed an override a second time
    /// (`Derived { V = 2, V = 2, W = 3 }`). A struct prints its own the same way. Without a model, the
    /// public fields and properties of the declaration.
    /// </summary>
    /// <param name="type">The declaration of the record.</param>
    /// <param name="closed">The record as the one that derives from it closes it, whose members have the types it gives them: the
    /// <c>Value</c> of a <c>Boxed&lt;Tone&gt;</c> is a <c>Tone</c> in a record that derives from it (#3365).</param>
    private IEnumerable<(string Name, ITypeSymbol? Type)> Printed(TypeDeclarationSyntax type, INamedTypeSymbol? closed = null)
    {
        var self = closed ?? ModelFor(type)?.GetDeclaredSymbol(type) as INamedTypeSymbol;
        if (type is RecordDeclarationSyntax
            && self is { BaseType: { } parent }
            && parent.ReadDeclarations().Select(reference => reference.GetSyntax())
                .OfType<TypeDeclarationSyntax>().FirstOrDefault(declaration => CanEmit(declaration, parent)) is { } baseDeclaration)
        {
            foreach (var inherited in Printed(baseDeclaration, parent)) yield return inherited;
        }
        if (self is not null)
        {
            foreach (var own in PrintedOwn(self)) yield return own;
            yield break;
        }
        foreach (var member in type.ValueMembers(null))
            if (type is RecordDeclarationSyntax && member.Declaration is ParameterSyntax) yield return (member.Display, null);
        foreach (var member in type.TwinMembers())
        {
            switch (member)
            {
                case FieldDeclarationSyntax field when field.Modifiers.Any(SyntaxKind.PublicKeyword)
                    && !field.Modifiers.Any(SyntaxKind.StaticKeyword) && !field.Modifiers.Any(SyntaxKind.ConstKeyword):
                    foreach (var variable in field.Declaration.Variables)
                        yield return (variable.Identifier.ValueText, null);
                    break;
                case PropertyDeclarationSyntax property when property.Modifiers.Any(SyntaxKind.PublicKeyword)
                    && !property.Modifiers.Any(SyntaxKind.StaticKeyword) && !property.Modifiers.Any(SyntaxKind.OverrideKeyword)
                    && (property.ExpressionBody is not null
                        || property.AccessorList?.Accessors.Any(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration)) == true):
                    yield return (property.Identifier.ValueText, null);
                    break;
            }
        }
    }

    /// <summary>
    /// The members a record prints of its own, in the order of their declarations, which puts the properties a record makes of
    /// its parameters first, and a positional member the body declares where the body declares it
    /// (<c>record Box(int X, int Y) { public int X … }</c> prints <c>Y = …, X = …</c>, as .NET does).
    /// </summary>
    internal static IEnumerable<(string Name, ITypeSymbol? Type)> PrintedOwn(INamedTypeSymbol record) =>
        record.PrintedMembers().Where(member => member is not IPropertySymbol { IsOverride: true })
            .OrderBy(member => member.ReadDeclarations().FirstOrDefault()?.Span.Start ?? int.MaxValue)
            .Select(member => (member.Name,
                member switch { IFieldSymbol field => field.Type, IPropertySymbol property => property.Type, _ => null }));

    /// <summary>
    /// Whether a value of <paramref name="type"/> holds what the wire, which carries each public property once, says nothing
    /// of, its own or a base record's: a field, and the compiler's field behind a property that is not public or that a more
    /// derived record overrides, each of which C#'s equality compares.
    /// </summary>
    private static bool HoldsWhatTheWireLeavesOut(INamedTypeSymbol type)
    {
        var overridden = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        for (var at = type; at is not null && at.Locations.Any(location => location.IsInSource); at = at.BaseType)
        {
            if (at.GetMembers().OfType<IFieldSymbol>().Any(field => !field.IsStatic && (!field.IsImplicitlyDeclared
                    || field.AssociatedSymbol is IPropertySymbol property
                        && (property.DeclaredAccessibility != Accessibility.Public || overridden.Contains(property.OriginalDefinition)))))
                return true;
            foreach (var property in at.GetMembers().OfType<IPropertySymbol>())
                if (property.OverriddenProperty is { } below) overridden.Add(below.OriginalDefinition);
        }
        return false;
    }

    /// <summary>
    /// The parameters of the constructor a record from the wire is built through, by name: its primary constructor's, or
    /// the one <c>System.Text.Json</c> would call, its public one that takes nothing or else its only one. Null for a record
    /// with several and none that takes nothing, which that serializer refuses, and for a record struct with no primary
    /// one, which starts at its zero.
    /// </summary>
    private static IEnumerable<string>? BuiltFromTheWireWith(RecordDeclarationSyntax type, INamedTypeSymbol symbol)
    {
        if (type.ParameterList is { Parameters: { Count: > 0 } primary }) return primary.Select(parameter => parameter.Identifier.ValueText);
        if (IsStruct(type)) return null;
        var constructors = symbol.InstanceConstructors
            .Where(constructor => constructor.DeclaredAccessibility == Accessibility.Public && !IsCopyConstructor(constructor)).ToList();
        var chosen = constructors.FirstOrDefault(constructor => constructor.Parameters.IsEmpty)
            ?? (constructors.Count == 1 ? constructors[0] : null);
        return chosen?.Parameters.Select(parameter => parameter.Name);
    }

    /// <summary>A struct, or a record struct, whose declaration is a record's.</summary>
    internal static bool IsStruct(TypeDeclarationSyntax type) =>
        type is StructDeclarationSyntax
        || type is RecordDeclarationSyntax record && record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword);

    /// <summary>A value member's type, as the model binds its declaration's type syntax.</summary>
    private ITypeSymbol? TypeOf(ValueMember member)
    {
        var syntax = member.Declaration switch
        {
            ParameterSyntax { Type: { } type } => type,
            PropertyDeclarationSyntax property => property.Type,
            VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax declaration } => declaration.Type,
            _ => null,
        };
        return syntax is null ? null : ModelFor(syntax)?.GetTypeInfo(syntax).Type;
    }

    /// <summary>A member's zero, the value <c>default</c> gives it, a type parameter's taken from
    /// <paramref name="typeParameter"/> where the struct's <c>$zero</c> is handed one.</summary>
    private string ZeroOf(ValueMember member, Func<ITypeParameterSymbol, string?>? typeParameter = null) => member.Declaration switch
    {
        ParameterSyntax { Type: { } type } => DefaultOf(type, typeParameter),
        PropertyDeclarationSyntax property => DefaultOf(property.Type, typeParameter),
        VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax declaration } => DefaultOf(declaration.Type, typeParameter),
        _ => "null",
    };

    /// <summary>
    /// A property with a setter body and no getter at all (<c>int Twice { set => Stored = value * 2; }</c>),
    /// which a twin writes as a setter alone. It was dropped with every property whose getter had no
    /// body, a default interface member included (found in review, #418). A property with an
    /// automatic getter and a setter body is not one: its getter reads a backing field the value
    /// members hold.
    /// </summary>
    private static bool IsSetterOnly(PropertyDeclarationSyntax property) =>
        property.ExpressionBody is null
        && property.AccessorList?.Accessors is { } accessors
        && accessors.All(a => a.Keyword.Text is "set" or "init")
        && accessors.Any(a => a.Body is not null || a.ExpressionBody is not null);

    /// <summary>A property's getter body, an expression or a block, when it has one.</summary>
    private static SyntaxNode? ComputedGetter(PropertyDeclarationSyntax property) =>
        (SyntaxNode?)property.ExpressionBody?.Expression
        ?? property.AccessorList?.Accessors.FirstOrDefault(a => a.Keyword.Text == "get") switch
        {
            { ExpressionBody: { } arrow } => arrow.Expression,
            { Body: { } block } => block,
            _ => null,
        };

    /// <summary>
    /// A property's accessors on the twin's prototype: a computed one's getter, and its setter where it
    /// has one with a body (an interface's default property writes through its other members, found in
    /// review, #418); a static <c>field</c> store's automatic getter (#483); and the accessors the
    /// compiler writes for an instance property (<see cref="PropertyStore.CompilerAccessors"/>, the class
    /// path's too): over the store of one that keeps one (#591, #615), and the half an override inherits,
    /// forwarded to <c>super</c>. Nothing for an auto-property held under its own name.
    /// </summary>
    private string ComputedProperty(PropertyDeclarationSyntax property, string className)
    {
        var getter = ComputedGetter(property);
        var isStatic = property.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword));
        // A static `field` store's automatic getter reads the store (#483).
        var readsItsStore = getter is null && isStatic
            && Strategies.Expressions.FieldExpressionStrategy.UsesBackingField(property);
        var compilers = isStatic
            ? []
            : PropertyStore.CompilerAccessors(property, ModelFor(property), "", _lowering.Param("value", TsTypeOf(property.Type))).ToList();
        if (getter is null && !IsSetterOnly(property) && !readsItsStore && compilers.Count == 0) return "";
        _converter.SetCurrentClass(className);
        var prefix = isStatic ? "static " : "";
        var propertyName = property.Identifier.ValueText.ToCamelCase();
        // Both accessors are lowered as a method's body is (#432), so a variable an expression body's
        // pattern binds is declared in front of its use, as it is in a class.
        var text = getter switch
        {
            null when readsItsStore => Own(JsClassMember.Getter(prefix, propertyName, "",
                JsStatement.Return(JsExpr.ThisMember(Strategies.Expressions.FieldExpressionStrategy.BackingSlot(property))))),
            null => "",
            BlockSyntax block => Own(JsClassMember.Getter(prefix, propertyName, "", _lowering.AccessorBody(block))),
            _ => Own(JsClassMember.Getter(prefix, propertyName, "",
                _lowering.Body(null, (ExpressionSyntax)getter))),
        };
        var setter = property.AccessorList?.Accessors.FirstOrDefault(a => a.Keyword.Text is "set" or "init");
        var setterBody = setter?.ExpressionBody is { } arrow
            ? _lowering.ExpressionBody(arrow.Expression, returns: false)
            : setter?.Body is { } setterBlock
                ? _lowering.AccessorBody(setterBlock)
                : null;
        if (setterBody is not null)
            text += Own(JsClassMember.Setter(prefix, propertyName, _lowering.Param("value", TsTypeOf(property.Type)), setterBody));
        foreach (var accessor in compilers) text += Own(accessor);
        return text;
    }

    /// <summary>An operator or a conversion as the static method its call sites reach, its body
    /// lowered as a method's (#432).</summary>
    private string StaticMember(string name, string parameters, BlockSyntax? block, ArrowExpressionClauseSyntax? arrow) =>
        Own(JsClassMember.Method("static ", name, "", parameters, "",
            _lowering.Body(block, arrow?.Expression)));

    /// <summary>A member in the one-line layout this emitter writes a class in, and the space after it.</summary>
    private static string Written(JsClassMember member) => JsMemberWriter.Write(member, JsLayout.Compact) + " ";

    /// <summary>
    /// Whether <paramref name="type"/>, or a record of this compilation it derives from, declares a copy
    /// constructor: its one parameter of its own type, which `with` copies through in C# (#589).
    /// </summary>
    private static bool ChainDeclaresCopy(INamedTypeSymbol type)
    {
        for (var at = type; at is { IsRecord: true, TypeKind: TypeKind.Class } && at.Locations.Any(location => location.IsInSource);
             at = at.BaseType)
            if (DeclaredCopy(at) is not null) return true;
        return false;
    }

    private static IMethodSymbol? DeclaredCopy(INamedTypeSymbol type) =>
        type.InstanceConstructors.FirstOrDefault(constructor => !constructor.IsImplicitlyDeclared && IsCopyConstructor(constructor));

    /// <summary>Whether a constructor is a record's copy constructor: one parameter, of the record's own
    /// type. The one rule the twin's constructor (which no copy constructor is a branch of) and `with`'s
    /// copy step read.</summary>
    internal static bool IsCopyConstructor(IMethodSymbol constructor) =>
        constructor is { MethodKind: MethodKind.Constructor, IsStatic: false, ContainingType.IsRecord: true, Parameters: [{ } parameter] }
        && SymbolEqualityComparer.Default.Equals(parameter.Type, constructor.ContainingType);

    /// <summary>
    /// The step `with` copies one level of a record through, as its copy constructor builds the copy in
    /// C# (#589). The synthesized one runs its base's step, then copies the level's own members from the
    /// original. A declared one starts the level's members at their zero, then runs its base's step with
    /// what its `: base(…)` passes (a base whose chain declares none copies every member it holds, as its
    /// synthesized constructor does), and then its body. Neither runs an initializer: C# runs none in a
    /// copy, so the twin's `with` copied the members a declared constructor never assigns, and never ran
    /// its body.
    /// </summary>
    private JsClassMember CopyStep(INamedTypeSymbol self, IReadOnlyList<ValueMember> members, bool hasBase)
    {
        var declared = DeclaredCopy(self)?.ReadDeclarations()
            .Select(reference => reference.GetSyntax()).OfType<ConstructorDeclarationSyntax>().FirstOrDefault();
        var parameter = declared?.ParameterList.Parameters[0].Identifier.ValueText.ToJsIdentifier() ?? "original";
        var original = JsExpr.Identifier(parameter);
        var baseCopies = hasBase && self.BaseType is { } baseType && ChainDeclaresCopy(baseType);
        JsStatement Assign(string store, JsExpr value) => JsStatement.Expression(JsExpr.Binary(JsExpr.ThisMember(store), "=", value));
        JsStatement BaseStep(JsExpr passed) => JsStatement.Expression(JsExpr.Call(JsExpr.Member(JsExpr.Identifier("super"), "$copy"), [passed]));

        var statements = new List<JsStatement>();
        var zeros = members.Select(member => Assign(member.Store, JsExpr.Literal(ZeroOf(member)))).ToList();
        if (declared is null)
        {
            // Only a level whose base's chain declares a copy constructor carries a synthesized step, and
            // that constructor is the app's code, which can reach this level through a virtual member. C#
            // has zeroed the whole object before it runs, so this level's zeros come first, then the base's
            // step, then the copy of this level's members (found by Copilot's second review of #697).
            statements.AddRange(zeros);
            statements.Add(BaseStep(original));
            statements.AddRange(members.Select(member => Assign(member.Store, JsExpr.Member(original, member.Store))));
        }
        else
        {
            // C# zeroes the whole object before any copy constructor runs, so a base's declared step, which
            // can reach this level through a virtual member, meets this level's zeros: they come first.
            // A base whose chain declares none runs no code of the app's, and copies every member the
            // original holds, this level's among them, so there the zeros come after it.
            var passed = declared.Initializer is { ArgumentList.Arguments: [var argument] }
                ? _converter.ConvertIr(argument.Expression)
                : original;
            if (baseCopies)
            {
                statements.AddRange(zeros);
                statements.Add(BaseStep(passed));
            }
            else
            {
                if (hasBase)
                    statements.Add(JsStatement.Expression(JsExpr.Call(JsExpr.Member(JsExpr.Identifier("Object"), "assign"),
                        [JsExpr.This, passed])));
                statements.AddRange(zeros);
            }
            if (declared.Body is { Statements.Count: > 0 } block)
                statements.AddRange(_converter.ConvertBlockIr(block) is JsBlock converted ? converted.Statements : [_converter.ConvertBlockIr(block)]);
            else if (declared.ExpressionBody is { } arrow)
                statements.AddRange(_lowering.ExpressionBody(arrow.Expression, returns: false).Statements);
        }
        return JsClassMember.Method("", "$copy", "", _annotations ? $"{parameter}: any" : parameter, "", JsStatement.Block(statements));
    }

    /// <summary>The name of the type being written when it declares a static constructor, which its static
    /// members start before anything else (<see cref="TypeInitializer.StartedIn"/>); null otherwise.</summary>
    private string? _startsInitialization;

    /// <summary>A member of the type being written, starting its initialization first where the type
    /// declares a static constructor.</summary>
    private string Own(JsClassMember member) => Written(_startsInitialization is { } type
        ? TypeInitializer.StartedIn(member, type, new HashSet<string>())
        : member);

    /// <summary>
    /// The base record (if any) from a primary-constructor base clause (<c>record Dog(…) : Animal(Name)</c>):
    /// its name (generics erased) and the clause, whose arguments the twin's constructor passes (<see cref="TwinConstructor"/>). A base record named without
    /// arguments (<c>record Dog : Animal;</c>) is extended with a <c>super()</c> of what C# hands it, nothing or the empty
    /// array of a params parameter (<see cref="Strategies.BoundArguments.ToImplicitBase"/>), since it has a constructor
    /// that call reaches: it was dropped, and the derived twin had none of its base's
    /// members, the defaults it takes included (found in review, #418). Only a base with a twin is
    /// extended, or <c>extends</c> would name a module nothing writes (#428). Interfaces yield none.
    /// </summary>
    private (string? BaseName, PrimaryConstructorBaseTypeSyntax? Clause) BaseInfo(TypeDeclarationSyntax type)
    {
        var primary = type.BaseList?.Types.OfType<PrimaryConstructorBaseTypeSyntax>().FirstOrDefault();
        if (primary == null)
        {
            if (type.BaseList?.Types.FirstOrDefault() is SimpleBaseTypeSyntax simple
                && ModelFor(simple)?.GetSymbolInfo(simple.Type).Symbol is INamedTypeSymbol { TypeKind: TypeKind.Class } baseType
                && EmitsTwin(baseType))
            {
                return (simple.Type.TwinTypeName(ModelFor(simple)), null);
            }
            return (null, null);
        }
        return (primary.Type.TwinTypeName(ModelFor(primary)), primary);
    }

    /// <summary>
    /// The static-method name an operator becomes. Named for the operation, not for the CLR's
    /// <c>op_Addition</c> mangling: the emitted class is read by people too.
    /// </summary>
    /// <summary>
    /// What a conversion is CALLED, from the symbol — the one place that decides it, so the emitted
    /// method and every call site cannot drift apart. Direction is symbol equality against the
    /// declaring type, and the other side's name uses the minimally-qualified display the call site
    /// has always used. A generic type's is named as it is declared, by its type parameter: a call reaches it closed over
    /// a type, and asked for <c>fromInt</c> where the class has <c>fromT</c> (#3332).
    /// </summary>
    internal static string ConversionNameFor(IMethodSymbol conversion)
    {
        conversion = conversion.OriginalDefinition;
        var toSelf = SymbolEqualityComparer.Default.Equals(
            conversion.ReturnType, conversion.ContainingType);
        var other = toSelf ? conversion.Parameters[0].Type : conversion.ReturnType;
        return ConversionMethodName(
            other.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat), from: toSelf);
    }

    internal static string? OperatorMethodName(string token) => token switch
    {
        "+" => "opAdd",
        "-" => "opSubtract",
        "*" => "opMultiply",
        "/" => "opDivide",
        "%" => "opModulo",
        "==" => "opEquals",
        "!=" => "opNotEquals",
        "<" => "opLessThan",
        ">" => "opGreaterThan",
        "<=" => "opLessOrEqual",
        ">=" => "opGreaterOrEqual",
        "&" => "opAnd",
        "|" => "opOr",
        "^" => "opXor",
        "<<" => "opLeftShift",
        ">>" => "opRightShift",
        ">>>" => "opUnsignedRightShift",
        _ => null,
    };

    /// <summary>A UNARY operator's method, named by what it does so it cannot collide with the
    /// binary operator spelled with the same token (`-m` is opNegate, `a - b` is opSubtract). A step's
    /// (`++`, `--`) is a unary operator too, which every step of its type calls, a local's and an
    /// indexer's alike: it was written into no twin, and `c++` stepped an object into NaN. `true` and `false`, which
    /// a condition and `&amp;&amp;` and `||` over the type call, are too (#2898).</summary>
    internal static string? UnaryOperatorMethodName(string token) => token switch
    {
        "-" => "opNegate",
        "+" => "opPlus",
        "!" => "opNot",
        "~" => "opComplement",
        "++" => "opIncrement",
        "--" => "opDecrement",
        "true" => "opTrue",
        "false" => "opFalse",
        _ => null,
    };

    /// <summary>
    /// A CONVERSION operator's method: <c>from</c> the source type when it produces the declaring
    /// type, <c>to</c> the target type when it consumes it — named by the C# keyword or type name
    /// the author wrote (`int` → Int, `Money` → Money), the same text a symbol displays, so the
    /// emitter (syntax) and the call site (bound tree) agree without a table.
    /// </summary>
    internal static string ConversionMethodName(string typeText, bool from)
    {
        var bare = typeText.Trim().TrimEnd('?');
        var dot = bare.LastIndexOf('.');
        if (dot >= 0) bare = bare[(dot + 1)..];

        // A CONSTRUCTED type is not an identifier. `List<int>` reached here verbatim and produced
        // `fromList<int>` — emitted as a method name and used as one by the call site, which no
        // JavaScript parser accepts. Every segment of the type becomes part of the name instead, so
        // `List<int>` is `fromListInt` and `Dictionary<string, int>` is `fromDictionaryStringInt`:
        // still readable, still deterministic, and different constructed types stay different names.
        var parts = bare.Split(new[] { '<', '>', ',', ' ', '[', ']', '.', '?' },
            System.StringSplitOptions.RemoveEmptyEntries);
        var identifier = string.Concat(parts.Select(part =>
            part.Length == 0 ? part : char.ToUpperInvariant(part[0]) + part[1..]));

        return (from ? "from" : "to") + identifier;
    }

    /// <summary>
    /// A record's or a struct's method, its own or a default an interface supplies, lowered as a
    /// class's is (<see cref="MethodLowering"/>, #432): an async method, an iterator, an out or ref
    /// parameter and an expression body's pattern variable went through a copy here that handled
    /// none of them. Typed only in the .ts emission, where a record's methods are its behaviour and an
    /// untyped parameter ends the checking on the way in; the conformance harness runs the same class
    /// as plain `.mjs`, where an annotation is a parse error rather than a type.
    /// </summary>
    private string EmitMethod(MethodDeclarationSyntax method, string className)
    {
        _converter.SetCurrentClass(className);
        return _lowering.Method(method, asStatic: false, TsTypeOf,
            returns: type => _annotations ? TupleReturn(type) : "") is { } member ? Own(member) : "";
    }

    /// <summary>
    /// The return annotation of a method that returns a TUPLE, and nothing for any other: a tuple
    /// crosses as an array literal, which TypeScript reads as an array of the union of its elements,
    /// so its type is said (TypeScriptEmitter.TupleReturn has the class path's twin). Each element
    /// through the rule a member's type takes, so an enum among them is the member string it crosses
    /// as, where the whole tuple's name wrote the enum's C# spelling, a type TypeScript does not have.
    /// </summary>
    private string TupleReturn(TypeSyntax returnType)
    {
        var tuple = returnType as TupleTypeSyntax ?? (returnType as NullableTypeSyntax)?.ElementType as TupleTypeSyntax;
        if (tuple is null) return "";
        var elements = "[" + string.Join(", ", tuple.Elements.Select(element =>
            TypeDeclarationExtensions.TsTypeFor(element.Type, ModelFor(element.Type)))) + "]";
        return ": " + (returnType is NullableTypeSyntax ? TypeScriptEmitter.OrNull(elements) : elements);
    }

    /// <summary>The defaults a record or a struct takes, written as its own members are.</summary>
    private sealed class RecordDefaults(RecordTypeEmitter emitter, StringBuilder sb, string className, bool tsTypeDeclarations)
        : DefaultMemberWriter(emitter._converter, emitter.ModelFor)
    {
        protected override void Method(MethodDeclarationSyntax method) => sb.Append(emitter.EmitMethod(method, className));

        protected override void Property(PropertyDeclarationSyntax property) => sb.Append(emitter.ComputedProperty(property, className));

        protected override void Indexer(IndexerDeclarationSyntax indexer)
        {
            emitter._converter.SetCurrentClass(className);
            foreach (var lowered in emitter._lowering.Indexer(indexer, emitter.TsTypeOf)) sb.Append(Written(lowered));
        }

        protected override void Event(EventDeclarationSyntax e)
        {
            emitter._converter.SetCurrentClass(className);
            foreach (var member in emitter._lowering.EventAccessors(e, emitter.TsTypeOf, asStatic: false)) sb.Append(Written(member));
        }

        protected override void Delegated(ISymbol implementation, string name, IReadOnlyList<string> parameters, string call) =>
            sb.Append(implementation is IMethodSymbol
                ? $"{name}({string.Join(", ", parameters.Select(p => tsTypeDeclarations ? $"{p}: any" : p))}) {{ return {call}; }} "
                : $"get {name}() {{ return {call}; }} ");
    }
}
