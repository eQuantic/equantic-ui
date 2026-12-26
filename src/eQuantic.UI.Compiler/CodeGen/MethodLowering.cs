using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// How a C# method becomes a member of its type's twin, and how a member's body is lowered: one
/// path for a class, a component, a record and a struct (#432).
/// <para>
/// The record and struct emitter kept its own copy of the method, and the copy had been taught none
/// of what this path handles. An <c>async</c> method's <c>await</c> landed outside an async function
/// and the whole module failed to parse; an iterator's <c>yield</c> did the same; an <c>out</c> or
/// <c>ref</c> parameter stayed in the signature; an expression body read the variable its pattern
/// binds (<c>o is SE m &amp;&amp; m.V == V</c>) before anything declared it; and a parameter was
/// declared by its camel case where every reference in the body names it by its JavaScript
/// identifier. A shape taught here reaches every type that has methods.
/// </para>
/// </summary>
internal sealed class MethodLowering
{
    /// <summary>The array an iterator method fills — one name, so every emitter agrees.</summary>
    private const string IteratorBufferName = "_seq";

    private readonly CSharpToJsConverter _converter;
    private readonly Func<bool> _typeAnnotations;
    private readonly Func<SyntaxNode, SemanticModel?> _modelFor;

    /// <param name="converter">The converter of the emitter that owns the member.</param>
    /// <param name="typeAnnotations">Whether the emitter writes TypeScript, asked at each member:
    /// the class emitter's flag is a property its caller sets, and the record emitter's changes with
    /// each type it is asked to emit.</param>
    /// <param name="modelFor">The semantic model of a node's own file, as the emitter finds it: a
    /// default an interface supplies is written into a class declared in another one.</param>
    public MethodLowering(CSharpToJsConverter converter, Func<bool> typeAnnotations,
        Func<SyntaxNode, SemanticModel?> modelFor)
    {
        _converter = converter;
        _typeAnnotations = typeAnnotations;
        _modelFor = modelFor;
    }

    private bool TypeAnnotations => _typeAnnotations();

    /// <summary>
    /// A method as a class member: its modifiers, its name, its type parameters where the output is
    /// TypeScript, its parameters and its body. An <c>out</c> parameter leaves the signature, since
    /// what it carries comes back in the returned object (<see cref="OutParameters"/>). Null for a
    /// method with nothing to emit: an abstract one, which TypeScript needs no stub for, one with no
    /// body, and one that stays on the server (<see cref="Parser.ComponentParser.StaysOnTheServer"/>),
    /// which no twin holds whichever emitter asks: an extension block lowered its members here without
    /// asking, so a <c>[ServerOnly]</c> one shipped its body to the browser, or was refused as client
    /// code where it read a file (Copilot's review of #944).
    /// </summary>
    /// <param name="method">The method, with a body or without one.</param>
    /// <param name="asStatic">Emit it as a static member whatever its modifiers say: a static
    /// class's members are its twin's statics.</param>
    /// <param name="declaredType">The emitter's annotation for a parameter's declared type.</param>
    /// <param name="withReceiver">For a C# 14 extension member, what puts its receiver in front of
    /// the parameters: the member lowers to a static that takes the receiver first.</param>
    /// <param name="returns">The emitter's return annotation for the method's declared return type:
    /// a tuple's is said, since a tuple crosses as an array literal that TypeScript would read as an
    /// array of the union of its elements (#412).</param>
    /// <param name="function">The name to export the method under as a function of its own, where its static class
    /// crosses as functions (<see cref="StaticFunctions"/>): the method is then no member of a class.</param>
    public JsClassMember? Method(MethodDeclarationSyntax method, bool asStatic, Func<TypeSyntax?, string> declaredType,
        Func<string, string>? withReceiver = null, Func<TypeSyntax, string>? returns = null, string? function = null)
    {
        if (method.Modifiers.Any(SyntaxKind.AbstractKeyword)) return null;
        if (method.Body == null && method.ExpressionBody == null) return null;
        if (Parser.ComponentParser.StaysOnTheServer(method, inAComponent: false, _modelFor(method))) return null;

        var byReference = OutParameters.Of(method.ParameterList);
        var signature = method.ParameterList.Parameters.Where(parameter => !OutParameters.IsOut(parameter)).ToList();
        // A parameter the body never mentions takes the underscore convention (UnreadParameters): the
        // interface a tokenizer implements hands over state that a simple language never reads, and the
        // runtime's own build rejects an unused name.
        var names = UnreadParameters.Of(signature, (SyntaxNode?)method.Body ?? method.ExpressionBody,
            node => _modelFor(node)?.GetSymbolInfo(node).Symbol, node => _modelFor(node)?.GetDeclaredSymbol(node));
        var parameters = string.Join(", ", signature
            .Select(parameter =>
            {
                var name = names.NameOf(parameter);
                // An optional parameter keeps its default, converted for the parameter's type, so a
                // caller that omits the trailing arguments runs it.
                return ParamWithDefault(name, declaredType(parameter.Type),
                    parameter.Default is null
                        ? null
                        : _converter.ConvertExpression(parameter.Default.Value, parameter.Type?.ValueText()),
                    Strategies.BoundArguments.IsRest(parameter, _converter.Compilation));
            }));

        if (withReceiver is not null) parameters = withReceiver(parameters);
        var isAsync = IsAsync(method);
        var isIterator = method.Body.IsIteratorBody();
        if (isIterator) ReportIfEndless(method.Body);
        var generics = TypeParameters(method);
        var body = Body(method.Body, method.ExpressionBody?.Expression, isIterator, byReference);
        if (function is not null)
            return JsClassMember.Function(isAsync, function, generics, parameters, Returns(method, declaredType, returns), body);
        var modifiers = (method.Modifiers.Any(SyntaxKind.StaticKeyword) || asStatic ? "static " : "")
            + (isAsync ? "async " : "");
        // The name every call bound to it reaches: a method that hides one holds a name of its own (#563).
        return JsClassMember.Method(modifiers, TwinMethodName.Of(method, _modelFor(method)), generics, parameters,
            Returns(method, declaredType, returns), body);
    }

    /// <summary>
    /// The type parameters a generic method keeps in a TypeScript signature (<c>also&lt;T&gt;(node: T)</c>): the
    /// constraints drop, since TypeScript needs none of them to bind. Plain JavaScript has no type parameters, and
    /// <c>&lt;T&gt;</c> there is a syntax error that keeps the whole module from loading. One rule for a class's, a
    /// component's, a record's and a struct's methods, and a body-less one's: the component's had its own, which wrote
    /// them in both (#2661).
    /// </summary>
    public string TypeParameters(MethodDeclarationSyntax method) =>
        TypeAnnotations && method.TypeParameterList is { Parameters.Count: > 0 } list
            ? $"<{string.Join(", ", list.Parameters.Select(parameter => parameter.Identifier.ValueText.ToJsIdentifier()))}>"
            : "";

    /// <summary>
    /// A method's return annotation: what <paramref name="said"/> says of its declared return (a tuple's, which
    /// crosses as an array literal TypeScript would read as an array of the union of its elements, #412), else the
    /// return C# declares where the method reaches itself (<see cref="Recursion"/>, #1991), which TypeScript cannot
    /// infer. Every other return is left to inference, which reads the value it returns right. Nothing where the output
    /// is JavaScript. One rule for a class's, a component's, a record's and a struct's methods.
    /// </summary>
    public string Returns(MethodDeclarationSyntax method, Func<TypeSyntax?, string> declaredType, Func<TypeSyntax, string>? said)
    {
        if (!TypeAnnotations) return "";
        if (said?.Invoke(method.ReturnType) is { Length: > 0 } annotation) return annotation;
        if (_modelFor(method) is not { } model
            || model.GetDeclaredSymbol(method) is not IMethodSymbol symbol
            || _converter.Compilation is not { } compilation
            || !Recursion.ReachesItself(symbol, compilation))
            return "";
        return DeclaredReturn(method, symbol, model, declaredType) is { } declared ? ": " + declared : "";
    }

    /// <summary>
    /// The return C# declares, as the twin returns it: an async method's, or one returning a task, as the promise of
    /// the task's argument (<see cref="IsAsync"/>), and a reference C# lets be null as one that may be
    /// (<see cref="NullableReturn"/>). Null where nothing is returned and nothing needs saying
    /// (<see cref="SaysItReturnsNothing"/>). A method with an <c>out</c> or a <c>ref</c> parameter answers the object
    /// that carries them back (<see cref="OutParameters"/>), a shape no annotation here names, so it is <c>any</c>, as
    /// an abstract one's is.
    /// </summary>
    private string? DeclaredReturn(MethodDeclarationSyntax method, IMethodSymbol symbol, SemanticModel model,
        Func<TypeSyntax?, string> declaredType)
    {
        if (OutParameters.Of(method.ParameterList).Count > 0) return "any";
        ITypeSymbol? TypeOf(ExpressionSyntax expression) => model.GetTypeInfo(expression).Type;
        if (IsAsync(method))
        {
            // An async method's body returns the task's value. One that returns its task, unmarked, returns the task
            // itself, from a block too: a null C# lets the task be, and no value of its own to read a null from.
            var marked = method.Modifiers.Any(SyntaxKind.AsyncKeyword);
            string promise;
            if (symbol.ReturnType is INamedTypeSymbol { TypeArguments: [var inner] })
                promise = TaskArgument(method.ReturnType) is not { } argument
                    // A task named through an alias has no argument to spell.
                    ? "Promise<any>"
                    : marked
                        ? $"Promise<{NullableReturn.MayBeNull(declaredType(argument), argument, inner, method.Body, method.ExpressionBody)}>"
                        : $"Promise<{declaredType(argument)}>";
            else if (marked)
                return SaysItReturnsNothing(method.ExpressionBody, TypeOf) ? "Promise<void>" : null;
            else
                promise = "Promise<void>";
            return marked ? promise : NullableReturn.TaskMayBeNull(promise, symbol.ReturnType, method.Body, method.ExpressionBody);
        }
        if (symbol.ReturnsVoid) return SaysItReturnsNothing(method.ExpressionBody, TypeOf) ? "void" : null;
        return NullableReturn.MayBeNull(declaredType(method.ReturnType), method.ReturnType, symbol.ReturnType, method.Body,
            method.ExpressionBody);
    }

    /// <summary>
    /// Whether a function that returns nothing says so. One whose body is a block returns no value, so TypeScript
    /// infers its return without asking the function itself, and it is left alone. One whose body is an expression
    /// returns that expression's value, as the twin writes it, so it says it returns nothing only where the expression
    /// is itself of no value (<c>void Visit(Node n) =&gt; n.Children.ForEach(Visit)</c>): a void method's expression
    /// may be a call that answers one, which a declared <c>void</c> would refuse.
    /// </summary>
    internal static bool SaysItReturnsNothing(ArrowExpressionClauseSyntax? arrow, Func<ExpressionSyntax, ITypeSymbol?> typeOf) =>
        arrow is not null && typeOf(arrow.Expression) is { SpecialType: SpecialType.System_Void };

    /// <summary>The type argument of a declared <c>Task&lt;T&gt;</c>, written bare, qualified or nullable, or null for any
    /// other return.</summary>
    internal static TypeSyntax? TaskArgument(TypeSyntax returnType) => returnType switch
    {
        NullableTypeSyntax { ElementType: var element } => TaskArgument(element),
        GenericNameSyntax { TypeArgumentList.Arguments: [var argument] } => argument,
        QualifiedNameSyntax { Right: GenericNameSyntax { TypeArgumentList.Arguments: [var argument] } } => argument,
        AliasQualifiedNameSyntax { Name: GenericNameSyntax { TypeArgumentList.Arguments: [var argument] } } => argument,
        _ => null,
    };

    /// <summary>
    /// An instance indexer as the two methods its twin carries (#427): its getter as
    /// <c>item(…)</c> and its setter as <c>setItem(…, value)</c>, which answers the value it was
    /// handed, so a call site can use it as the assignment's value: every writer hands the setter the
    /// value C# answers the assignment with (the right operand converted, the value a compound or a
    /// step computed), and C# answers with it whatever the setter does with its own copy. A setter that
    /// reassigns <c>value</c> (a clamp) keeps the value it was handed before its body runs: it answered
    /// the clamped one, so <c>var y = (g[0] = 250)</c> was 100 where .NET says 250. A setter that
    /// returns early runs in an arrow of its own, so its <c>return;</c> ends the setter and not the
    /// answer. One path for a class, a component, a record, a struct and an interface's default; the
    /// names are the indexer's (<see cref="Strategies.Expressions.Indexer.NamesOf(IPropertySymbol)"/>).
    /// </summary>
    /// <param name="indexer">The indexer, its accessors bodied or expression-bodied.</param>
    /// <param name="declaredType">The emitter's annotation for a declared type.</param>
    public IEnumerable<JsClassMember> Indexer(IndexerDeclarationSyntax indexer, Func<TypeSyntax?, string> declaredType)
    {
        var (getName, setName) = Strategies.Expressions.Indexer.NamesOf(indexer, _modelFor(indexer));
        var keys = string.Join(", ", indexer.ParameterList.Parameters.Select(parameter =>
            Param(parameter.Identifier.ValueText.ToJsIdentifier(), declaredType(parameter.Type))));
        var annotation = TypeAnnotations ? $": {declaredType(indexer.Type)}" : "";
        var get = indexer.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration));
        var getter = indexer.ExpressionBody is { } arrow ? Body(null, arrow.Expression, isIterator: false, [])
            : get?.ExpressionBody is { } getArrow ? Body(null, getArrow.Expression, isIterator: false, [])
            : get?.Body is { } getBlock ? AccessorBody(getBlock)
            : null;
        if (getter is not null)
            yield return JsClassMember.Method("", getName, "", keys, annotation, getter)
                with { Origin = new JsOrigin(indexer) };

        var set = indexer.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.IsKind(SyntaxKind.SetAccessorDeclaration)
            || accessor.IsKind(SyntaxKind.InitAccessorDeclaration));
        JsStatement? written = set?.ExpressionBody is { } setArrow ? ExpressionBody(setArrow.Expression, returns: false)
            : set?.Body is { } setBlock ? AccessorBody(setBlock)
            : null;
        if (written is null) yield break;
        // A `return` in the setter ends the accessor, never the method around it: the body runs in an
        // arrow of its own, an IR node, which keeps each statement's line (the shape OutParameters.Body
        // has). C# allows no await in an accessor, and the arrow runs once. A `return` of a lambda or a
        // local function inside it ends that function alone, and asks for no arrow.
        if (set!.Body?.DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
                .OfType<ReturnStatementSyntax>().Any() == true)
            written = JsStatement.Expression(JsExpr.Call(JsExpr.ArrowBlock("", written, _converter.Layout, _converter.Depth + 1)));
        IReadOnlyList<JsStatement> statements = written is JsBlock block ? block.Statements : [written];
        var parameters = string.IsNullOrEmpty(keys)
            ? Param("value", declaredType(indexer.Type))
            : $"{keys}, {Param("value", declaredType(indexer.Type))}";
        var value = JsExpr.Identifier("value");
        var handed = JsExpr.Identifier(HandedValue);
        IReadOnlyList<JsStatement> setter = WritesValue(set)
            ? [JsStatement.Const(HandedValue, value), .. statements, JsStatement.Return(handed)]
            : [.. statements, JsStatement.Return(value)];
        yield return JsClassMember.Method("", setName, "", parameters, "",
            JsStatement.Block(setter)) with { Origin = new JsOrigin(set) };
    }

    /// <summary>
    /// An event's <c>add</c> and <c>remove</c> accessors as the two methods of its twin every subscription
    /// calls (<see cref="CodeGen.EventAccessors"/>, #746), each taking the handler as C#'s <c>value</c>, static for a
    /// static event. One path for a class, a static class, a component, a record and a struct (#1445): only
    /// the class's emitter wrote them, and <c>s.$add$fired(h)</c> on a record threw where .NET counts.
    /// </summary>
    /// <param name="e">The event, declared with accessors or field-like (which yields nothing).</param>
    /// <param name="declaredType">The emitter's annotation for a declared type.</param>
    /// <param name="asStatic">Emit them as statics whatever the event's modifiers say: a static class's
    /// members are its twin's statics.</param>
    /// <remarks>An accessor that stays on the server, a <c>[ServerOnly]</c> one, is no member of any twin
    /// (<see cref="Parser.ComponentParser.StaysOnTheServer"/>).</remarks>
    public IEnumerable<JsClassMember> EventAccessors(EventDeclarationSyntax e, Func<TypeSyntax?, string> declaredType, bool asStatic)
    {
        if (e.AccessorList is null) yield break;
        var symbol = _modelFor(e)?.GetDeclaredSymbol(e) as IEventSymbol;
        var twin = symbol?.MemberTwinName() ?? e.Identifier.ValueText.ToCamelCase();
        var modifiers = asStatic || e.Modifiers.Any(SyntaxKind.StaticKeyword) ? "static " : "";
        var parameter = Param("value", declaredType(e.Type));
        foreach (var accessor in e.AccessorList.Accessors)
        {
            var verb = accessor.Keyword.ValueText;
            if (verb is not ("add" or "remove")
                || Parser.ComponentParser.StaysOnTheServer(accessor, inAComponent: false, _modelFor(accessor))) continue;
            JsStatement? body = accessor.Body is { } block ? AccessorBody(block)
                : accessor.ExpressionBody is { } arrow ? ExpressionBody(arrow.Expression, returns: false)
                : null;
            if (body is not null)
                yield return JsClassMember.Method(modifiers, CodeGen.EventAccessors.Name(verb, twin), "", parameter, "", body)
                    with { Origin = new JsOrigin(accessor) };
        }
    }

    /// <summary>The value an indexer's setter was handed, kept where its body reassigns <c>value</c>:
    /// <c>$</c> cannot begin a C# identifier, so the body names nothing by it.</summary>
    private const string HandedValue = "$value";

    /// <summary>
    /// Whether a setter's body may write its <c>value</c>, as the bound tree's data flow says: an
    /// assignment, a step, an <c>out</c> or <c>ref</c> argument, a lambda that writes it. Where the model
    /// cannot be asked, it may.
    /// </summary>
    private bool WritesValue(AccessorDeclarationSyntax set)
    {
        SyntaxNode? body = (SyntaxNode?)set.Body ?? set.ExpressionBody?.Expression;
        if (body is null) return false;
        var model = _modelFor(set);
        if (model?.GetDeclaredSymbol(set) is not IMethodSymbol { Parameters: [.., var parameter] }) return true;
        var flow = body is ExpressionSyntax expression ? model.AnalyzeDataFlow(expression) : model.AnalyzeDataFlow((StatementSyntax)body);
        return flow is not { Succeeded: true }
            || flow.WrittenInside.Contains(parameter, SymbolEqualityComparer.Default);
    }

    /// <summary>
    /// Whether a method's twin is an async function: an <c>async</c> method, whose body awaits, and
    /// one that returns a <c>Task</c> without awaiting, whose value is a Promise either way. Asked of
    /// the return type's symbol: the name alone made a method returning a type called
    /// <c>TaskItem</c> async, and its callers read a Promise (#432). The name decides only where
    /// there is no model to ask.
    /// </summary>
    public bool IsAsync(MethodDeclarationSyntax method)
    {
        if (method.Modifiers.Any(SyntaxKind.AsyncKeyword)) return true;
        var model = _modelFor(method.ReturnType);
        var returned = model?.GetSymbolInfo(method.ReturnType).Symbol as ITypeSymbol
            ?? model?.GetTypeInfo(method.ReturnType).Type;
        if (returned is null || returned.TypeKind == TypeKind.Error)
            return method.ReturnType.ValueText().StartsWith("Task");
        return returned.OriginalDefinition.ToDisplayString()
            is "System.Threading.Tasks.Task" or "System.Threading.Tasks.Task<TResult>";
    }

    /// <summary>
    /// An accessor's block as its body, lowered as a method's is: a getter that yields fills a
    /// buffer and returns it, where it wrote <c>yield</c> outside a generator and the module did
    /// not parse (#432).
    /// </summary>
    public JsStatement AccessorBody(BlockSyntax block)
    {
        var isIterator = block.IsIteratorBody();
        if (isIterator) ReportIfEndless(block);
        return Body(block, null, isIterator, []);
    }

    /// <summary>
    /// A member's body as IR, so each statement reaches the class writer carrying the C# it came
    /// from and the source map leads a frame or a breakpoint to it (#293): converted as text, the
    /// body lost every origin before the writer saw it, and the map stopped at the method's first
    /// line. The variables the body's expressions declare are each statement's to declare
    /// (ExpressionVariableScanner, #484), with C#'s scope.
    /// <para>
    /// The two shapes a lowering wraps around the body are IR as well: an iterator's buffer, and the
    /// arrow an <c>out</c> or <c>ref</c> parameter's body runs in (<see cref="OutParameters.Body"/>).
    /// Both wrapped the body's TEXT, so neither body mapped a single line (#487).
    /// </para>
    /// <para>
    /// An iterator's and an async method's of a struct that write <c>this</c> run on a copy of it, which C# makes when it is
    /// called (<see cref="ValueCopies.StartsOnACopy"/>, #2857).
    /// </para>
    /// </summary>
    public JsStatement Body(BlockSyntax? block, ExpressionSyntax? expressionBody, bool isIterator,
        IReadOnlyList<ParameterSyntax> byReference)
    {
        if (byReference.Count > 0) return OutParameters.Body(block, expressionBody, byReference, _converter);
        var owner = block?.Parent ?? expressionBody?.Parent?.Parent;
        if (owner is null || _modelFor(owner)?.GetDeclaredSymbol(owner) is not IMethodSymbol method
            || !ValueCopies.StartsOnACopy(method, _converter.Compilation))
            return Lowered(block, expressionBody, isIterator);
        // The function stands one level into the body, and its block converts at the depth it is laid out at.
        var depth = _converter.Depth + 1;
        var body = _converter.InBlock(() => Lowered(block, expressionBody, isIterator));
        return JsStatement.Block([
            JsStatement.Return(JsExpr.Call(
                JsExpr.Member(JsExpr.FunctionBlock(TypeAnnotations ? "this: any" : "", body with { Origin = owner }, _converter.Layout,
                    depth, method.IsAsync), "call"),
                ValueCopies.CopyOfThis(method.ContainingType))),
        ]) with { Origin = owner };
    }

    private JsStatement Lowered(BlockSyntax? block, ExpressionSyntax? expressionBody, bool isIterator)
    {
        if (block is null)
            return expressionBody is null ? JsStatement.Block([]) : ExpressionBody(expressionBody, returns: true);
        if (!isIterator) return _converter.ConvertBlockIr(block);

        // An iterator's yields lower to pushes onto a buffer the body fills and returns, so the
        // buffer is named while the body converts.
        JsStatement converted;
        _converter.SetIteratorBuffer(IteratorBufferName);
        try
        {
            converted = _converter.ConvertBlockIr(block);
        }
        finally
        {
            _converter.SetIteratorBuffer(null);
        }
        // The buffer's two lines are the declaration's, as an out parameter's wrapper is: the body's
        // statements carry their own origins, and without one here those two inherited none.
        return JsStatement.Block([
            JsStatement.Const(IteratorBufferName, JsExpr.Array([])),
            .. converted is JsBlock filled ? filled.Statements : [converted],
            JsStatement.Return(JsExpr.Identifier(IteratorBufferName)),
        ]) with { Origin = block.Parent ?? block };
    }

    /// <summary>
    /// An expression body as the block of its member: a return, or the bare statement where a
    /// setter or a constructor has nothing to return, with what it declares in front, all carrying
    /// the expression, so the map leads a frame in it to its line (#293). The concise body's one
    /// lowering (<see cref="CSharpToJsConverter.ConvertExpressionBodyIr"/>), the one a lambda's
    /// takes: written here as a raw statement, it took a lambda inside it to the text, and every line
    /// of that lambda's block with it (#492).
    /// </summary>
    public JsBlock ExpressionBody(ExpressionSyntax expression, bool returns) =>
        _converter.ConvertExpressionBodyIr(expression, returns);

    /// <summary>One parameter in a hand-written signature: annotated in TypeScript mode, bare in
    /// plain-JavaScript mode.</summary>
    public string Param(string name, string type) => TypeAnnotations ? $"{name}: {type}" : name;

    /// <summary>A parameter with its default, or a rest parameter.</summary>
    public string ParamWithDefault(string name, string type, string? convertedDefault,
        bool rest = false) =>
        // `params xs` is a REST parameter. Emitted as a plain one it bound only the FIRST argument
        // (`Count("a", "b")` answered 1) and was undefined when none were passed, which threw on
        // the first read of `.length`.
        rest ? $"...{Param(name, type)}"
        : convertedDefault is null ? Param(name, type)
        : convertedDefault == "undefined" && TypeAnnotations ? $"{name}?: {type}"
        : $"{Param(name, type)} = {convertedDefault}";

    /// <summary>
    /// An iterator that never ends is ordinary C# — the caller stops taking. Materialised into an
    /// array it is a hang, and a hung tab says nothing about why. Named here instead.
    /// </summary>
    public void ReportIfEndless(BlockSyntax? body)
    {
        if (body.FindEndlessYieldLoop() is not { } loop) return;
        _converter.Report(loop, ConversionSeverity.Error, "EQ2005",
            "This iterator never finishes, and iterators are MATERIALISED into an array — the loop "
            + "would run forever instead of yielding lazily. Give the loop an end (a bound, a "
            + "`yield break`), or take what you need inside it and return a finished sequence.");
    }

}
