"""Applies one wrong change by name to the working tree. Each must be refused by the browser spec."""
import subprocess, sys
CS='src/eQuantic.UI.Web/WebLoweringVisitor.Containers.cs'; L='src/eQuantic.UI.Runtime/src/shared/lowering/'
M={
 'visibility-both-ways': [(CS,'return open ? list : $"{list}, visibility {timing}";','return $"{list}, visibility {timing}";'),
                          (L+'styles.ts','return open ? list : `${list}, visibility ${timing}`;','return `${list}, visibility ${timing}`;')],
 'closed-panel-not-inert': [(CS,'panel.RawAttributes = new Dictionary<string, string> { ["inert"] = "" };',''),
                            (L+'containers.ts',"if (closed) panel.attributes['inert'] = '';",'')],
 'trees-share-a-scope': [('src/eQuantic.UI.Web/LoweringPath.cs','var root = steps[0] == Root ? "" : steps[0];','var root = "";'),
                         (L+'walk.ts',"(root === FIRST_TREE ? '' : root) + steps","(root === FIRST_TREE ? '' : '') + steps")],
 'no-backstop': [('src/eQuantic.UI.Runtime/src/dom/next-frame.ts','  inAFrameOrAfter(BACKSTOP_MS, run);\n','  void BACKSTOP_MS;\n  requestAnimationFrame(run);\n')],
}
if sys.argv[1]=='names': print(' '.join(M)); sys.exit()
for p,a,b in M[sys.argv[1]]:
    s=open(p).read(); assert s.count(a)==1,(p,a,s.count(a)); open(p,'w').write(s.replace(a,b))
