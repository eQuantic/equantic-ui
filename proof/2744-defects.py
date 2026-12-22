# The wrong versions of #2744 that live in C#, each behind EQ_DEFECT, written into the tree it is given.
import sys
D='System.Environment.GetEnvironmentVariable("EQ_DEFECT")'
def edit(path,pairs):
    p=sys.argv[1]+'/'+path; s=open(p,encoding='utf-8').read()
    for a,b in pairs:
        assert s.count(a)==1,(path,s.count(a),a[:80]); s=s.replace(a,b)
    open(p,'w',encoding='utf-8').write(s)
edit('src/Shared/AppFactorySurfaceGenerator.cs',[
 ('                if (pair.Right) Emit(',f'                if (pair.Right || {D} is "switch-unread") Emit('),
 ('''    private static string NamespaceOf(string? assemblyName) =>
''',f'''    private static string NamespaceOf(string? assemblyName) => {D} is "no-namespace" ? "" : {D} is "name-as-is" ? assemblyName ?? "" :
'''),
])
edit('src/eQuantic.UI.Design/DesignSession.cs',[
 ('''    private static Compilation WithoutInterceptors(Compilation compilation) =>
''',f'''    private static Compilation WithoutInterceptors(Compilation compilation) => {D} is "interceptors-kept" ? compilation :
'''),
 ('.WithAllowUnsafe(true).WithWarningLevel(0)',f'.WithAllowUnsafe({D} is not "unsafe-refused").WithWarningLevel({D} is "warnings-stop" ? 4 : 0)'),
])
print('ok')
