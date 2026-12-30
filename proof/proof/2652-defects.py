import sys
W=sys.argv[1]+'/src/eQuantic.UI.Compiler/CodeGen/Strategies/'
def edit(path, pairs):
    s=open(W+path).read()
    for a,b in pairs:
        if s.count(a)!=1: print('NOT THERE',path,s.count(a),repr(a[:110])); continue
        s=s.replace(a,b)
    open(W+path,'w').write(s)
D='System.Environment.GetEnvironmentVariable("EQ_DEFECT")'
edit('ValueCopies.cs',[
('''        IsMutableValue(type) ? JsExpr.Opaque(DefaultValue.Of(type, context)) : null;
''',f'''        {D} is "main" ? null : {D} is "zero-for-all" ? JsExpr.Opaque(DefaultValue.Of(type, context))
        : {D} is "structs-alone" && type!.IsTupleType ? null
        : IsMutableValue(type) ? JsExpr.Opaque(DefaultValue.Of(type, context)) : null;
'''),
('''        // An out or a ref that names a member of a value (`p.Deconstruct''',f'''        if ({D} is "main" or "copied-before" && operation is IDeconstructionAssignmentOperation deconstruction)
        {{
            var before = new List<Holder>();
            foreach (var element in Elements(deconstruction.Target))
                if (Owner(element) is {{ }} elementOwner && IsMutableValue(elementOwner.Type))
                    HoldersBefore(elementOwner, node, before, context);
            return Sequence(before, translated);
        }}

        // An out or a ref that names a member of a value (`p.Deconstruct'''),
('''    /// <summary>Storage C# never writes through, and calls''','''    private static IEnumerable<IOperation> Elements(IOperation target) => target is ITupleOperation tuple
        ? tuple.Elements.SelectMany(Elements)
        : [target];

    /// <summary>Storage C# never writes through, and calls'''),
('''RefKind: RefKind.None or RefKind.Out }:
''',f'''RefKind: RefKind.None or RefKind.Out }} taken when taken.Parameter.RefKind == RefKind.None || {D} is not ("main" or "out-in-place"):
'''),
('''            case IParameterReferenceOperation { Parameter.RefKind: RefKind.Ref } when holders is null:
''',f'''            case IParameterReferenceOperation {{ Parameter.RefKind: RefKind.Ref }} when {D} is not ("main" or "ref-in-place") && holders is null:
'''),
('''        && (parameter.ContainingSymbol is not IMethodSymbol method || method.MethodKind == MethodKind.Constructor
            || method.IsExtensionMethod && parameter.Ordinal == 0);
''',f'''        && {D} is not "main"
        && (parameter.ContainingSymbol is not IMethodSymbol method ? {D} is not "receiver-handed-back"
            : method.MethodKind == MethodKind.Constructor ? {D} is not "ctor-handed-back"
            : {D} is not "receiver-handed-back" && method.IsExtensionMethod && parameter.Ordinal == 0);
'''),
('''        while (target is ParenthesizedExpressionSyntax parenthesized) target = parenthesized.Expression;
        return target is ThisExpressionSyntax
''',f'''        while ({D} is not "wrapped-missed" && target is ParenthesizedExpressionSyntax parenthesized) target = parenthesized.Expression;
        return {D} is not ("main" or "this-destructured") && target is ThisExpressionSyntax
'''),
('''        IsWrittenInPlace(target, context) ? $"Object''',f'''        {D} is not "in-place-only" && IsWrittenInPlace(target, context) ? $"Object'''),
('''|| IsWrittenInPlace(operation)) && IsMutable''',f'''|| {D} is not "gives-its-own" && IsWrittenInPlace(operation)) && IsMutable'''),
('''            ITupleOperation tuple => !IsAssigned(tuple),
''',f'''            ITupleOperation tuple => {D} is "main" or "targets-flow" || !IsAssigned(tuple),
'''),
('''holders is null || Pure(part);''',f'''{D} is not ("main" or "pure-only") && holders is null || {D} is "pure-nowhere" || Pure(part);'''),
('''        var before = HoldersOf(argument, context).Count > 0 ?''',f'''        var before = {D} is "before-the-call" || HoldersOf(argument, context).Count > 0 ?'''),
])
edit('DeconstructionPattern.cs',[
('''            if (target is MemberAccessExpressionSyntax { Expression: not (ThisExpressionSyntax or BaseExpressionSyntax) } piece
''',f'''            if ({D} is not ("main" or "value-captured") && target is MemberAccessExpressionSyntax {{ Expression: not (ThisExpressionSyntax or BaseExpressionSyntax) }} piece
'''),
('''            var copies = holders.Count > 0''',f'''            if ({D} is "main" or "copied-before") return "";
            var copies = holders.Count > 0'''),
(''' || ValueCopies.IsWrittenInPlace(target, context);
            foreach''',f''' || {D} is not "kept-own" && ValueCopies.IsWrittenInPlace(target, context);
            foreach'''),
('''        || part is ExpressionSyntax target && ValueCopies''',f'''        || {D} is not "destructured" && part is ExpressionSyntax target && ValueCopies'''),
('''            var anything = context''',f'''            if ({D} is "copied-once") return string.Concat(copies.Select(holder => $"{{JsExprWriter.Write(holder.Copied)}}, "));
            var anything = context'''),
('''        target is ParenthesizedExpressionSyntax parenthesized ?''',f'''        {D} is not "main" && target is ParenthesizedExpressionSyntax parenthesized ?'''),
])
edit('Expressions/InvocationStrategy.cs',[
('''                    return $"{Copied(entry.Argument)}{ValueCopies.Assigned(''',f'''                    return {D} is "answer-rebinds" ? $"{{Copied(entry.Argument)}}{{entry.Target}} = $o.{{entry.Field}}, " : $"{{Copied(entry.Argument)}}{{ValueCopies.Assigned('''),
])
edit('Types/NullableStrategy.cs',[
('''                return $"({expr} ?? {DefaultValue.Of(underlying, context, _ => "null")})";
''',f'''                if ({D} is "main" && underlying is not null && underlying.SpecialType is SpecialType.System_Char or SpecialType.System_DateTime or SpecialType.None && underlying is not {{ TypeKind: TypeKind.Enum }}) return $"({{expr}} ?? null)";
                if ({D} is "generic-undefined") return $"({{expr}} ?? {{DefaultValue.Of(underlying, context)}})";
                return $"({{expr}} ?? {{DefaultValue.Of(underlying, context, _ => "null")}})";
'''),
])
edit('Statements/LocalDeclarationStrategy.cs',[
('''{ IsTupleType: true } ? ": any" : "";''',f'''{{ IsTupleType: true }} && {D} is not ("main" or "tuple-untyped") ? ": any" : "";'''),
])
edit('Expressions/MemberAccessStrategy.cs',[
('''            symbol is IFieldSymbol { IsStatic: false } &&''',f'''            {D} is not ("main" or "super-field") && symbol is IFieldSymbol {{ IsStatic: false }} &&'''),
])
edit('../OutParameters.cs',[
('''converter.Unassigned(parameter) is { } value ?''',f'''{D} is not "out-undefined" && converter.Unassigned(parameter) is {{ }} value ?'''),
])
