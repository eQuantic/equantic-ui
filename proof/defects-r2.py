"""The wrong versions of #2652's fix, each behind EQ_DEFECT, for the rule as it is since a ref is handed back everywhere."""
import sys
W = (sys.argv[1] if len(sys.argv) > 1 else '/Volumes/Data/edgar/projects/equantic/equantic-ui-declared-zero') + '/src/eQuantic.UI.Compiler/CodeGen/'
missing = 0
def edit(path, pairs):
    global missing
    s = open(W + path, encoding='utf-8').read()
    for a, b in pairs:
        if s.count(a) != 1: missing += 1; print('NOT THERE', path, s.count(a), repr(a[:110])); continue
        s = s.replace(a, b)
    open(W + path, 'w', encoding='utf-8').write(s)
D = 'System.Environment.GetEnvironmentVariable("EQ_DEFECT")'
edit('Strategies/ConstructorReference.cs', [
('''        SyntaxNode written = argument;
        while (written.Parent''', f'''        if ({D} is "ctor-value") return null;
        SyntaxNode written = argument;
        while ({D} is not "ctor-parens" && written.Parent'''),
('''Is(ISymbol? symbol) => symbol is''', f'''Is(ISymbol? symbol) => {D} is not "ctor-value" && symbol is'''),
('''            || context.SemanticHelper.GetArgument(handed)?''', f'''            || {D} is not "readonly-by-reference" && context.SemanticHelper.GetArgument(handed)?'''),
('''        var zero = handed.RefKindKeyword''', f'''        var zero = {D} is not "ctor-out-no-zero" && handed.RefKindKeyword'''),
('''            if (part is JsLiteral) return''', f'''            if (part is JsLiteral || {D} is "ctor-place-again") return'''),
('''            ? string.Concat(holders.Select(holder => $"{JsExprWriter.Write(holder.Copied)}; "))''',
 f'''            && {D} is not "ctor-no-copy"
            ? string.Concat(holders.Select(holder => $"{{JsExprWriter.Write(holder.Copied)}}; "))'''),
])
edit('OutParameters.cs', [
('''converter.Unassigned(parameter) is { } value ?''', f'''{D} is not "out-undefined" && converter.Unassigned(parameter) is {{ }} value ?'''),
('''&& !parameter.Modifiers.Any(SyntaxKind.ReadOnlyKeyword);''', f'''&& ({D} is "readonly-by-reference" || !parameter.Modifiers.Any(SyntaxKind.ReadOnlyKeyword));'''),
('''in converter.NamesOfACaller(byReference[at]))''', f'''in {D} is "override-own-name" ? [] : converter.NamesOfACaller(byReference[at]))'''),
('''if (holders.TryAdd(called, name)) carried.Add($"{called}: {name}");''',
 f'''if (holders.TryAdd(called, name)) carried.Insert({D} is "names-interleaved" ? carried.IndexOf(name) + 1 : carried.Count, $"{{called}}: {{name}}");'''),
])
edit('CSharpToJsConverter.cs', [
('''                result = ValueCopies.Kept(expression, result, _context);
''', f'''                if ({D} is not "kept-after-settle") result = ValueCopies.Kept(expression, result, _context);
'''),
('''                result = ValueFlow.Settle(expression, result, _context);
''', f'''                result = ValueFlow.Settle(expression, result, _context);
                if ({D} is "kept-after-settle") result = ValueCopies.Kept(expression, result, _context);
'''),
])
edit('TwinConstructor.cs', [
('''                if (byReference) type = ''', f'''                if (byReference && {D} is not "no-typed-ref") type = '''),
('''        if (constructor.Initializer is not { ArgumentList.Arguments.Count: > 0 } chain ||''',
 f'''        if ({D} is "chain-param-stale" || constructor.Initializer is not {{ ArgumentList.Arguments.Count: > 0 }} chain ||'''),
])
edit('Strategies/Statements/SwitchStatementStrategy.cs', [
('''        local.Parent?.Parent is LocalDeclarationStatementSyntax { IsConst: false,''',
 f'''        {D} is not "switch-not-shared" && local.Parent?.Parent is LocalDeclarationStatementSyntax {{ IsConst: false,'''),
])
edit('Strategies/ValueCopies.cs', [
('''        IsMutableValue(type) ? JsExpr.Opaque(DefaultValue.Of(type, context)) : null;
''', f'''        {D} is "no-zero" ? null : {D} is "zero-for-all" ? JsExpr.Opaque(DefaultValue.Of(type, context))
        : {D} is "structs-alone" && type!.IsTupleType ? null
        : IsMutableValue(type) ? JsExpr.Opaque(DefaultValue.Of(type, context)) : null;
'''),
('''        node is ThisExpressionSyntax && context''', f'''        {D} is not "this-no-copy" && node is ThisExpressionSyntax && context'''),
('''        // An out or a ref that names a member of a value (`p.Deconstruct''', f'''        if ({D} is "copied-before" && operation is IDeconstructionAssignmentOperation deconstruction)
        {{
            var before = new List<Holder>();
            foreach (var element in Elements(deconstruction.Target))
                if (Owner(element) is {{ }} elementOwner && IsMutableValue(elementOwner.Type))
                    HoldersBefore(elementOwner, node, before, context);
            return Sequence(before, translated);
        }}

        // An out or a ref that names a member of a value (`p.Deconstruct'''),
('''    /// <summary>Storage C# never writes through, and calls''', '''    private static IEnumerable<IOperation> Elements(IOperation target) => target is ITupleOperation tuple
        ? tuple.Elements.SelectMany(Elements)
        : [target];

    /// <summary>Storage C# never writes through, and calls'''),
('''Parameter.RefKind: RefKind.None or RefKind.Out or RefKind.Ref }:
''', f'''Parameter.RefKind: RefKind.None or RefKind.Out or RefKind.Ref }} taken
                when taken.Parameter.RefKind == RefKind.None || {D} is not "by-reference-in-place":
'''),
('''        IsThis(target) ? $"Object''', f'''        {D} is not "this-assigned" && IsThis(target) ? $"Object'''),
('''holders is null || Pure(part);''', f'''{D} is not "pure-only" && holders is null || {D} is "pure-nowhere" || Pure(part);'''),
('''        var before = HoldersOf(argument, context).Count > 0 ?''', f'''        var before = {D} is "before-the-call" || HoldersOf(argument, context).Count > 0 ?'''),
('''            ITupleOperation tuple => !IsAssigned(tuple),
''', f'''            ITupleOperation tuple => {D} is "targets-flow" || !IsAssigned(tuple),
'''),
('''            IConditionalOperation choice => !Ref''', f'''            IConditionalOperation choice => {D} is not "flows-direct-only" && !Ref'''),
('''chosen } arm => Ref''', f'''chosen }} arm => {D} is not "flows-direct-only" && Ref'''),
('''            IIsPatternOperation match => Names''', f'''            IIsPatternOperation match => {D} is not "pattern-shares" && Names'''),
('''IArgumentOperation { Parameter.RefKind: RefKind.None or RefKind.Ref } => true,''',
 f'''IArgumentOperation {{ Parameter.RefKind: RefKind.None or RefKind.Ref }} handed => handed.Parameter!.RefKind == RefKind.None || {D} is not "this-by-ref-shared",'''),
])
edit('Strategies/DeconstructionPattern.cs', [
('''            if (target is MemberAccessExpressionSyntax { Expression: not (ThisExpressionSyntax or BaseExpressionSyntax) } piece
''', f'''            if ({D} is not "value-captured" && target is MemberAccessExpressionSyntax {{ Expression: not (ThisExpressionSyntax or BaseExpressionSyntax) }} piece
'''),
('''            var copies = holders.Count > 0''', f'''            if ({D} is "copied-before") return "";
            var copies = holders.Count > 0'''),
('''        || part is ExpressionSyntax target && ValueCopies''', f'''        || {D} is not "this-destructured" && part is ExpressionSyntax target && ValueCopies'''),
('''            var anything = context''', f'''            if ({D} is "copied-once") return string.Concat(copies.Select(holder => $"{{JsExprWriter.Write(holder.Copied)}}, "));
            var anything = context'''),
(''' || ValueCopies.IsThis(target);
            foreach''', f''' || {D} is not "this-kept-own" && ValueCopies.IsThis(target);
            foreach'''),
])
edit('Strategies/Expressions/InvocationStrategy.cs', [
('''        string Read(string field) => symbol''', f'''        string Read(string field) => {D} is not "delegate-by-name" && symbol'''),
('''        if (parameter is not { RefKind: RefKind.Ref } ||''', f'''        if ({D} is "receiver-left-out" || parameter is not {{ RefKind: RefKind.Ref }} ||'''),
('''            if (JsExprWriter.IsFixed(part)) return JsExprWriter.Write(part);
            var name = context.Temporaries.Fresh();
            context.Temporaries.Bind(name);
            held''', f'''            if (JsExprWriter.IsFixed(part) || {D} is "receiver-twice") return JsExprWriter.Write(part);
            var name = context.Temporaries.Fresh();
            context.Temporaries.Bind(name);
            held'''),
('''        var copies = ValueCopies.WritesACopy(receiver, context)
''', f'''        var copies = {D} is not "receiver-no-copy" && ValueCopies.WritesACopy(receiver, context)
'''),
('''assignments.Insert(0, writtenBack);''', f'''assignments.Insert({D} is "receiver-last" ? assignments.Count : 0, writtenBack);'''),
])
edit('Strategies/Types/NullableStrategy.cs', [
('''                return $"({expr} ?? {DefaultValue.Of(underlying, context, _ => "null")})";
''', f'''                if ({D} is "generic-undefined") return $"({{expr}} ?? {{DefaultValue.Of(underlying, context)}})";
                return $"({{expr}} ?? {{DefaultValue.Of(underlying, context, _ => "null")}})";
'''),
])
edit('Strategies/Statements/LocalDeclarationStrategy.cs', [
('''{ IsTupleType: true } ? ": any" : "";''', f'''{{ IsTupleType: true }} && {D} is not "tuple-untyped" ? ": any" : "";'''),
])
edit('Strategies/Expressions/MemberAccessStrategy.cs', [
('''            IFieldSymbol { IsStatic: false } => true,
            IPropertySymbol property => Prop''', f'''            IFieldSymbol {{ IsStatic: false }} => {D} is not "super-field",
            IPropertySymbol property => {D} is not "super-property" && Prop'''),
])
sys.exit(1 if missing else 0)
