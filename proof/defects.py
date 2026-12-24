import sys
from pathlib import Path
C=Path(sys.argv[1])/'src/eQuantic.UI.Compiler'
def edit(f,*subs):
    p=C/f; t=p.read_text(encoding='utf-8')
    for a,b in subs:
        assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    p.write_text(t,encoding='utf-8')
D='System.Environment.GetEnvironmentVariable("EQ_DEFECT")'
edit('Services/AppBuild.cs',
 ('        dependencyResolver.ScanSourceDirectories([_primarySourceDir], _appSources);\n',
  f'        dependencyResolver.ScanSourceDirectories({D} == "library-scanned" && _options.LibraryStringsDirectory is {{ }} libraryToo ? [_primarySourceDir, libraryToo] : [_primarySourceDir], _appSources);\n'),
 ('            if (libraryStrings.Count == 0 && _options.LibraryStringsDirectory is { Length: > 0 } empty)\n',
  f'            if ({D} == "not-handed") libraryStrings = new Dictionary<string, string>();\n            else if ({D} != "quiet-empty" && libraryStrings.Count == 0 && _options.LibraryStringsDirectory is {{ Length: > 0 }} empty)\n'))
edit('Services/StringCatalogs.cs',
 ('        if (uses.Count == 0 && libraryStrings.Count == 0)\n', f'        if (uses.Count == 0 && (libraryStrings.Count == 0 || {D} == "apps-text-alone"))\n'),
 ('            foreach (var (culture, path) in ResxFiles.VariantsOf(neutralPath))\n            {\n',
  f'            foreach (var (culture, path) in ResxFiles.VariantsOf(neutralPath))\n            {{\n                if ({D} == "neutral-alone" && culture.Length > 0) continue;\n                if ({D} == "apps-cultures-alone" && culture.Length > 0 && !uses.Any(use => ResxFiles.VariantsFor(use.DesignerPath).Any(own => own.Culture == culture))) continue;\n'),
 ('        ResxFiles.FoldFallbackChains(neutral, cultures);\n', f'        if ({D} != "unfolded") ResxFiles.FoldFallbackChains(neutral, cultures);\n'),
 ('                whole = libraryStrings.Keys.Order(StringComparer.Ordinal),\n', f'                whole = {D} == "unnamed" ? Array.Empty<string>().Order() : libraryStrings.Keys.Order(StringComparer.Ordinal),\n'))
edit('Services/ResxFiles.cs',
 ('(dot < 0 || !files.ContainsKey(file.Key[..dot])))', f'(dot < 0 || {D} != "dot-is-a-culture" && ({D} == "every-file" || !files.ContainsKey(file.Key[..dot]))))'))
