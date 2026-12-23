import sys
p,v=sys.argv[1:]; s=open(p,encoding='utf-8').read()
a,b={"equal":("'$(_EqCompilerWritesAmongTheBindings)' == 'true'","'$(_EqCompilerDir)' == '$(_EqBindingsDir)'"),
     "prefix":("StartsWith($(_EqBindingsDir),","StartsWith($(_EqBindingsDir.TrimEnd('/')),")}[v]
assert s.count(a)==1,(v,s.count(a)); open(p,'w',encoding='utf-8').write(s.replace(a,b))
