using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.CodeGen.Strategies.Linq;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;
using eQuantic.UI.Compiler.CodeGen.Strategies.Invocation;
using eQuantic.UI.Compiler.CodeGen.Strategies.UI;
using eQuantic.UI.Compiler.CodeGen.Strategies.Types;
using eQuantic.UI.Compiler.CodeGen.Strategies.Special;
using eQuantic.UI.Compiler.CodeGen.Strategies.Statements;
using eQuantic.UI.Compiler.CodeGen.Strategies.Primitives;
using eQuantic.UI.Compiler.CodeGen.Strategies.Async;   
using eQuantic.UI.Compiler.CodeGen.Registry;

using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Robust C# to JavaScript expression converter using Roslyn AST
/// </summary>
public class CSharpToJsConverter
{
    private readonly StrategyRegistry _strategyRegistry;
    private readonly StatementStrategyRegistry _statementRegistry;
    private readonly ConversionContext _context;
    private SemanticModel? _semanticModel;

    public CSharpToJsConverter()
    {
        _context = new ConversionContext
        { 
            Converter = this,
            SemanticHelper = new SemanticHelper(null)
        };
        _strategyRegistry = new StrategyRegistry();
        _statementRegistry = new StatementStrategyRegistry();

        RegisterStrategies();
    }
    
    /// <summary>The model in force, for an emitter that must ASK what a default refers to.</summary>
    internal SemanticModel? Model => _semanticModel;

    /// <summary>The build being written, where one is known.</summary>
    internal Compilation? Compilation => _context.SemanticModel?.Compilation ?? _context.ProjectCompilation;

    /// <summary>What the code being converted means, read once for each question.</summary>
    internal SemanticHelper SemanticHelper => _context.SemanticHelper;

    /// <summary>See <see cref="ConversionContext.SymbolsAreAuthoritative"/> — set true by hosts
    /// that hand over the project's COMPLETE compilation (SDK build, design session, test
    /// harnesses that compile their snippets). Survives <see cref="Reset"/>: it describes the
    /// host, not the file.</summary>
    public bool SymbolsAreAuthoritative
    {
        get => _context.SymbolsAreAuthoritative;
        set => _context.SymbolsAreAuthoritative = value;
    }

    /// <summary>See <see cref="ConversionContext.ProjectCompilation"/>. Survives <see cref="Reset"/>
    /// too: it describes the host, not the file.</summary>
    internal Compilation? ProjectCompilation
    {
        get => _context.ProjectCompilation;
        set => _context.ProjectCompilation = value;
    }

    /// <summary>See <see cref="ConversionContext.ResourceIds"/>.</summary>
    internal Services.ResourceCatalogIds? ResourceIds
    {
        get => _context.ResourceIds;
        set => _context.ResourceIds = value;
    }

    /// <summary>See <see cref="ConversionContext.Capabilities"/>.</summary>
    internal IReadOnlyDictionary<string, string> Capabilities
    {
        get => _context.Capabilities;
        set => _context.Capabilities = value;
    }

    /// <summary>See <see cref="ConversionContext.AppServices"/>.</summary>
    internal Services.ServiceRegistrations AppServices
    {
        get => _context.AppServices;
        set => _context.AppServices = value;
    }

    /// <summary>What says the app's own classes for the SDK's capabilities to the library, in the module being written — see
    /// <see cref="AppCapabilities"/>.</summary>
    internal AppCapabilities AppCapabilities(Services.RuntimeModules? modules, Func<IEnumerable<string>, IReadOnlyList<JsImport>> runtimeImports) =>
        new(modules, _context, runtimeImports);

    /// <summary>The key a resolution in the browser names — see <see cref="BrowserServices.Key"/>.</summary>
    internal string ServiceKey(string key, ITypeSymbol? service, string? requiredBy, SyntaxNode at, bool mayBePassed) =>
        BrowserServices.Key(key, service, requiredBy, at, _context, mayBePassed);

    public void SetSemanticModel(SemanticModel? semanticModel)
    {
        _semanticModel = semanticModel;
        _context.SemanticModel = semanticModel;
        _context.SemanticHelper = new SemanticHelper(semanticModel);
    }

    public void SetCurrentClass(string? className)
    {
        _context.CurrentClassName = className;
    }

    /// <summary>
    /// Converts with the model of <paramref name="node"/>'s file in force, and puts this one back as
    /// it was, the correspondences it holds included. A default interface member is written into
    /// every class that relies on it, and its body lives in the interface's file, which a model
    /// answers for only when it is that file's (#414). A file outside the compilation converts
    /// under the model in force, which answers nothing for it.
    /// </summary>
    public void InFileOf(SyntaxNode node, Action convert)
    {
        if (_semanticModel is not { } model
            || ReferenceEquals(node.SyntaxTree, model.SyntaxTree)
            || model.Compilation.ModelOf(node.SyntaxTree) is not { } other)
        {
            convert();
            return;
        }

        var (savedModel, savedHelper) = (_semanticModel, _context.SemanticHelper);
        _semanticModel = other;
        _context.SemanticModel = other;
        _context.SemanticHelper = new SemanticHelper(other);
        try
        {
            convert();
        }
        finally
        {
            _semanticModel = savedModel;
            _context.SemanticModel = savedModel;
            _context.SemanticHelper = savedHelper;
        }
    }

    public void SetFallbackTypeReceivers(IReadOnlySet<string> staticTypes, IReadOnlySet<string> runtimeTypes)
    {
        _context.FallbackStaticTypes = staticTypes;
        _context.FallbackRuntimeTypes = runtimeTypes;
    }

    /// <summary>
    /// Converts what a constructor runs besides its body, an initializer or a base clause's argument, with a
    /// primary constructor's parameters read as <paramref name="phase"/> reads them, and puts back the phase in
    /// force before.
    /// </summary>
    internal T InConstructor<T>(ConstructorPhase phase, Func<T> convert)
    {
        var previous = _context.Constructing;
        _context.Constructing = phase;
        try
        {
            return convert();
        }
        finally
        {
            _context.Constructing = previous;
        }
    }

    /// <summary>An argument of a constructor's <c>: this(…)</c> or <c>: base(…)</c>, or of a primary constructor's base
    /// clause: the reference it hands by <c>ref</c> or <c>out</c> (<see cref="VariableReference"/>), or its value.</summary>
    internal JsExpr ConvertConstructorArgument(ExpressionSyntax argument) =>
        VariableReference.To(argument, _context) ?? ConvertIr(argument);

    /// <summary>Converts an iterator's body with the array it fills named
    /// (<see cref="ConversionContext.IteratorBuffer"/>), and puts back the one in force before: an iterator may hold
    /// another, and goes on filling its own after it.</summary>
    internal T WithIteratorBuffer<T>(string buffer, Func<T> convert)
    {
        var previous = _context.IteratorBuffer;
        _context.IteratorBuffer = buffer;
        try
        {
            return convert();
        }
        finally
        {
            _context.IteratorBuffer = previous;
        }
    }

    /// <summary>
    /// Converts an expression that lives in a DIFFERENT syntax tree than the file being compiled —
    /// a referenced constant's initializer, inlined at the use site (e.g. an icon pack's
    /// <c>static readonly IconGlyph</c>). The tree's own semantic model is swapped in for the
    /// conversion and restored after, so cross-assembly initializers resolve exactly as their
    /// declaring compilation would bind them. Single-threaded per file, so save/restore is safe.
    /// </summary>
    public string ConvertExpressionWithModel(ExpressionSyntax expression, SemanticModel model)
    {
        var savedModel = _semanticModel;
        var savedContextModel = _context.SemanticModel;
        var savedHelper = _context.SemanticHelper;
        try
        {
            _semanticModel = model;
            _context.SemanticModel = model;
            _context.SemanticHelper = new SemanticHelper(model);
            return ConvertExpression(expression);
        }
        finally
        {
            _semanticModel = savedModel;
            _context.SemanticModel = savedContextModel;
            _context.SemanticHelper = savedHelper;
        }
    }

    public HashSet<string> UsedHelpers => _context.UsedHelpers;

    /// <summary>
    /// A record's text over <paramref name="value"/>, as <c>StringConversion.RecordText</c> writes it, for a
    /// writer outside the expression tree: a record twin's <c>toString</c>.
    /// </summary>
    internal string RecordText(string value, string name, IEnumerable<(string Name, ITypeSymbol? Type)> members) =>
        JsExprWriter.Write(StringConversion.RecordText(Eq.RecordText, JsExpr.Identifier(value), name, members, _context));

    /// <summary>The members alone of a record's text, for the <c>PrintMembers</c> C# writes a record.</summary>
    internal string MembersText(string value, IEnumerable<(string Name, ITypeSymbol? Type)> members) =>
        JsExprWriter.Write(StringConversion.MembersText(JsExpr.Identifier(value), members, _context));

    /// <summary>A record's text under the name <paramref name="name"/> holds, a variable of the twin's: what a
    /// <c>base.ToString()</c> asks of what the object is (<see cref="DefaultText.PrintedMember"/>).</summary>
    internal string RecordTextUnder(string name, string value, IEnumerable<(string Name, ITypeSymbol? Type)> members) =>
        JsExprWriter.Write(StringConversion.RecordText(Eq.RecordText, JsExpr.Identifier(value), JsExpr.Identifier(name), members, _context));

    /// <summary>What a dictionary is told of its key's text, as <c>StringConversion.PairParts</c> says it, for a
    /// writer outside the expression tree: the spec a value hydrates by.</summary>
    internal string? PairParts(ITypeSymbol dictionary) =>
        StringConversion.PairParts(dictionary, _context) is { } parts ? JsExprWriter.Write(parts) : null;

    /// <summary>What makes a value of <paramref name="type"/> from the JSON the server wrote for it, coerced by <paramref name="spec"/>, as C#
    /// holds one as an <c>object</c> (<c>Boxing.AsObject</c>): for a component that says how to build what it holds so
    /// (<see cref="HeldTypes"/>).</summary>
    internal string BuildsHeld(ITypeSymbol type, string? spec)
    {
        const string Sent = "$v";
        var sent = JsExpr.Identifier(Sent);
        var value = spec is null ? sent : JsExpr.Call(JsExpr.Identifier(Eq.Hydrate), sent, JsExpr.Opaque(spec));
        return JsExprWriter.Write(JsExpr.Arrow(_context.TypeAnnotations ? $"{Sent}: any" : Sent, Strategies.Boxing.AsObject(type, value, _context) ?? value));
    }

    /// <summary>The tests of a type's contracts over several other types, as <c>ElementEquality.ContractTests</c> writes them,
    /// for a writer outside the expression tree: a twin's <c>static $equatableBy</c>.</summary>
    internal string? ContractTests(INamedTypeSymbol type) => ElementEquality.ContractTests(type, _context);

    /// <summary>The statement layout in force — what the emitter hands its builder.</summary>
    public JsLayout Layout => _context.Layout;

    /// <summary>The depth of the block being converted, which an arrow a lowering adds is laid out at
    /// (<see cref="InBlock{T}"/>).</summary>
    internal int Depth => _context.Depth;

    /// <summary>See <see cref="ConversionContext.UsedAppTypes"/> — output-introduced app-type names.</summary>
    public HashSet<string> UsedAppTypes => _context.UsedAppTypes;

    /// <summary>See <see cref="ConversionContext.WrittenTwins"/>: each twin a writer wrote, by its symbol.</summary>
    internal WrittenTwins WrittenTwins => _context.WrittenTwins;

    /// <summary>See <see cref="ConversionContext.RefusedTwins"/>: the twins a fence already refused in
    /// this module.</summary>
    internal IReadOnlySet<string> RefusedTwins => _context.RefusedTwins;

    /// <summary>See <see cref="ConversionContext.UsedRuntimeTypes"/> — output-introduced names the
    /// RUNTIME provides (the declarative factory surface).</summary>
    public HashSet<string> UsedRuntimeTypes => _context.UsedRuntimeTypes;

    /// <summary>
    /// The default of <paramref name="type"/> as this conversion writes it (<see cref="DefaultValue"/>),
    /// so every struct the value constructs joins the module's imports, a nested one included, and so
    /// does the helper. An emitter that asked the table on its own wrote <c>new Outer(new Inner(), 0)</c>
    /// for a member of a struct whose zero is built member by member, in a module that imported
    /// Outer, which its syntax names, and never Inner, which only the zero names (found in review,
    /// #409). This is the door every emitter's default goes through.
    /// </summary>
    public string DefaultOf(ITypeSymbol? type) => DefaultValue.Of(type, _context);

    /// <summary>
    /// The default an emitter writes for a declaration (a field's, a property's), reported at
    /// <paramref name="at"/> where a fence refuses its type: no expression is being converted there,
    /// so a fence has no other node to name (#584). Where a type parameter's zero is given (a generic
    /// struct's <c>$zero</c>, <see cref="DefaultValue"/>), a member of type <c>T</c> takes it.
    /// </summary>
    internal string DefaultAt(ITypeSymbol? type, SyntaxNode at, Func<ITypeParameterSymbol, string?>? typeParameter = null)
    {
        var outer = _context.Converting;
        _context.Converting = at;
        try
        {
            return DefaultValue.Of(type, _context, typeParameter);
        }
        finally
        {
            _context.Converting = outer;
        }
    }

    /// <summary>
    /// Reports EQ2010 at <paramref name="at"/> for a type of source in <paramref name="type"/> the build
    /// writes no module for, the type itself, an array's element or a type argument, where an emitter
    /// writes its name with no expression being converted: a Server Action stub's parameter (#823). One over a package's has a
    /// module, which the name alone never loads, so it is not asked here (<see cref="TwinBase.RefusalOf"/>).
    /// </summary>
    internal void RefuseKeptOutIn(ITypeSymbol? type, SyntaxNode at)
    {
        switch (type)
        {
            case IArrayTypeSymbol array:
                RefuseKeptOutIn(array.ElementType, at);
                return;
            case INamedTypeSymbol named:
                if (named.IsKeptOut() && named.ReportIfKeptOut(at, _context)) return;
                // A dictionary annotates as `any`, erasing its type arguments from the stub.
                if (TypeScriptEmitter.IsDictionaryName($"{named.Name}<>")) return;
                foreach (var argument in named.TypeArguments) RefuseKeptOutIn(argument, at);
                return;
        }
    }

    /// <summary>
    /// Refuses at <paramref name="at"/> a class the browser makes a value of the server's again on
    /// (<c>{ of: Order, own: true }</c>), where its module cannot load or lacks what the browser asks of it
    /// (<see cref="TwinBase.RefusalOf"/>): the spec names the class, and no expression does (#3190). Said once, and not
    /// again where the code named the class.
    /// </summary>
    internal void RefuseOneMadeAgain(INamedTypeSymbol type, SyntaxNode at)
    {
        if (!RefusedTwins.Contains(type.TwinReference()))
            ((INamedTypeSymbol)type.WithNullableAnnotation(NullableAnnotation.None)).ReportIfKeptOut(at, _context);
    }

    /// <summary>A compile-time constant of <paramref name="type"/> as its JavaScript value, by the one
    /// writer of every constant's value (<see cref="ConstantLiteral"/>), the runtime import a decimal
    /// needs registered; null where the value has no spelling here. A constant held as a type it is boxed into is
    /// boxed as <paramref name="boxedAs"/>.</summary>
    internal string? ConstantOf(object? value, ITypeSymbol? type, ITypeSymbol? boxedAs = null)
    {
        var constant = ConstantLiteral.Write(value, type, _context);
        return constant is null || boxedAs is null
            ? constant
            : JsExprWriter.Write(Strategies.Boxing.Box(boxedAs, JsExpr.Opaque(constant), _context));
    }

    /// <summary>Diagnostics raised during the most recent conversion(s); call <see cref="ClearDiagnostics"/> between components.</summary>
    public IReadOnlyList<ConversionDiagnostic> Diagnostics => _context.Diagnostics;

    public void ClearDiagnostics() => _context.ClearDiagnostics();

    /// <summary>See <see cref="ConversionContext.Reset"/> — call between modules, not just
    /// between diagnostics.</summary>
    public void Reset() => _context.Reset();

    /// <summary>Resx accessor reads the most recent conversion(s) rewrote (Track L D3) — drained
    /// alongside diagnostics, cleared by the same call.</summary>
    public IReadOnlyList<Services.ResourceUse> ResourceUses => _context.ResourceUses;

    /// <summary>Raises a diagnostic from OUTSIDE a strategy — the emitter's own whole-method checks.</summary>
    /// <summary>Turns TypeScript annotations on — see <see cref="ConversionContext.TypeAnnotations"/>.</summary>
    public void EmitTypeAnnotations(bool enabled) => _context.TypeAnnotations = enabled;

    /// <summary>Whether the output is TypeScript — see <see cref="ConversionContext.TypeAnnotations"/>.</summary>
    internal bool TypeAnnotations => _context.TypeAnnotations;

    /// <summary>See <see cref="ConversionContext.DesignMode"/> — off in every build that ships.</summary>
    public void EmitDesignOrigins(bool enabled) => _context.DesignMode = enabled;

    public void Report(SyntaxNode node, ConversionSeverity severity, string code, string message) =>
        _context.Report(node, severity, code, message);

    private void RegisterStrategies()
    {
        // A method group of a member no twin carries is the delegate its call is, whichever strategy
        // would claim its node (#839): asked before all of them.
        _strategyRegistry.Register<MethodGroupStrategy>();
        _strategyRegistry.Register<EnumStrategy>();
        _strategyRegistry.Register<EnumMethodStrategy>();
        _strategyRegistry.Register<EnumHasFlagStrategy>();
        _strategyRegistry.Register<NullableStrategy>();
        _strategyRegistry.Register<StructuralEqualsStrategy>();
        _strategyRegistry.Register<GetHashCodeStrategy>();
        _strategyRegistry.Register<PrintMembersStrategy>(); // the base's one C# writes, called by a record's own (#3176)
        _strategyRegistry.Register<KeyValuePairStrategy>();
        _strategyRegistry.Register<ReferenceEqualsStrategy>();
        _strategyRegistry.Register<EventSubscriptionStrategy>();
        _strategyRegistry.Register<TupleExpressionStrategy>();
        _strategyRegistry.Register<TupleMemberAccessStrategy>();
        _strategyRegistry.Register<CheckedExpressionStrategy>();
        _strategyRegistry.Register<GuidTypeStrategy>();
        _strategyRegistry.Register<RandomStrategy>(); // a draw from Random.Shared, the browser's own (#989)
        _strategyRegistry.Register<TimeParseStrategy>(); // Priority 16
        _strategyRegistry.Register<NamespaceRemovalStrategy>();
        _strategyRegistry.Register<NameofStrategy>(); // Priority 15
        _strategyRegistry.Register<DefaultKeywordStrategy>(); // Priority 15
        
        // LINQ Strategies
        _strategyRegistry.Register<QueryExpressionStrategy>();
        _strategyRegistry.Register<FirstStrategy>();
        _strategyRegistry.Register<LastStrategy>();
        _strategyRegistry.Register<SingleStrategy>();
        _strategyRegistry.Register<CountStrategy>();
        _strategyRegistry.Register<OrderByStrategy>();
        _strategyRegistry.Register<DistinctStrategy>();
        _strategyRegistry.Register<ContainsStrategy>();
        _strategyRegistry.Register<LinqContainsStrategy>();
        _strategyRegistry.Register<SumStrategy>();
        _strategyRegistry.Register<AverageStrategy>();
        _strategyRegistry.Register<MinMaxStrategy>();
        _strategyRegistry.Register<GroupByStrategy>();
        _strategyRegistry.Register<LookupStrategy>();
        _strategyRegistry.Register<ZipStrategy>();
        _strategyRegistry.Register<CastStrategy>();
        _strategyRegistry.Register<OfTypeStrategy>();
        _strategyRegistry.Register<ElementAtStrategy>();
        _strategyRegistry.Register<SequenceEqualStrategy>();
        _strategyRegistry.Register<DefaultIfEmptyStrategy>();

        // Primitive Type Strategies (Low Priority than new Invocation Strategies but higher than fallback)
        _strategyRegistry.Register<StringMethodStrategy>();
        _strategyRegistry.Register<StringStaticStrategy>(); // New Phase 7
        _strategyRegistry.Register<InterpolationInACultureStrategy>(); // FormattableString.Invariant, string.Create (#839)
        _strategyRegistry.Register<PrimitiveStaticStrategy>(); // .NET 7+ statics on the primitives themselves
        _strategyRegistry.Register<TextElementStrategy>();     // StringInfo: grapheme clusters, from the platform
        _strategyRegistry.Register<UnicodeCategoryStrategy>(); // a character's general category, from the platform
        _strategyRegistry.Register<CollectionIsReadOnlyStrategy>(); // ICollection<T>.IsReadOnly, of what it holds
        _strategyRegistry.Register<NumberFormatInfoStrategy>(); // a culture's NumberFormatInfo, the object it travels as
        _strategyRegistry.Register<DateTimeFormatInfoStrategy>(); // a culture's DateTimeFormatInfo, read for its separators
        _strategyRegistry.Register<TextInfoStrategy>(); // a culture's TextInfo, read for its list separator
        _strategyRegistry.Register<PrimitiveEqualsStrategy>(); // a primitive's Equals, by the other value's type
        _strategyRegistry.Register<BclSurfaceTailStrategy>();  // instance tail: Equals/String/Dictionary/List QoL
        _strategyRegistry.Register<ReverseStrategy>();
        _strategyRegistry.Register<LinqTableStrategy>(); // the LINQ surface as a table of shapes
        _strategyRegistry.Register<LinqStaticFormStrategy>(); // Enumerable.Count(xs): refused, not misread
        _strategyRegistry.Register<ListMethodStrategy>();
        _strategyRegistry.Register<ArrayStaticStrategy>();

        // === Invocation Strategies (Priority 10) ===
        _strategyRegistry.Register<ConsoleStrategy>();
        _strategyRegistry.Register<MathStrategy>();
        _strategyRegistry.Register<ServiceProviderStrategy>();
        _strategyRegistry.Register<InheritedLookupStrategy>(); // context.DependOn<T>() with T's twin (#1395)
        _strategyRegistry.Register<ThemeValueReadStrategy>(); // theme.Value<T>() with T's full name and twin (#2464)
        _strategyRegistry.Register<ToStringStrategy>();
        _strategyRegistry.Register<CollectionMaterializationStrategy>();

        // === UI Strategies (Priority 10-50) ===
        _strategyRegistry.Register<RuntimeUtilityStrategy>(); // Priority 50 - runtime utilities (ClassBuilder, etc.)
        _strategyRegistry.Register<HtmlNodeStrategy>();
        _strategyRegistry.Register<AddChildStrategy>();

        // === Expression Strategies (Priority 10) ===
        _strategyRegistry.Register<LambdaExpressionStrategy>();
        _strategyRegistry.Register<AwaitExpressionStrategy>();
        _strategyRegistry.Register<UnaryExpressionStrategy>();
        _strategyRegistry.Register<InterpolatedStringStrategy>();
        _strategyRegistry.Register<LiteralExpressionStrategy>();
        _strategyRegistry.Register<ConditionalExpressionStrategy>();
        _strategyRegistry.Register<InitializerExpressionStrategy>();
        _strategyRegistry.Register<ArrayCreationStrategy>();
        _strategyRegistry.Register<IsPatternStrategy>();
        _strategyRegistry.Register<DeclarationExpressionStrategy>();
        _strategyRegistry.Register<CollectionExpressionStrategy>();
        _strategyRegistry.Register<NullCoalescingAssignmentStrategy>(); // Priority 15 - before AssignmentExpressionStrategy
        _strategyRegistry.Register<AssignmentExpressionStrategy>();
        _strategyRegistry.Register<IdentifierStrategy>();
        _strategyRegistry.Register<RangeExpressionStrategy>();
        _strategyRegistry.Register<RangeIndexerStrategy>();
        _strategyRegistry.Register<ThrowExpressionStrategy>();
        _strategyRegistry.Register<StackAllocArrayCreationStrategy>();
        _strategyRegistry.Register<WithExpressionStrategy>();
        _strategyRegistry.Register<TypeofExpressionStrategy>();
        _strategyRegistry.Register<BaseExpressionStrategy>();
        _strategyRegistry.Register<FieldExpressionStrategy>();
        _strategyRegistry.Register<CastExpressionStrategy>();
        _strategyRegistry.Register<AsExpressionStrategy>();
        _strategyRegistry.Register<ParenthesizedExpressionStrategy>();
        _strategyRegistry.Register<SizeOfExpressionStrategy>();
        _strategyRegistry.Register<AnonymousMethodExpressionStrategy>();
        
        // Additional Types
        _strategyRegistry.Register<DateTimeConstructionStrategy>(); // a constructor's shape, by its parameters (#606)
        _strategyRegistry.Register<DateTimeStrategy>();
        _strategyRegistry.Register<TimeSpanStrategy>();
        _strategyRegistry.Register<DateOnlyTimeOnlyStrategy>();
        _strategyRegistry.Register<DateTimeOffsetStrategy>();
        _strategyRegistry.Register<StringBuilderStrategy>();
        _strategyRegistry.Register<CancellationStrategy>();
        _strategyRegistry.Register<ArgumentGuardStrategy>(); // the ThrowIf guards of the argument exceptions (#1202)
        _strategyRegistry.Register<RuntimeTypeEqualityStrategy>(); // GetType() == GetType() and typeof (#1202)
        _strategyRegistry.Register<QueueStackStrategy>();
        _strategyRegistry.Register<RectangularArrayStrategy>();
        _strategyRegistry.Register<DictionaryStrategy>(); // Priority 25 - every dictionary, a runtime class
        _strategyRegistry.Register<RegexStrategy>();
        _strategyRegistry.Register<HashSetStrategy>();
        _strategyRegistry.Register<NumericConstantStrategy>();

        // Phase 7: Static Helpers & Async
        _strategyRegistry.Register<TaskMethodStrategy>();
        _strategyRegistry.Register<NumberMethodStrategy>();
        _strategyRegistry.Register<CompareToStrategy>();
        _strategyRegistry.Register<ComparableStrategy>();
        _strategyRegistry.Register<CharMethodStrategy>();
        _strategyRegistry.Register<ConvertStrategy>();
        // StringStaticStrategy is registered in primitives block? Checking order logic.
        // It's a Primitive strategy, so lets check where StringMethodStrategy is.

        // Expression strategies
        // Inlines external IconGlyph constants (pack glyphs) at the use site — must beat the fallback
        // member access, which would emit a broken `LucideIcons.camera`.
        _strategyRegistry.Register<InlinedConstantStrategy>();
        // Track L D2: resx accessors REWRITE to $eq.str — registered above the inliner so a
        // constant-looking accessor can never fall through to a path that bakes a culture in.
        _strategyRegistry.Register<ResourceAccessorStrategy>();
        // Sequences that come from nothing, and .NET names for what the browser already has.
        _strategyRegistry.Register<Strategies.Linq.EnumerableFactoryStrategy>();
        _strategyRegistry.Register<Strategies.Types.WebPrimitiveStrategy>();
        _strategyRegistry.Register<GenericNameStrategy>();
        _strategyRegistry.Register<AliasQualifiedNameStrategy>();
        _strategyRegistry.Register<ThisExpressionStrategy>();
        _strategyRegistry.Register<MemberAccessStrategy>();
        _strategyRegistry.Register<ElementAccessStrategy>();
        _strategyRegistry.Register<ExceptionCreationStrategy>(); // an exception, by its symbol, ahead of every other creation
        _strategyRegistry.Register<ObjectCreationStrategy>();
        _strategyRegistry.Register<AnonymousObjectCreationStrategy>();
        _strategyRegistry.Register<BinaryExpressionStrategy>();
        _strategyRegistry.Register<SwitchExpressionStrategy>();
        _strategyRegistry.Register<NullCoalescingStrategy>();
        _strategyRegistry.Register<ConditionalAccessStrategy>();
        _strategyRegistry.Register<IndexFromEndStrategy>();
        
        // Fallback Strategies (Priority 1)
        _strategyRegistry.Register<InvocationStrategy>();

        // Safety net (Priority 2): genuinely-impossible constructs become a build error (EQ2001)
        // instead of being emitted verbatim.
        _strategyRegistry.Register<UnsupportedConstructStrategy>();

        // Statement Strategies
        _statementRegistry.Register<IfStatementStrategy>();
        _statementRegistry.Register<ForStatementStrategy>();
        _statementRegistry.Register<ForEachStatementStrategy>();
        _statementRegistry.Register<ForEachVariableStatementStrategy>();
        _statementRegistry.Register<ReturnStatementStrategy>();
        _statementRegistry.Register<LocalDeclarationStrategy>();
        _statementRegistry.Register<ExpressionStatementStrategy>();
        _statementRegistry.Register<SwitchStatementStrategy>();
        _statementRegistry.Register<WhileStatementStrategy>();
        _statementRegistry.Register<DoWhileStatementStrategy>();
        _statementRegistry.Register<BreakStatementStrategy>();
        _statementRegistry.Register<ContinueStatementStrategy>();
        _statementRegistry.Register<ThrowStatementStrategy>();
        _statementRegistry.Register<TryStatementStrategy>();
        _statementRegistry.Register<UsingStatementStrategy>();
        _statementRegistry.Register<LockStatementStrategy>();
        _statementRegistry.Register<YieldStatementStrategy>();
        _statementRegistry.Register<FixedStatementStrategy>();
        _statementRegistry.Register<LocalFunctionStatementStrategy>();
        _statementRegistry.Register<CheckedStatementStrategy>();
        _statementRegistry.Register<UnsafeStatementStrategy>();
        _statementRegistry.Register<LabeledStatementStrategy>();
        _statementRegistry.Register<GotoStatementStrategy>();
        _statementRegistry.Register<EmptyStatementStrategy>();
    }

    /// <summary>
    /// Convert a C# expression string to JavaScript
    /// </summary>
    public string Convert(string code)
    {
        // String conversion fallback
        var parsed = CSharpSyntaxTree.ParseText(code, Services.ParseDefaults.Options).GetRoot();
        
        // Check for Global Statements (Top Level)
        var globalStatement = parsed.DescendantNodes().OfType<GlobalStatementSyntax>().FirstOrDefault();
        if (globalStatement != null)
        {
            return ConvertStatement(globalStatement.Statement);
        }

        // Check for specific statements that might be parsed without GlobalStatement wrapper in some contexts?
        // Actually ParseText wraps top-level statements in GlobalStatementSyntax.
        
        // If no global statement, maybe it's just an expression?
        // Note: "x + 1" is parsed as GlobalStatement -> ExpressionStatement -> Expression
        // So the above check handles "x + 1" too if we redirect ExpressionStatement to ConvertExpression?
        // ExpressionStatementStrategy usually handles this.
        
        // Fallback to searching for Block
        var block = parsed.DescendantNodes().OfType<BlockSyntax>().FirstOrDefault();
        if (block != null) return ConvertBlock(block);

        // Fallback to searching for standalone Expression if parsing was partial
        var expr = parsed.DescendantNodes().OfType<ExpressionSyntax>().FirstOrDefault();
        if (expr != null) return ConvertExpression(expr);
        
        return code;
    }

    /// <summary>
    /// The JavaScript of an expression that runs OUTSIDE any statement, a field's or a property's initializer
    /// or a prop's default, converted in a scope of its own, in an arrow that declares what
    /// <paramref name="expression"/> declares and the temporaries its conversion bound, or unchanged when it
    /// needs neither: <c>(() =&gt; { let n; return (n = …) ? n : 0; })()</c>. Nothing else is in a position to
    /// declare them, and each initializer is its own C# scope, so two of them may bind the same name: the
    /// constructor they are written into cannot take both as siblings. An arrow keeps <c>this</c>, and an
    /// initializer never awaits, which is what kept the other lowerings from an arrow of their own
    /// (<see cref="Temporaries"/>). A call whose named arguments are written out of the signature's order
    /// binds what it evaluates as written here (#1201), where it kept the signature's order.
    /// </summary>
    /// <param name="expression">The initializer, whose declarations the arrow holds.</param>
    /// <param name="convert">Its conversion, run inside the scope.</param>
    /// <param name="typeAnnotations">Whether the declarations are written with their types.</param>
    public string ConvertInitializer(ExpressionSyntax expression, Func<string> convert, bool typeAnnotations)
    {
        var (converted, bound) = _context.Temporaries.In(convert);
        var declared = ExpressionVariables(expression, typeAnnotations)
            + _context.Temporaries.Declarations(bound, typeAnnotations);
        return Temporaries.Around(declared, converted);
    }

    /// <summary>
    /// The declarations of what <paramref name="expression"/> declares, for a writer outside any statement (an
    /// initializer's arrow, a constructor's base call), with or without types as that writer's own annotations say:
    /// an <c>out var</c> of a named type is declared by it in TypeScript, as a statement's is (#1865).
    /// </summary>
    internal string ExpressionVariables(ExpressionSyntax expression, bool typeAnnotations) =>
        ExpressionVariableScanner.Declarations(ExpressionVariableScanner.Names(expression), [expression], _context, typeAnnotations);

    public string Convert(SyntaxNode node)
    {
        if (node is ExpressionSyntax expr) return ConvertExpression(expr);
        if (node is BlockSyntax block) return ConvertBlock(block);
        if (node is StatementSyntax stmt) return ConvertStatement(stmt);
        _context.Report(node, ConversionSeverity.Error, "EQ1003",
            $"C# node '{node.Kind()}' has no transpilation strategy — it cannot be emitted as JavaScript. " +
            "Rewrite it in a transpilable form, or add a conversion strategy for this construct.");
        return node.ToString();
    }
    
    /// <summary>
    /// Convert a parsed expression to JavaScript with an expected type hint
    /// </summary>
    /// <summary>The expression as JavaScript text, standing on its own.</summary>
    public string ConvertExpression(ExpressionSyntax expression, string? expectedType = null) =>
        JsExprWriter.Write(ConvertIr(expression, expectedType));

    /// <summary>Whether a strategy lowers a call of <paramref name="method"/> by its type argument
    /// (<see cref="ILowersByTypeArgument"/>): a group of such a method is the arrow over its call.</summary>
    internal bool LowersByTypeArgument(IMethodSymbol method, ConversionContext context) =>
        _strategyRegistry.LowersByTypeArgument(method, context);

    /// <summary>
    /// The expression as IR. A strategy that has crossed over
    /// (<see cref="IExpressionIrStrategy"/>) builds a real node; every other one still returns
    /// text, which is wrapped OPAQUE and spliced verbatim — so an unmigrated strategy's output is
    /// byte-identical to what it was before the IR existed. Callers that place an expression
    /// SOMEWHERE (an operand, a receiver) should ask for this and let
    /// <see cref="JsExprWriter"/> punctuate; callers that just need text can keep calling
    /// <see cref="ConvertExpression(ExpressionSyntax, string?)"/>.
    /// </summary>
    public JsExpr ConvertIr(ExpressionSyntax expression, string? expectedType = null)
    {
        _context.ExpectedType = expectedType;
        // A node a lowering built to stand for a value is that value, whatever is held around it.
        if (_context.Placeholders.ValueOf(expression) is { } value) return value;
        // What the write around it evaluated already is read from its temporary, and what a `?.` tail names is read off the
        // receiver its guard took (HeldNodes).
        if (_context.Held.Of(expression) is { } held) return held;
        if (_context.Held.Guarded(expression) is { } guarded) return ConvertIr(guarded, expectedType);
        var readsHeld = _context.Held.IsReadBy(expression);
        // A translation naming a temporary another statement declares is converted again where it
        // stands now, so the statement it lands in declares its own (#539).
        var cached = readsHeld ? _context.Held.Translated(expression) : _context.GetCached(expression);
        if (cached != null && _context.Temporaries.Serves(expression)) return cached;

        // A comparer handed to a collection has no translation WHICHEVER strategy builds the
        // collection, so the fence stands here, where every creation passes.
        if (expression is BaseObjectCreationExpressionSyntax creation)
            creation.ReportUntranslatableComparer(_context);

        // A package type's STATIC has no name in the browser WHICHEVER strategy would claim it, and some claim
        // a node by its spelling: through an alias named like a platform type, `Int32.MaxValue` under
        // `using Int32 = Vendor.Status` was 2147483647. So the fence stands here too, asked of the model before
        // any strategy is (#964).
        if (PlatformMemberRead.ReportIfPackageStatic(expression, _context)) return JsExpr.Identifier("undefined");

        // What generic code does with the values of its type parameter is known here, where it is closed, and nowhere inside it.
        GenericCode.ReportIfRefused(expression, _context);

        var strategy = _strategyRegistry.FindStrategy(expression, _context);
        if (strategy != null)
        {
            var mark = _context.Temporaries.Mark();
            // The node every fence reports at, the settling included: an implicit conversion C# applied
            // around this expression is written below, and the twin it calls is named there.
            var outer = _context.Converting;
            var writing = _context.Writing;
            _context.Converting = expression;
            JsExpr result;
            // What a write into a value evaluates before the value is given its copy (#2846, #2886).
            using var write = StorageWrite.Open(expression, _context);
            _context.Writing = write;
            try
            {
                result = strategy is IExpressionIrStrategy ir
                    ? StampIr(expression, ir.ConvertIr(expression, _context))
                    : JsExpr.Opaque(Stamp(expression, strategy.Convert(expression, _context)));
                // A method C# runs on a copy of a value runs on one here, whichever strategy writes the call (#2672, #2857).
                result = ValueCopies.OnACopy(expression, result, _context);
                // A function whose parameter is no reference, made a delegate whose own is one, or the other way round.
                result = VariableReference.Adapted(expression, result, _context);
                // `this` of a struct leaves the member that writes it in place as a copy (#560).
                result = ValueCopies.Kept(expression, result, _context);
                // The bound tree has the last word: the implicit conversion C# applied around this
                // expression, the string it flows into — settled once here, for every site.
                result = ValueFlow.Settle(expression, result, _context);
                // A write of a mutable struct or tuple copies the value first, as C# copies it (#560).
                result = ValueCopies.Settle(expression, result, write, _context);
                // What the expression runs with no name in its text, a strategy's own fence having been asked first (#3278).
                UnnamedCalls.Fence(expression, _context);
            }
            finally
            {
                _context.Converting = outer;
                _context.Writing = writing;
            }
            _context.Temporaries.Remember(expression, mark);
            if (readsHeld) _context.Held.Keep(expression, result);
            else _context.SetCached(expression, result);
            return result;
        }

        // A keyword on the left of a member is a type's name, as `String` is, and the fences answer for
        // what is read off it, at the call: `string.Copy(s)` said EQ1001 for the keyword as well as EQ2004
        // for the call, where `String.Copy(s)` said one thing (#953).
        if (expression is PredefinedTypeSyntax { Parent: MemberAccessExpressionSyntax })
            return JsExpr.Opaque(expression.ToString());

        _context.Report(expression, ConversionSeverity.Error, "EQ1001",
            $"C# expression '{expression.Kind()}' has no transpilation strategy — it cannot be emitted as JavaScript. " +
            "Rewrite it in a transpilable form, or add a conversion strategy for this construct.");
        return JsExpr.Opaque(expression.ToString());
    }

    /// <summary>
    /// In design mode, wraps a node CONSTRUCTION so the built node remembers the span that made it.
    /// Everything else passes through untouched.
    /// <para>
    /// Constructions only — <c>new Card(…)</c>, <c>Card(…)</c> — never a reference. Stamping
    /// <c>column</c> where it is merely mentioned would overwrite the origin the construction already
    /// set with the span of a use, and the editor would select the wrong line.
    /// </para>
    /// <para>
    /// It needs the semantic model to know a node from anything else; without one it stamps nothing,
    /// which costs identity and never produces a wrong answer.
    /// </para>
    /// </summary>
    /// <summary>The IR form of <see cref="Stamp"/>: a construction that design mode wraps comes
    /// back call-shaped (the origin wrapper IS a call); anything else is returned untouched.</summary>
    private JsExpr StampIr(ExpressionSyntax expression, JsExpr emitted)
    {
        if (!_context.DesignMode) return emitted;
        var text = JsExprWriter.Write(emitted);
        var stamped = Stamp(expression, text);
        return ReferenceEquals(stamped, text) ? emitted : JsExpr.Callish(stamped);
    }

    private string Stamp(ExpressionSyntax expression, string emitted)
    {
        if (!_context.DesignMode) return emitted;
        if (expression is not (ObjectCreationExpressionSyntax
            or ImplicitObjectCreationExpressionSyntax
            or InvocationExpressionSyntax)) return emitted;

        var type = _context.SemanticHelper.GetType(expression);
        if (!type.IsVisualNode()) return emitted;

        var span = expression.GetLocation().GetLineSpan();
        if (!span.IsValid) return emitted;

        // FULL path: the origin is opened by an editor, and a relative one resolves against whatever
        // that editor's working directory happens to be — which is not where the compiler was run.
        // A caller is free to hand us a relative path; the stamp must still name a file.
        var file = expression.SyntaxTree.FilePath;
        if (file.Length > 0)
        {
            try { file = Path.GetFullPath(file); }
            catch (Exception) { /* an unrooted or malformed path stays as it came */ }
        }

        var origin = string.Concat(
            file, "|",
            span.StartLinePosition.Line.ToString(), ":", span.StartLinePosition.Character.ToString(), "|",
            span.EndLinePosition.Line.ToString(), ":", span.EndLinePosition.Character.ToString());

        _context.UsedHelpers.Add(Eq.Import);
        return $"{Eq.Origin}({emitted}, {JsString(origin)}, {JsString(LabelFor(expression, type!))})";
    }

    /// <summary>
    /// What a design tool should CALL this node: its component type, and the local it is assigned to
    /// when it has one — <c>Column · content</c>. A screen assembles half a dozen Columns, and the
    /// name the author gave one is the only thing that tells them apart on sight.
    /// </summary>
    private string LabelFor(ExpressionSyntax expression, ITypeSymbol type)
    {
        // A helper method's STATIC return type is the abstract node, so the type name would label
        // half a real screen "VisualNode" — true, and useless. What identifies it is the method that
        // built it, which is also where the author has to go to change it.
        var name = type.Name;
        if (name is "VisualNode" or "UiComponent"
            && expression is InvocationExpressionSyntax
            && _context.SemanticHelper.GetSymbol(expression) is IMethodSymbol method)
        {
            name = $"{method.Name}()";
        }

        return Named(expression, name);
    }

    private static string Named(ExpressionSyntax expression, string name)
    {
        // `var content = new Column(…)` — the declarator is the construction's own parent, so this
        // names only the node that IS the variable, never one merely passed to it.
        var declared = expression.Parent is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax declarator }
            ? declarator.Identifier.ValueText
            : expression.Parent is AssignmentExpressionSyntax { Left: IdentifierNameSyntax assigned }
                ? assigned.Identifier.ValueText
                : null;

        return declared is null ? name : $"{name} · {declared}";
    }

    /// <summary>A JavaScript string literal. Paths carry backslashes on Windows and may carry quotes
    /// anywhere, and either one unescaped ends the literal early — which breaks the whole module.</summary>
    private static string JsString(string value)
    {
        var sb = new StringBuilder(value.Length + 2);
        sb.Append('"');
        foreach (var c in value)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                default: sb.Append(c); break;
            }
        }
        return sb.Append('"').ToString();
    }

    /// <summary>
    /// <paramref name="convert"/> run at the depth of a block's statements: where a member's
    /// expression body sits once it is the one statement of the member's block, so what it lays
    /// out (a lambda's block, say) indents as it would inside a block body.
    /// </summary>
    public T InBlock<T>(Func<T> convert)
    {
        _context.Depth++;
        try
        {
            return convert();
        }
        finally
        {
            _context.Depth--;
        }
    }

    /// <summary>
    /// A concise body as the block it stands for: what the expression declares, then its return, or
    /// the expression alone where the body returns nothing (a setter, a constructor), mapped to the
    /// expression and converted at the depth of the block's statements, so what it lays out (a
    /// lambda's block) indents as it would inside that block and keeps its lines (#384).
    /// <para>
    /// The ONE lowering of a concise body: a lambda's, a local function's and every member's. The
    /// local function and the lambda each built their own and mapped the declarations two ways (found
    /// in review, #384), and the members wrote theirs as a raw statement, so a lambda inside an
    /// expression-bodied member kept no line of its own (#492).
    /// </para>
    /// </summary>
    /// <param name="expression">The body.</param>
    /// <param name="returns">Whether the body returns the expression's value: false for a setter's
    /// and a constructor's, which have nothing to return.</param>
    public JsBlock ConvertExpressionBodyIr(ExpressionSyntax expression, bool returns)
    {
        var (converted, bound) = _context.Temporaries.In(() => InBlock(() => ConvertIr(expression)));
        return ExpressionBodyBlock(expression, converted, bound, returns);
    }

    /// <summary>
    /// The block a concise body stands for, from its converted expression: what the expression
    /// declares and the temporaries its conversion bound (#539), then its return. A lambda that
    /// learns only once its body is converted that the body bound a temporary asks for this rather
    /// than converting the body a second time.
    /// </summary>
    internal JsBlock ExpressionBodyBlock(ExpressionSyntax expression, JsExpr converted,
        IReadOnlyList<string> temporaries, bool returns) =>
        new([
            JsStatement.Hoisted(
                ExpressionVariableScanner.Declarations(expression, _context)
                    + _context.Temporaries.Declarations(temporaries, _context.TypeAnnotations),
                returns ? JsStatement.Return(converted) : JsStatement.Expression(converted)) with { Origin = expression },
        ]);

    /// <summary>The block as text, laid out at the current depth — what a strategy still
    /// producing text splices for a nested body.</summary>
    public string ConvertBlock(BlockSyntax block) =>
        JsStatementWriter.Write(ConvertBlockIr(block), _context.Layout, _context.Depth);

    public JsStatement ConvertBlockIr(BlockSyntax block)
    {
        // C# HOISTS a local function: a screen can write `Items.Select(Row)` and declare
        // `VisualNode Row(…)` under the return, and the CLR neither knows nor cares. A `const`
        // arrow is not hoisted, so emitted in place it sits in its temporal dead zone at the moment
        // the code above reads it — dead code, and a ReferenceError in the browser while the server
        // renders the same source perfectly.
        // So the declarations LEAD the block, in source order. Their bodies only dereference at CALL
        // time, which is why one that captures a local declared further down still reads it (and C#
        // already refuses a call before that local is assigned).
        // They lead the `try` a `using` opens instead where they name what only it holds, and what one called ahead of a
        // declaration names is declared in front of them (LocalFunctionScopes).
        var scopes = Strategies.Statements.LocalFunctionScopes.Of(block, _context);
        _context.Depth++;
        try
        {
            return JsStatement.Block([
                .. scopes.Variables,
                .. Leading(0),
                .. WithUsingDeclarations(scopes.Others, 0, 0, Leading),
            ]);
        }
        finally
        {
            _context.Depth--;
        }

        IReadOnlyList<JsStatement> Leading(int held) => [.. scopes.In(held).Select(ConvertStatementIr)];
    }

    /// <summary>
    /// A <c>using</c> DECLARATION owns the rest of its block: everything after it runs inside a
    /// try whose finally disposes the resource — also when the body throws or returns — and
    /// several in one block nest, each disposing in reverse order of declaration. Emitted as a
    /// bare const (which is what it was for a long time), the resource was simply never disposed.
    /// The try is the declaration's own lowering, so its lines map to it (#293): the dispose that
    /// throws names the <c>using</c>, not the last statement of the scope above it.
    /// </summary>
    /// <param name="statements">The block's statements, but those that lead a scope of it.</param>
    /// <param name="from">The first of them to write.</param>
    /// <param name="held">How many resources of the block are held where it is written.</param>
    /// <param name="leading">What is written first where that many are.</param>
    private List<JsStatement> WithUsingDeclarations(IReadOnlyList<StatementSyntax> statements, int from, int held,
        Func<int, IReadOnlyList<JsStatement>> leading)
    {
        var result = new List<JsStatement>();
        for (var i = from; i < statements.Count; i++)
        {
            var stmt = statements[i];
            if (Strategies.Statements.LocalFunctionScopes.UsingOf(stmt) is not { } usingDecl)
            {
                var converted = ConvertStatementIr(stmt);
                if (i > from) result[^1] = Strategies.SettledRun.Before(statements[i - 1], result[^1], stmt, converted, _context);
                result.Add(converted);
                continue;
            }
            var next = i + 1;
            var (written, bound) = _context.Temporaries.In(() => Strategies.Statements.UsingLowering.Declared(
                usingDecl.Declaration, usingDecl.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword), _context.SemanticHelper.Original(stmt).Parent,
                () => WithUsingDeclarations(statements, next, held + usingDecl.Declaration.Variables.Count, leading), _context,
                named => leading(held + named)));
            if (bound.Count > 0) result.Add(JsStatement.Raw(_context.Temporaries.Declarations(bound, _context.TypeAnnotations)) with { Origin = usingDecl });
            result.AddRange(written);
            return result;
        }
        return result;
    }

    /// <summary>The statement as text, laid out at the current depth.</summary>
    public string ConvertStatement(StatementSyntax stmt) =>
        JsStatementWriter.Write(ConvertStatementIr(stmt), _context.Layout, _context.Depth);

    /// <summary>The statement as IR — every statement strategy builds one — carrying the C# it
    /// came from, so the writer can map the line it lands on back to it (#293). A block is left
    /// unmarked: its statements carry their own origins, and its brace is no line to stop on.
    /// <para>
    /// The temporaries its expressions bound are declared in front of it (#539), so every call of
    /// the function it stands in has its own. A statement a label names leaves them to the label's,
    /// in front of the label: JavaScript continues a label only on the loop it stands on, and a
    /// declaration between the two would brace the loop away from it.
    /// </para>
    /// </summary>
    public JsStatement ConvertStatementIr(StatementSyntax stmt)
    {
        var strategy = _statementRegistry.FindStrategy(stmt, _context);
        if (strategy != null)
        {
            if (stmt.Parent is LabeledStatementSyntax) return Marked(strategy.Convert(stmt, _context));
            var (converted, bound) = _context.Temporaries.In(() => strategy.Convert(stmt, _context));
            converted = Marked(converted);
            return bound.Count == 0
                ? converted
                : JsStatement.Hoisted(_context.Temporaries.Declarations(bound, _context.TypeAnnotations), converted)
                    with { Origin = stmt };
        }

        if (stmt is BlockSyntax block)
        {
            return ConvertBlockIr(block);
        }

        _context.Report(stmt, ConversionSeverity.Error, "EQ1002",
            $"C# statement '{stmt.Kind()}' has no transpilation strategy — it cannot be emitted as JavaScript. " +
            "Rewrite it in a transpilable form, or add a conversion strategy for this construct.");
        return JsStatement.Raw(stmt.ToString());

        JsStatement Marked(JsStatement converted) =>
            stmt is BlockSyntax || converted.Origin is not null ? converted : converted with { Origin = stmt };
    }
}
