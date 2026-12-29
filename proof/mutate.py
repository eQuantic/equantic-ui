# Plausible wrong versions of #2836, one build each, run against the cases that hold it.
import subprocess,re,os,sys
os.chdir(os.environ.get('EQ_TREE','/Volumes/Data/edgar/projects/equantic/equantic-ui-field-lines'))
T,F,H='src/eQuantic.UI.Components/TextInput.cs','src/eQuantic.UI.Components/FormInput.cs','src/eQuantic.UI.Web/Dom/HtmlRenderer.cs'
M,P='src/eQuantic.UI.Primitives/Focus/FocusManager.cs','src/eQuantic.UI.Native.Components/PhotonHost.Focus.cs'
W,N,S='tests/eQuantic.UI.Web.Tests','tests/eQuantic.UI.Native.Engine.Tests','tests/eQuantic.UI.Server.Tests'
cases=[
 ('the entry keeps one line',T,'            lines: Lines);','            lines: 1);'),
 ('the form does not hand the lines down',F,'            lines: Lines)','            lines: 1)'),
 ('the box keeps the height of one line',T,'Height = several ? SizeValue.Hug : height,','Height = height,'),
 ('no padding above the first line',T,'EdgeInsets.Symmetric(0, (cell - line) / 2)','EdgeInsets.Symmetric(0, 0)'),
 ('the padding forgets the thicker border',T,'height - 2 * borderWidth, line +','height - 2, line +'),
 ('the line ignores the type scale',T,'.ScaledLineHeight(context.TypeScale)','.LineHeight'),
 ('what stands beside is centred in the box',T,'Cross = CrossAlign.Start }','Cross = CrossAlign.Center }'),
 ('what stands beside is at the top',T,'var beside = new Row { Height = cell, Cross = CrossAlign.Center };','var beside = new Row { Cross = CrossAlign.Start };'),
 ('the trailing node has no cell',T,'row.Add(Beside(trailing, several, cell));','row.Add(trailing);'),
 ('the leading node has no cell',T,'}, leading), several, cell));','}, leading), false, cell));'),
 ('no least height',T,'MinHeight = several ? height : 0,','MinHeight = 0,'),
 ('a new configuration keeps the old lines',T,'        Lines = fresh.Lines;\n',''),
 ('no lines are taken',T,'if (lines < 1) throw new','if (lines < 0) throw new'),
 ('several hidden lines are taken',T,'if (lines > 1 && obscure)','if (lines > 99 && obscure)'),
 ('the first line break is dropped',H,"sb[content] is '\\n' or '\\r' && Drops","sb[content] is '\\0' && Drops"),
 ('a break is added to every element',H,' && DropsAFirstLineBreak.Contains(node.Tag)',''),
 ('a tall line keeps no room for the thicker border',T,'line + 2 * (MathF.Max(restBorder, focusBorder) - borderWidth)','line'),
 ('a button may take the place of a field',M,'!_stops[at].TakesText || !InModal(at)','!InModal(at)'),
 ('a field behind a layer takes it',M,'.TakesText || !InModal(at) || !Requestable(at)','.TakesText || !Requestable(at)'),
 ('a refused field takes it',M,'|| !InModal(at) || !Requestable(at)) return null;','|| !InModal(at)) return null;'),
 ('any field of the node takes it',M,'            if (only >= 0) return -1;\n',''),
 ('the field left need not be alone',M,'.TakesText && OnlyStopOf(_primaryNode) >= 0;','.TakesText;'),
 ('the report that nothing has it is taken',M,'        if (position == null && _replaced is { } moved) position = moved.To;\n',''),
 ('it wins over what was asked',M,'return move ?? replaced;','return replaced ?? move;'),
 ('it is owed again',M,'        _replaced = null;\n',''),
 ('the caret goes to the end',P,'if (move.Replaces is not null && _textAt is not null) (Caret, _anchor) = _leftCaret;',''),
]
only=sys.argv[1:]
if '--check' in only:
    for name,f,old,new in cases:
        n=open(f).read().count(old)
        if n!=1: print('NOT FOUND',name,n)
    print('checked',len(cases)); sys.exit()
def run(p,flt):
    b=subprocess.run(['dotnet','build',p,'-v','q','-nologo','-p:RunAnalyzers=false','-p:TreatWarningsAsErrors=false'],capture_output=True,text=True)
    if b.returncode: return None,' '.join(re.findall(r'error [^\[]+',b.stdout)[:2])
    r=subprocess.run(['dotnet','test',p,'--no-build','--filter',flt],capture_output=True,text=True,timeout=600)
    return sorted(set(re.findall(r'^\s+Failed (?:\w+\.)*(\w+\.\w+)',r.stdout,re.M))),''
for name,f,old,new in cases:
    if only and not any(x in name for x in only): continue
    src=open(f).read(); assert src.count(old)==1,name
    open(f,'w').write(src.replace(old,new))
    try:
        fails=[]
        for p,flt in ([(S,'FullyQualifiedName~HtmlRenderer')] if f==H else [(W,'FullyQualifiedName~FocusManagerTests'),(N,'FullyQualifiedName~FieldLinesHostTests')] if f in (M,P) else [(N,'FullyQualifiedName~FieldLinesHostTests'),(W,'FullyQualifiedName~TextInputRealizerTests')]):
            got,why=run(p,flt)
            if got is None: print('NO BUILD ',name,'|',why,flush=True); break
            fails+=got
        else: print('CAUGHT ' if fails else 'MISSED ',name,'|',len(fails),' ; '.join(x[:110] for x in fails[:3]),flush=True)
    finally: open(f,'w').write(src)
