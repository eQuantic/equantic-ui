# Puts the wrong versions of the seven fixes into the tree it is given, each behind EQ_DEFECT, so that one build holds them all.
# The tree is the build's own, never the one that is committed.
import sys
T = sys.argv[1] + '/src/eQuantic.UI.Compiler/CodeGen/'
D = 'System.Environment.GetEnvironmentVariable("EQ_DEFECT")'
S = 'Strategies/'
edits = {
 'CSharpToJsConverter.cs': [
  ('var written = Strategies.ParenthesizedCallee.Freed(expression, _context);',
   'var written = %s is "parens-main" ? expression : Strategies.ParenthesizedCallee.Freed(expression, _context);' % D),
  ('internal SyntaxNode Source(SyntaxNode node) => _context', 'internal SyntaxNode Source(SyntaxNode node) => %s is "origin-freed" ? node : _context' % D),
  ('&& !Strategies.ValueCopies.IsMutableValue(receiver.Type)', '&& %s is not "block-number" && (%s is "block-all" || !Strategies.ValueCopies.IsMutableValue(receiver.Type))' % (D, D)),
  ('    internal bool Assigns(SyntaxNode member, IParameterSymbol receiver) => _context', '    internal bool Assigns(SyntaxNode member, IParameterSymbol receiver) => %s is "block-reads" || _context' % D)],
 'ConversionContext.cs': [
  ('SemanticHelper.Original(node).GetLocation()', '(%s is "place-freed" ? node : SemanticHelper.Original(node)).GetLocation()' % D)],
 S + 'DeconstructionPattern.cs': [
  ('is IPropertySymbol || ValueCopies.IsWrittenInPlace(target, context);', 'is IPropertySymbol || %s is not "kept-own" && ValueCopies.IsWrittenInPlace(target, context);' % D)],
 S + 'ConstructorReferences.cs': [
  ('if (!IsLost(parameter, context)) return convert();', 'if (%s is "ctor-silent" || !IsLost(parameter, context)) return convert();' % D),
  ('&& ValueCopies.IsAssigned(declared, context));', '&& (%s is "ctor-reads" || ValueCopies.IsAssigned(declared, context)));' % D),
  ('        ValueCopies.HandedOver(argument, Taken(argument, convert, context), context);', '        %s is "ctor-clause" ? Taken(argument, convert, context) : ValueCopies.HandedOver(argument, Taken(argument, convert, context), context);' % D)],
 S + 'Types/TupleExpressionStrategy.cs': [
  ('assigned && OutArgument', '%s is not "discard-hole" && assigned && OutArgument' % D)],
 S + 'Expressions/AssignmentExpressionStrategy.cs': [
  ('if (op == "=" && OutArgument.IsDiscard(assignment.Left, context)) return rightIr;',
   'if (%s is "discard-spelled" ? assignment.Left is IdentifierNameSyntax { Identifier.ValueText: "_" } : op == "=" && OutArgument.IsDiscard(assignment.Left, context)) return rightIr;' % D)],
 S + 'Expressions/UnaryExpressionStrategy.cs': [
  (': ValueCopies.IsByReference(operandSyntax, context)', ': %s is not "step-rebinds" && ValueCopies.IsByReference(operandSyntax, context)' % D),
  ('? ValueCopies.SteppedLast(', '? %s is "key-step" ? place.Modify([], (current, _) => next(current), answerOld) : ValueCopies.SteppedLast(' % D)],
 S + 'Statements/SwitchStatementStrategy.cs': [
  ('return JsStatement.Hoisted(declared, IsHidden(switchStmt, context)', 'return JsStatement.Hoisted(declared, %s is not "switch-outer" && IsHidden(switchStmt, context)' % D)],
 S + 'ParenthesizedCallee.cs': [
  ('if (freed.GetCurrentNode(original) is { } current) context', 'if (%s is not "parens-unmapped" && freed.GetCurrentNode(original) is { } current) context' % D)],
 S + 'Expressions/InvocationStrategy.cs': [
  ('_ when OutArgument.IsDiscard(argument, context) => "",',
   '_ when (%s is "underscore-main" ? argument.Expression is IdentifierNameSyntax { Identifier.ValueText: "_" } : OutArgument.IsDiscard(argument, context)) => "",' % D),
  ('string Given(IArgumentOperation? handed, string field) => handed?.', 'string Given(IArgumentOperation? handed, string field) => %s is not ("closed-main" or "closed-answer") && handed?.' % D),
  ('var receiver = ReferenceReceiver(operation);', 'var receiver = %s is "extension-answer" ? null : ReferenceReceiver(operation);' % D),
  (': target is ThisExpressionSyntax ? "" :', ': %s is not "this-assigned" && target is ThisExpressionSyntax ? "" :' % D),
  ('var answered = JsExprWriter.Write(symbol is null', 'var answered = JsExprWriter.Write(symbol is null || %s is "closed-main"' % D),
  ('if (ValueCopies.IsVariable(access.Expression, context)) record', 'if (%s is not "stale-main" && ValueCopies.IsVariable(access.Expression, context)) record' % D)],
 S + 'Expressions/MemberAccessStrategy.cs': [
  ('IPropertySymbol property => PropertyStore.IsKeptUnderItsName(property),',
   'IPropertySymbol property => %s is not "base-main" && (%s is "base-all" || PropertyStore.IsKeptUnderItsName(property)),' % (D, D))],
 S + 'Expressions/MethodGroupStrategy.cs': [
  ('&& !(symbol is IMethodSymbol inherited &&', '&& !(%s is not "base-main" && symbol is IMethodSymbol inherited &&' % D)],
 S + 'Expressions/InlinedConstantStrategy.cs': [
  ('|| name.StandsAlone() && !IsOfTheClassAround(name, context)', '|| %s is not "glyph-main" && name.StandsAlone() && (%s is "glyph-own" || !IsOfTheClassAround(name, context))' % (D, D)),
  ('IFieldSymbol { IsStatic: true, IsReadOnly: true } f => f.Type,', 'IFieldSymbol { IsStatic: true } f when f.IsReadOnly || %s is "glyph-assigned" => f.Type,' % D)],
 S + 'Statements/SwitchBlockScope.cs': [
  ('var declared = context.SemanticHelper.GetDeclaredSymbol(declaration);\n', 'if (%s is "switch-main") return false;\n        var declared = context.SemanticHelper.GetDeclaredSymbol(declaration);\n' % D),
  ('        deconstruction is\n        {', '        %s is not "switch-names" && deconstruction is\n        {' % D),
  ('if (statement.IsConst)', 'if (%s is not "switch-constant" && statement.IsConst)' % D),
  ('            .Concat(section.Statements.OfType<LocalFunctionStatementSyntax>())\n', '            .Concat(%s is "switch-function" ? [] : section.Statements.OfType<LocalFunctionStatementSyntax>())\n' % D)],
 S + 'ValueCopies.cs': [
  ('        if (target is null || Owner(target) is not { } owner ||', '        if (%s is "order-main" or "order-call" || target is null || Owner(target) is not { } owner ||' % D),
  ('return (value is null ? keys : keys.Append(value)).Any(', 'if (%s is "key-early") keys = [];\n        return (value is null ? keys : keys.Append(value)).Any(' % D),
  ('        IPropertyReferenceOperation { Instance: { } owner } => owner,\n        IImplicit', '        IPropertyReferenceOperation { Instance: { } owner } when %s is not "indexer-main" => owner,\n        IImplicit' % D),
  ('ISimpleAssignmentOperation or ICompoundAssignmentOperation or ICoalesceAssignmentOperation => IsOwn(', 'ISimpleAssignmentOperation or ICompoundAssignmentOperation or ICoalesceAssignmentOperation => %s is not "answer-shared" && IsOwn(' % D),
  ('{ IsPostfix: false } step => IsOwn(', '{ IsPostfix: false } step => %s is not "answer-shared" && IsOwn(' % D),
  ('{ RefKind: RefKind.Ref or RefKind.In or RefKind.RefReadOnlyParameter } parameter\n', '{ RefKind: RefKind.Ref or RefKind.In or RefKind.RefReadOnlyParameter } parameter && %s is not "generic-shared"\n' % D),
  ('ICoalesceOperation choice => ReferenceEquals(', 'ICoalesceOperation choice => %s is not "leaf-coalesce" && ReferenceEquals(' % D),
  ('IIsPatternOperation match => Names(', 'IIsPatternOperation match => %s is not "leaf-pattern" && Names(' % D),
  ('static bool IsWritten(IMethodSymbol? method) => method', 'static bool IsWritten(IMethodSymbol? method) => %s is not "leaf-operator" && method' % D),
  ('? method.ContainingType.ExtensionParameter is {', '? %s is not "block-shared" && method.ContainingType.ExtensionParameter is {' % D),
  ('        Handed(operation.Arguments, instance: null, receiver: null, node', '        %s is "ctor-main" ? construction : Handed(operation.Arguments, instance: null, receiver: null, node' % D),
  ('var isPlaced = !handsBack && given.Count > 0;', 'var isPlaced = %s is not "ctor-placed" && !handsBack && given.Count > 0;' % D),
  ('if (!isPlaced && (holders.Count == 0 && copied.Count == 0 || !passed.Any(', 'if (!isPlaced && (holders.Count == 0 && copied.Count == 0 || %s is "order-main" or "order-write" || !passed.Any(' % D),
  ('argument.Parameter?.RefKind is RefKind.In or RefKind.RefReadOnlyParameter\n', '%s is not "in-early" && argument.Parameter?.RefKind is RefKind.In or RefKind.RefReadOnlyParameter\n' % D),
  ('var handedOver = passed.Where(argument => argument', 'var handedOver = passed.Where(argument => %s is not "ref-main" && argument' % D),
  ('else if (!Hold(argument.Value, argument.Syntax) && argument', 'else if (!Hold(argument.Value, argument.Syntax) && %s is not "ref-placeless" && argument' % D),
  ('private static bool IsByReference(IOperation storage) => storage is', 'private static bool IsByReference(IOperation storage) => %s is not "ref-shared" && storage is' % D),
  ('IsWrittenInPlace(target, context) ? $"Object', '(%s is not "ref-assigned" || Bare(target) is ThisExpressionSyntax) && IsWrittenInPlace(target, context) ? $"Object' % D),
  ('Bare(ExpressionSyntax target)\n    {\n        while (target', 'Bare(ExpressionSyntax target)\n    {\n        while (%s is not "wrapped-missed" && target' % D),
  ('        Bare(target) is ThisExpressionSyntax || IsByReference', '        %s is not "this-destructured" && Bare(target) is ThisExpressionSyntax || IsByReference' % D),
  ('var reachable = variable is null || IsCaptured(variable, context);', 'var reachable = variable is null || %s is not "reach-no-lambda" && IsCaptured(variable, context);' % D),
  ('reachable && RunsCode(part) || IsReadWhole(part)', 'reachable && RunsCode(part) || %s is not "reach-no-read" && IsReadWhole(part)' % D),
  ('IConditionalOperation choice => !ReferenceEquals', 'IConditionalOperation choice => %s is not "ref-choice" && !ReferenceEquals' % D),
  ('OutArgument.Place(left, context, part => JsExprWriter.Write(Ahead(part, values)), holders)', 'OutArgument.Place(left, context, part => JsExprWriter.Write(%s is "place-late" ? part : Ahead(part, values)), holders)' % D)],
}
if __name__ == '__main__':
    for name, pairs in edits.items():
        text = open(T + name).read()
        for old, new in pairs:
            assert text.count(old) == 1, (name, text.count(old), old)
            text = text.replace(old, new)
        if '--check' not in sys.argv: open(T + name, 'w').write(text)
    print('ok')
