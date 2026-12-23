import sys
v, *files = sys.argv[2:] if False else [sys.argv[2], sys.argv[1]]
def edit(p, pairs):
    s = open(p).read()
    for a, b in pairs:
        assert s.count(a) >= 1, (v, p, a); s = s.replace(a, b)
    open(p, "w").write(s)
W, D = "src/eQuantic.UI.Sdk/Sdk/Sdk.targets", "src/eQuantic.UI.Design/DesignSession.cs"
N = files[0]
if v == "no-filewrites":
    for p in (N, W): edit(p, [("            <FileWrites Include=\"$(EqVectorsFile)\" Condition=\"Exists('$(EqVectorsFile)')\" />\n", ""), ("            <FileWrites Include=\"$(EqFontsFile)\" Condition=\"Exists('$(EqFontsFile)')\" />\n", "")])
elif v == "no-version":
    for p in (N, W): edit(p, [(";sdk=$(_EqSdkVersion)", "")])
elif v == "text-compare":
    edit(N, [("'$([MSBuild]::NormalizeDirectory('$(MSBuildProjectDirectory)', '$(CompilerGeneratedFilesOutputPath)'))' == '$([MSBuild]::NormalizeDirectory('$(MSBuildProjectDirectory)', '$(IntermediateOutputPath)generated'))'", "'$(CompilerGeneratedFilesOutputPath)' == '$(IntermediateOutputPath)/generated'")])
elif v == "one-folder":
    edit(D, [("return _access.Allows(own) ? files.Concat(ProjectCompilationHelper.GetCompilerGeneratedFiles(projectDir, own)) : files;", "return files;")])
elif v == "only-own":
    edit(D, [("return _access.Allows(own) ? files.Concat(ProjectCompilationHelper.GetCompilerGeneratedFiles(projectDir, own)) : files;", "return _access.Allows(own) && Directory.Exists(own) ? ProjectCompilationHelper.GetCompilerGeneratedFiles(projectDir, own) : files;")])
elif v == "unasked":
    edit(D, [("return _access.Allows(own) ? files.Concat(ProjectCompilationHelper.GetCompilerGeneratedFiles(projectDir, own)) : files;", "return files.Concat(ProjectCompilationHelper.GetCompilerGeneratedFiles(projectDir, own));")])
else: assert v == "fix", v
