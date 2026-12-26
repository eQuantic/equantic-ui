# Plausible wrong versions of the server's half of #1900, one build each, run against the cases of a field's focus.
import subprocess,re,os,sys
os.chdir(os.environ.get('EQ_TREE','/Volumes/Data/edgar/projects/equantic/equantic-ui-field-focus'))
W='src/eQuantic.UI.Web/'
F,L,C,T,M=W+'Focusables.cs',W+'WebLoweringVisitor.Focus.cs',W+'WebLoweringVisitor.Containers.cs',W+'WebLoweringVisitor.Text.cs',W+'WebLoweringVisitor.cs'
cases=[
 ('a Focus around a disabled control is a stop',L,'!(Focusables.Holds(drawn) || Focusables.HoldsDisabled(drawn))','!Focusables.Holds(drawn)'),
 ('a disabled row is no control',F,' || node.Attributes.GetValueOrDefault("aria-disabled") == "true"',''),
 ('no autofocus in the page',L,'if (focus.Autofocus && mayTakeFocus && child is not null) Focusables.AutofocusText(child);',''),
 ('autofocus on a field that may not take it',L,'if (focus.Autofocus && mayTakeFocus && child','if (focus.Autofocus && child'),
 ('autofocus on any first stop',F,' && IsText(field.Tag, written.GetValueOrDefault("type")))',')'),
 ('autofocus on the first field past another stop',F,'if (TakesFocus(element)) return element;','if (TakesFocus(element) && element is RealizedElement { Tag: "input" or "textarea" }) return element;'),
 ('a Focus does not fill what its component fills',L,'            TakeAllItAsksFor(style, child);\n',''),
 ('a filled wrapper grows past its parent',C,'(style.Width, style.MaxWidth, style.MinWidth) = ("100%", cap ?? style.MaxWidth, "0")','(style.Width, style.MaxWidth) = ("100%", cap ?? style.MaxWidth)'),
 ('a field fills',M,'    private (bool Width, bool Height) Fills(VisualNode node) => node switch\n    {\n','    private (bool Width, bool Height) Fills(VisualNode node) => node switch\n    {\n        TextEntry => (false, true),\n'),
 ('a Focus around a field hugs it',L,'            if (IsAFieldsShell(child)) style.Height = "100%";\n',''),
 ('a Focus around a field shrinks under it',L,'if (IsAFieldsShell(child)) style.Height = "100%";','if (IsAFieldsShell(child)) (style.Height, style.MinHeight) = ("100%", "0");'),
 ('a surface\'s input has no mark',T,'            ["data-eq-focus"] = FocusMark,\n        };\n        if (surface.Label','        };\n        if (surface.Label'),
 ('a sheet\'s input has no mark',T,'            ["data-eq-focus"] = FocusMark,\n        };\n        if (sheet.Label','        };\n        if (sheet.Label'),
 ('an editor asks for its first line number','src/eQuantic.UI.Components/CodeEditor.cs','row.Add(new Flexible(new Focus(viewport, autofocus: Autofocus)));\n        viewport = row;','row.Add(new Flexible(viewport));\n        viewport = new Focus(row, autofocus: Autofocus);'),
]
only=sys.argv[1:]
if '--check' in only:
    for name,f,old,new in cases:
        n=open(f).read().count(old)
        if n!=1: print('NOT FOUND',name,n)
    print('checked',len(cases)); sys.exit()
P='tests/eQuantic.UI.Web.Tests'
flt='|'.join('FullyQualifiedName~'+x for x in ['Focus','Parity','WrapperLayout','Surface','TextInput','TextField','TabStop'])
B=['dotnet','build',P,'-v','q','-nologo','-p:RunAnalyzers=false']
for name,f,old,new in cases:
    if only and not any(x in name for x in only): continue
    src=open(f).read(); assert src.count(old)==1,name
    open(f,'w').write(src.replace(old,new))
    try:
        b=subprocess.run(B,capture_output=True,text=True)
        if b.returncode: print('NO BUILD ',name,'|',' '.join(re.findall(r'error [^\[]+',b.stdout)[:2]),flush=True); continue
        r=subprocess.run(['dotnet','test',P,'--no-build','--filter',flt],capture_output=True,text=True,timeout=600)
        fails=sorted(set(re.findall(r'^\s+Failed (?:\w+\.)*(\w+\.\w+)',r.stdout,re.M)))
        print('CAUGHT ' if fails else 'MISSED ',name,'|',len(fails),' ; '.join(x[:110] for x in fails[:3]),flush=True)
    finally: open(f,'w').write(src)
