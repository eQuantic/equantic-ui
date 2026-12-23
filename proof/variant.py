import sys
p, variant = sys.argv[1:]
t = open(p, encoding='utf-8').read()
own = '''        <_EqGeneratedDir Condition="'$(_EqPlatform)' == 'android'">$(IntermediateOutputPath)equantic/generated/</_EqGeneratedDir>\n'''
compiler = [l for l in t.splitlines(True) if l.lstrip().startswith('<CompilerGeneratedFilesOutputPath Condition="\'$(_EqPlatform)\' == \'android\'')]
assert t.count(own) == 1 and len(compiler) == 1
def drop(text, what): assert text.count(what) == 1; return text.replace(what, '')
if variant in ('main', 'skip-cleaning'):
    t = drop(drop(t, own), compiler[0])
if variant == 'skip-cleaning':
    t = t.replace('    <Import Project="Sdk.targets" Sdk="Microsoft.NET.Sdk" />\n', '    <Import Project="Sdk.targets" Sdk="Microsoft.NET.Sdk" />\n    <Target Name="_ClearGeneratedManagedBindings" />\n')
if variant == 'accessors-only':
    t = drop(t, compiler[0])
    for f in ('eQuantic.UI.Vectors/Vectors.g.cs', 'eQuantic.UI.Fonts/Fonts.g.cs'):
        assert t.count('$(_EqGeneratedDir)' + f) == 1; t = t.replace('$(_EqGeneratedDir)' + f, '$(IntermediateOutputPath)generated/' + f)
if variant == 'compiler-left':
    t = drop(t, compiler[0])
if variant == 'leftovers-stay':
    a = t.index('    <Target Name="_EqLeaveNothingAmongTheBindings"'); t = t[:a] + t[t.index('</Target>', a) + len('</Target>\n'):]
if variant == 'wipe':
    t = t.replace('generated/eQuantic.UI.*/**/*.cs', 'generated/**/*.cs'); assert 'generated/**/*.cs' in t
open(p, 'w', encoding='utf-8').write(t)
