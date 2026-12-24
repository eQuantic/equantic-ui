# The factories' tests with the generator as it is, and with each wrong version of its last correction.
. "$GITHUB_WORKSPACE/proof/common.sh"
python3 - <<'PY' || exit 1
from pathlib import Path
D='System.Environment.GetEnvironmentVariable("EQ_DEFECT")'
def edit(f,*subs):
    p=Path('src/Shared')/f; t=p.read_text(encoding='utf-8')
    for a,b in subs:
        assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    p.write_text(t,encoding='utf-8')
edit('AppFactorySurfaceGenerator.cs',
 ('Default: p.IsParams ? (p.Type.IsRefLikeType ? "default" : "null") : DefaultLiteral(p),',f'Default: {D} == "plain-array" ? DefaultLiteral(p) : p.IsParams ? (p.Type.IsRefLikeType && {D} != "null-span" ? "default" : "null") : DefaultLiteral(p),'),
 ('Argument: p.IsParams && !p.Type.IsRefLikeType ?',f'Argument: p.IsParams && !p.Type.IsRefLikeType && {D} is not ("plain-array" or "null-handed") ?'),
 ('return member is not null ? $"{name}.{Written(member.Name)}" : $"({name})({value})";',f'return member is not null ? $"{{name}}.{{Written(member.Name)}}" : {D} == "flags-default" ? "default" : $"({{name}})({{value}})";'),
 ('SpecialType: SpecialType.System_Nullable_T } nullable\n',f'SpecialType: SpecialType.System_Nullable_T }} nullable && {D} != "nullable-value"\n'),
 ('string text => SymbolDisplay.FormatLiteral(text, quote: true),',f'string text => {D} == "text-as-is" ? "\\"" + text.Replace("\\\\", "\\\\\\\\").Replace("\\"", "\\\\\\"") + "\\"" : SymbolDisplay.FormatLiteral(text, quote: true),'),
 ('float f => Special(f, "float") ??',f'float f => ({D} == "infinity-as-text" ? null : Special(f, "float")) ??'))
edit('AppFactorySurfaceGenerator.cs',
 ('source.AppendLine("#pragma warning disable");',f'if ({D} != "warnings-on") source.AppendLine("#pragma warning disable");'),
 ('            MarksOf(symbol, chosen));',f'            {D} == "marks-left-out" ? "" : MarksOf(symbol, chosen));'),
 ('for (var at = symbol; at is not null; at = at.ContainingType) told.Add(at);',f'for (var at = {D} == "constructors-mark-alone" ? null : symbol; at is not null; at = {D} == "outer-mark-missed" ? null : at.ContainingType) told.Add(at);'))
edit('FactorySurface.cs',
 ('is not { } chosen || elected > 1) return true;',f'is not {{ }} chosen || elected > 1 && {D} != "two-elected-leave") return true;'),
 ('if (chosen.Parameters.Any(p => p.RefKind',f'if ({D} != "a-ref-is-called" && chosen.Parameters.Any(p => p.RefKind'),
 ('p.RefKind is RefKind.Ref or RefKind.Out\n',f'({D} == "in-is-refused" ? p.RefKind != RefKind.None : p.RefKind is RefKind.Ref or RefKind.Out)\n'))
edit('../eQuantic.UI.Compiler/CodeGen/Strategies/DefaultValue.cs',
 ('if (type is INamedTypeSymbol { OriginalDefinition.MetadataName: "Span`1"',f'if ({D} != "span-undefined" && type is INamedTypeSymbol {{ OriginalDefinition.MetadataName: "Span`1"'),
 ('element.SpecialType == SpecialType.System_Char ?',f'{D} != "letters-as-array" && element.SpecialType == SpecialType.System_Char ?'))
PY
built Web Conformance
V="none plain-array null-span null-handed flags-default nullable-value text-as-is infinity-as-text two-elected-leave warnings-on marks-left-out constructors-mark-alone outer-mark-missed a-ref-is-called in-is-refused"
for v in $V; do one $v Web 'FullyQualifiedName~AppFactorySurface'; done
for v in $V; do said $v Web 4; done
for v in none span-undefined letters-as-array; do one $v Conformance 'FullyQualifiedName~ComponentConstructor'; said $v Conformance 4; done
