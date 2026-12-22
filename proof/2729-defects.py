import sys
from pathlib import Path
C=Path(sys.argv[1])/'src/eQuantic.UI.Compiler'
def edit(f,*subs):
    p=C/f; t=p.read_text()
    for a,b in subs:
        assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    p.write_text(t)
D='System.Environment.GetEnvironmentVariable("EQ_DEFECT")'
edit('Services/SemanticModelProvider.cs',
 ("        Held(path) is { Tree: var held } && held.FilePath == path && held.GetText().ToString() == source\n",
  f'''        {D} != "main" && Held(path) is {{ Tree: var held }} && ({D} == "any-spelling" || held.FilePath == path) && ({D} == "any-text" || held.GetText().ToString() == source)\n'''),
 ('''    {
        _projectCompilation = projectCompilation;
        _referencedTrees = null;
        _appTrees = null;
''',f'''    {{
        _projectCompilation = projectCompilation;
        _referencedTrees = null;
        if ({D} != "kept-trees") _appTrees = null;
'''),
 ('        if (held is { } own && ReferenceEquals(own.Tree, tree)) return own.Compilation;\n',
  f'        if ({D} == "the-apps-alone" ? held is {{ }} mine && ReferenceEquals(mine.Tree, tree) && ReferenceEquals(mine.Compilation, _projectCompilation) : held is {{ }} its && ReferenceEquals(its.Tree, tree)) return held!.Value.Compilation;\n'),
 ('        if (held is { } other) return other.Compilation.ReplaceSyntaxTree(other.Tree, tree);\n',
  f'        if (held is {{ }} other && {D} != "added-beside") return other.Compilation.ReplaceSyntaxTree(other.Tree, tree);\n'))
edit('Services/SemanticModelProvider.cs',('        _walked = files;\n',f'        _walked = {D} == "walked-apart" ? [] : files;\n'),
 ('                if (!string.IsNullOrEmpty(tree.FilePath)) _appTrees.TryAdd(FullPath(tree.FilePath), tree);\n        }\n        return', '                if (!string.IsNullOrEmpty(tree.FilePath)) _appTrees.TryAdd(FullPath(tree.FilePath), tree);\n        }\n        return'))
edit('Services/AppBuild.cs',('        return allSourceFiles.ConvertAll(Path.GetFullPath);\n',
  f'        return {D} == "as-handed" ? allSourceFiles : allSourceFiles.ConvertAll(Path.GetFullPath);\n'))
edit('CodeGen/Recursion.cs',('            SourceReads.Note(calls.Read);\n',f'            if ({D} != "graph-unnoted") SourceReads.Note(calls.Read);\n'))
edit('CodeGen/ExplicitImplementations.cs',('        SourceReads.Note(settled.Read);\n',f'        if ({D} != "settled-unnoted") SourceReads.Note(settled.Read);\n'))
edit('CodeGen/Strategies/ValueCopies.cs',('        SourceReads.Note(answer.Read);\n',f'        if ({D} != "mutating-unnoted") SourceReads.Note(answer.Read);\n'))
edit('Services/SemanticModelProvider.cs',
 ('            && PublicTypes(library.GlobalNamespace).All(type =>\n                compilation.Assembly.GetTypeByMetadataName(NamedSourceTypes.ClrName(type)) is not null)\n                ? reference.WithAliases(["the_assembly_of_this_source"])\n                : reference));\n',
  f'            && {D} != "in-sight" && ({D} == "by-one-type" ? AnyType(library.GlobalNamespace, compilation) : PublicTypes(library.GlobalNamespace).All(type =>\n                compilation.Assembly.GetTypeByMetadataName(NamedSourceTypes.ClrName(type)) is not null))\n                ? {D} == "dropped" ? null! : reference.WithAliases(["the_assembly_of_this_source"])\n                : reference).Where(reference => reference is not null));\n'
  '    private static bool AnyType(INamespaceSymbol space, Compilation compilation) => space.GetTypeMembers().Any(type => compilation.Assembly.GetTypeByMetadataName(NamedSourceTypes.ClrName(type)) is not null) || space.GetNamespaceMembers().Any(inner => AnyType(inner, compilation));\n'))
