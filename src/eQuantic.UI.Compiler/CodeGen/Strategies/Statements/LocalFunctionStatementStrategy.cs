using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// A local function becomes a <c>const</c> arrow beside the code that calls it (the converter
/// hoists these to the top of their block, since C# hoists local functions and a const is not).
/// An ARROW rather than a <c>function</c>: a C# local function can use the instance —
/// <c>this._findText</c> — and a <c>function</c> declaration rebinds <c>this</c> to undefined in
/// a module, so every capture read as a TypeError the first time it ran. Its body reaches the
/// writer as IR, so each statement in it maps to its own line (#293).
/// </summary>
public class LocalFunctionStatementStrategy : IStatementStrategy
{
    public bool CanConvert(StatementSyntax node, ConversionContext context)
    {
        return node is LocalFunctionStatementSyntax;
    }

    public JsStatement Convert(StatementSyntax node, ConversionContext context)
    {
        var localFn = (LocalFunctionStatementSyntax)node;
        // The name every reference reaches too (LocalFunctionName): camel-cased, a legal JS
        // identifier, and renamed where the member already holds it. Naming it here by hand is how
        // the declaration and the references drifted.
        var name = LocalFunctionName.Of(localFn, context);
        var isAsync = localFn.Modifiers.Any(SyntaxKind.AsyncKeyword);

        // With `out`/`ref` parameters, the callee contract every call site unwraps (OutParameters):
        // the outs leave the signature and everything comes back in one {outs, $} object, as a
        // method's and a lambda's do. The local function kept its outs as plain parameters and
        // returned the bare value, so the call read each out as undefined (#541).
        var byReference = OutParameters.Of(localFn.ParameterList);
        // A parameter the body never reads takes an underscore and keeps its place (UnreadParameters,
        // #1992), as a method's always did: the runtime's build refuses an unused name.
        var signature = localFn.ParameterList.Parameters.Where(p => !OutParameters.IsOut(p)).ToList();
        var names = UnreadParameters.Of(signature, (SyntaxNode?)localFn.Body ?? localFn.ExpressionBody,
            context.SemanticHelper.GetSymbol, context.SemanticHelper.GetDeclaredSymbol);
        if (byReference.Count > 0)
        {
            var kept = string.Join(", ", signature.Select(p => Parameter(p, names.NameOf(p), context)));
            // Never async: C# refuses an `out` or a `ref` parameter on an async local function (CS1988).
            return JsStatement.Const(name, JsExpr.ArrowBlock(kept,
                OutParameters.Body(localFn.Body, localFn.ExpressionBody?.Expression, byReference, context.Converter),
                context.Layout, context.Depth));
        }

        var parameters = string.Join(", ", signature.Select(p => Parameter(p, names.NameOf(p), context)));

        // An expression body becomes a block with one return, carrying the expression, so both
        // forms read and map the same — and what the expression declares is declared in front of
        // the return, inside the function, where each call has its own.
        var body = localFn.Body != null
            ? context.Converter.ConvertBlockIr(localFn.Body)
            : context.Converter.ConvertExpressionBodyIr(localFn.ExpressionBody!.Expression, returns: true);

        // The `async` has to cross (read above). A C# local function that awaits becomes a JS arrow
        // that awaits, and an arrow that is not `async` makes `await` in its body a SyntaxError —
        // the module then fails to parse, which is a build that succeeds and a page that never
        // runs. Lambdas already carry it (LambdaExpressionStrategy) and so do component methods;
        // this one dropped it, so the shape only broke where somebody wrote a local async helper.
        // A const bound to the arrow any lambda's block is (#384); a statement in the body with no
        // origin of its own belongs to the function.
        return JsStatement.Const(name, JsExpr.ArrowBlock(parameters, body with { Origin = context.Converter.Source(localFn) }, context.Layout, context.Depth, isAsync, Returns(localFn, isAsync, context)));
    }

    /// <summary>
    /// The return type C# declared, as the method's own annotation is: the parameters always said theirs,
    /// and without this TypeScript inferred the DERIVED type a body returns, so a variable the function
    /// initialized refused the sibling C# lets it take (#793). A named type alone, as a local's annotation,
    /// and an async function's <c>Task&lt;T&gt;</c> as a promise of it; what is not named keeps what
    /// TypeScript infers. A null C# lets the function return keeps it too, since the twin writes it as
    /// null: a return written with <c>?</c>, one where nullable annotations are off, as
    /// <c>Base Find() { return null; }</c> in a <c>#nullable disable</c> file, and a null or a default the
    /// body forgives with <c>!</c>.
    /// </summary>
    private static string Returns(LocalFunctionStatementSyntax localFn, bool isAsync, ConversionContext context)
    {
        if (!context.TypeAnnotations) return "";
        // The symbol's return, which carries the nullable annotation the type's syntax alone does not.
        if (context.SemanticHelper.GetDeclaredSymbol(localFn) is not IMethodSymbol function) return "";
        if (Named(localFn, function, isAsync, context) is { } named) return named;
        return context.Converter.Compilation is { } compilation && Recursion.ReachesItself(function, compilation)
               && Declared(localFn, function, isAsync, context) is { } declared
            ? ": " + declared
            : "";
    }

    /// <summary>The named return a function says whether or not it reaches itself, or null where inference is left
    /// to read it.</summary>
    private static string? Named(LocalFunctionStatementSyntax localFn, IMethodSymbol function, bool isAsync,
        ConversionContext context)
    {
        if (localFn.ReturnType is NullableTypeSyntax) return null;
        var returned = function.ReturnType;
        if (isAsync)
        {
            // What the body returns is the task's argument; a Task with none returns nothing to name.
            if (returned is not INamedTypeSymbol { Name: "Task", Arity: 1 } task
                || task.ContainingNamespace?.ToDisplayString() != "System.Threading.Tasks") return null;
            returned = task.TypeArguments[0];
        }
        if (NullableReturn.LetsANullThrough(returned, localFn.Body, localFn.ExpressionBody)) return null;
        if (TsNamedType.For(returned, context) is not { } name || name == "any") return null;
        return isAsync ? $": Promise<{name}>" : $": {name}";
    }

    /// <summary>
    /// The return C# declares, whatever it is, for a function that reaches itself (<see cref="Recursion"/>, #1991):
    /// TypeScript cannot infer it, and a return the named rule leaves to inference is refused there. Spelled as a
    /// parameter of the type is (<see cref="ParameterType"/>): an async function's as the promise of its task's
    /// argument, and a reference C# lets be null as one that may be. Null where nothing is returned and nothing needs
    /// saying (<see cref="MethodLowering.SaysItReturnsNothing"/>).
    /// </summary>
    private static string? Declared(LocalFunctionStatementSyntax localFn, IMethodSymbol function, bool isAsync,
        ConversionContext context)
    {
        if (isAsync)
        {
            if (MethodLowering.TaskArgument(localFn.ReturnType) is { } argument
                && function.ReturnType is INamedTypeSymbol { TypeArguments: [var inner] })
                return $"Promise<{NullableReturn.MayBeNull(ParameterType(argument, context), argument, inner, localFn.Body, localFn.ExpressionBody)}>";
            return MethodLowering.SaysItReturnsNothing(localFn.ExpressionBody, context.SemanticHelper.GetType) ? "Promise<void>" : null;
        }
        if (function.ReturnsVoid) return MethodLowering.SaysItReturnsNothing(localFn.ExpressionBody, context.SemanticHelper.GetType) ? "void" : null;
        // A function that returns its task, unmarked, answers the promise its body hands back: the task itself, which
        // may be a null C# lets through, and no value of its own to read a null from.
        if (function.ReturnType is INamedTypeSymbol { Name: "Task" or "ValueTask" } task
            && task.ContainingNamespace?.ToDisplayString() == "System.Threading.Tasks")
        {
            var promise = task.TypeArguments is [_]
                ? MethodLowering.TaskArgument(localFn.ReturnType) is { } argument
                    ? $"Promise<{ParameterType(argument, context)}>"
                    : "Promise<any>"
                : "Promise<void>";
            return NullableReturn.TaskMayBeNull(promise, function.ReturnType, localFn.Body, localFn.ExpressionBody);
        }
        return NullableReturn.MayBeNull(ParameterType(localFn.ReturnType, context), localFn.ReturnType, function.ReturnType,
            localFn.Body, localFn.ExpressionBody);
    }

    /// <summary>
    /// A parameter as TypeScript: typed when annotations are on, a <c>params</c> one as a rest
    /// parameter, a defaulted one as optional (or with its default, where the value is a real one).
    /// </summary>
    private static string Parameter(ParameterSyntax parameter, string name, ConversionContext context)
    {
        var type = ParameterType(parameter.Type, context);
        var rest = BoundArguments.IsRest(parameter, context.SemanticModel?.Compilation ?? context.ProjectCompilation);
        var name_ = context.TypeAnnotations ? $"{name}: {type}" : name;

        if (rest) return $"...{name_}";
        if (parameter.Default is null) return name_;

        var value = context.Converter.ConvertExpression(parameter.Default.Value);
        if (value is "undefined" or "null")
            return context.TypeAnnotations ? $"{name}?: {type}" : $"{name} = {value}";
        return $"{name_} = {value}";
    }

    /// <summary>
    /// A parameter's type: the mapper's spelling, and where the mapper only echoed the name, what the
    /// type crosses as (<see cref="TsStandIn"/>): a local function taking an exception, an interface,
    /// an enum or a delegate of its own named a type no module defines.
    /// </summary>
    private static string ParameterType(TypeSyntax? declared, ConversionContext context)
    {
        var mapped = TypeScriptEmitter.CSharpTypeToTypeScript(declared?.ValueText());
        var asked = declared is NullableTypeSyntax wrapper ? wrapper.ElementType : declared;
        if (asked is null) return mapped;
        var spelled = TypeScriptEmitter.NormalizeQualification(asked.ValueText());
        if (TypeScriptEmitter.CSharpTypeToTypeScript(spelled) != spelled
            || context.SemanticHelper.GetType(asked) is not { } resolved
            || TsStandIn.For(resolved, context.UsedRuntimeTypes) is not { } standIn)
            return mapped;
        return declared is NullableTypeSyntax && standIn != "any" ? TypeScriptEmitter.OrNull(standIn) : standIn;
    }

    public int Priority => 10;
}
