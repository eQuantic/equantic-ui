"""The wrong versions of #2652's fix, each behind EQ_DEFECT, for the rule as it is since every ref and out is a reference."""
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
edit('Strategies/VariableReference.cs', [
("""symbol is IParameterSymbol { RefKind: RefKind.Ref or RefKind.Out };""", f"""symbol is IParameterSymbol {{ RefKind: RefKind.Ref or RefKind.Out }} && {D} is not "by-value";"""),
("""        SyntaxNode written = argument;
        while (written.Parent""", f"""        if ({D} is "by-value") return null;
        SyntaxNode written = argument;
        while ({D} is not "parens" && written.Parent"""),
("""        var zero = parameter.RefKind == RefKind.Out
            ?""", f"""        var zero = parameter.RefKind == RefKind.Out && {D} is not "out-undefined"
            ?"""),
("""            is { RefKind: RefKind.Ref } parameter
            ?""", f"""            is {{ RefKind: RefKind.Ref }} parameter && {D} is not "receiver-left-out"
            ?"""),
("""            if (part is JsLiteral) return""", f"""            if (part is JsLiteral || {D} is "place-again") return"""),
("""self: () => Taken(JsExpr.This));""", f"""self: {D} is "accessors-this" ? null : () => Taken(JsExpr.This));"""),
("""        var copies = ValueCopies.WritesACopy(target, context)
""", f"""        var copies = {D} is not "no-copy" && ValueCopies.WritesACopy(target, context)
"""),
("""            || !invoke.Parameters.Zip""", f"""            || {D} is "not-adapted" || !invoke.Parameters.Zip"""),
("""{{ {Value}: this.$clone() }}""", f"""{{{{ {{Value}}: {{({D} is "self-shared" ? "this" : "this.$clone()")}} }}}}"""),
("""            if (references.Count == 0) return call;""", f"""            if (references.Count == 0 || {D} is "self-lost") return call;"""),
("""        if (!context.TypeAnnotations || target is Decl""", f"""        if (!context.TypeAnnotations || {D} is "narrowed" || target is Decl"""),
("""$"$z = null; {write}\"""", f"""$"{{({D} is "zero-kept" ? "" : "$z = null; ")}}{{write}}\""""),
])
edit('TwinConstructor.cs', [
("""    private bool SharesVariables(ConstructorDeclarationSyntax constructor)
    {
""", f"""    private bool SharesVariables(ConstructorDeclarationSyntax constructor)
    {{
        if ({D} is "chain-apart") return false;
"""),
("""(held.Contains(declared) ||""", f"""(({D} is not "chain-lambda-apart" && held.Contains(declared)) ||"""),
("""            || chain.ArgumentList.Arguments.SelectMany""", f"""            || {D} is not "chain-out-apart" && chain.ArgumentList.Arguments.SelectMany"""),
])
edit('Strategies/Statements/SwitchBlock.cs', [
("""        if (local.Parent?.Parent is not LocalDeclarationStatementSyntax { IsConst""", f"""        if ({D} is "switch-not-shared" || local.Parent?.Parent is not LocalDeclarationStatementSyntax {{ IsConst"""),
("""        statement is LocalFunctionStatementSyntax or LocalDeclarationStatementSyntax { IsConst: true };""",
 f"""        {D} is not "switch-functions-apart" && statement is LocalFunctionStatementSyntax or LocalDeclarationStatementSyntax {{ IsConst: true }};"""),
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
edit('Strategies/ValueCopies.cs', [
('''        IsMutableValue(type) ? JsExpr.Opaque(DefaultValue.Of(type, context)) : null;
''', f'''        {D} is "no-zero" ? null : {D} is "zero-for-all" ? JsExpr.Opaque(DefaultValue.Of(type, context))
        : {D} is "structs-alone" && type!.IsTupleType ? null
        : IsMutableValue(type) ? JsExpr.Opaque(DefaultValue.Of(type, context)) : null;
'''),
('''        node is ThisExpressionSyntax && context''', f'''        {D} is not "this-no-copy" && node is ThisExpressionSyntax && context'''),
('''        // An out that names a member of a value (`p.Deconstruct''', f'''        if ({D} is "copied-before" && operation is IDeconstructionAssignmentOperation deconstruction)
        {{
            var before = new List<Holder>();
            foreach (var element in Elements(deconstruction.Target))
                if (Owner(element) is {{ }} elementOwner && IsMutableValue(elementOwner.Type))
                    HoldersBefore(elementOwner, node, before, context);
            return Sequence(before, translated);
        }}

        // An out that names a member of a value (`p.Deconstruct'''),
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
edit('Strategies/Types/NullableStrategy.cs', [
("""                var zero = DefaultValue.Of(underlying, context, _ => "null");""",
 f"""                var zero = {D} is "generic-undefined" ? DefaultValue.Of(underlying, context) : DefaultValue.Of(underlying, context, _ => "null");"""),
])
edit('Strategies/Statements/LocalDeclarationStrategy.cs', [
("""                { IsTupleType: true } => ": any",""", f"""                {{ IsTupleType: true }} when {D} is not "tuple-untyped" => ": any","""),
("""{ IsReferenceType: true } type when IsHanded""", f"""{{ IsReferenceType: true }} type when {D} is not "handed-untyped" && IsHanded"""),
])
edit('Strategies/Expressions/MemberAccessStrategy.cs', [
('''            IFieldSymbol { IsStatic: false } => true,
            IPropertySymbol property => Prop''', f'''            IFieldSymbol {{ IsStatic: false }} => {D} is not "super-field",
            IPropertySymbol property => {D} is not "super-property" && Prop'''),
])
sys.exit(1 if missing else 0)
