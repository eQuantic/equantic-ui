import sys
p, v = sys.argv[1:]; s = open(p).read()
def one(a, b):
    global s
    assert s.count(a) == 1, (v, s.count(a)); s = s.replace(a, b)
if v == "among-the-bindings":  # what the compiler writes stays in .NET for Android's folder
    i = s.index("        <CompilerGeneratedFilesOutputPath Condition"); j = s.index("\n", i) + 1; s = s[:i] + s[j:]
elif v == "no-surface":  # the property the generator reads says no
    one("<_EqGeneratedDir>$(IntermediateOutputPath)generated/</_EqGeneratedDir>", "<_EqGeneratedDir>$(IntermediateOutputPath)generated/</_EqGeneratedDir>\n        <EqGenerateFactorySurface>false</EqGenerateFactorySurface>")
else: assert v == "fix"
open(p, "w").write(s)
