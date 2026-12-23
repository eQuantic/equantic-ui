import sys
v=sys.argv[1]
def sub(p,a,b):
    s=open(p,encoding='utf-8').read(); assert s.count(a)==1,(v,s.count(a)); open(p,'w',encoding='utf-8').write(s.replace(a,b))
F='src/Shared/FactorySurface.cs'
if v=='any-required': sub(F,"\n        && !LeavesARequiredMember(symbol);",";")
elif v=='own-only': sub(F,"at = at.BaseType)\n            if (at.GetMembers().Any(member =>","at = null!)\n            if (at.GetMembers().Any(member =>")
elif v=='properties-only': sub(F," or IFieldSymbol { IsRequired: true }","")
elif v=='mark-ignored': sub(F,"\n                    && !chosen.GetAttributes().Any(a => a.AttributeClass?.Name == \"SetsRequiredMembersAttribute\");",";")
elif v=='no-sign': sub('src/Shared/AppFactorySurfaceGenerator.cs',"Name: Written(p.Name)","Name: p.Name")
else: raise SystemExit(v)
