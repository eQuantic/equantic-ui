# Plausible wrong versions of #1762, one build each, run against the cases that hold it.
import subprocess,re,os,sys
os.chdir(os.environ.get('EQ_TREE','/Volumes/Data/edgar/projects/equantic/equantic-ui-autofill'))
E,T,F='src/eQuantic.UI.Primitives/Nodes/TextEntry.cs','src/eQuantic.UI.Components/TextInput.cs','src/eQuantic.UI.Components/FormInput.cs'
V='src/eQuantic.UI.Web/WebLoweringVisitor.Text.cs'
C='src/eQuantic.UI.Native.Components/'
S,H,K,N='%sAutofillSession.cs'%C,'%sPhotonHost.Autofill.cs'%C,'%sTextInputSession.cs'%C,'%sNativeAutofill.cs'%C
X,P='%sEmitVisitor.Text.cs'%C,'%sPhotonHost.cs'%C
L='tests/eQuantic.UI.Native.Engine.Tests/CatalogLook/LookCensus.cs'
WEB,ENG='tests/eQuantic.UI.Web.Tests','tests/eQuantic.UI.Native.Engine.Tests'
cases=[
 ('the kind wins over what is named',E,'Autofill = autofill ?? ImpliedBy(kind, obscure, lines);','Autofill = ImpliedBy(kind, obscure, lines) ?? autofill;'),
 ('a hidden field is implied its kind',E,'=> obscure || lines > 1 ? null','=> lines > 1 ? null'),
 ('several lines are implied their kind',E,'=> obscure || lines > 1 ? null','=> obscure ? null'),
 ('the input keeps it to itself',T,'            autofill: Autofill);','            autofill: null);'),
 ('a new configuration keeps the old one',T,'        Autofill = fresh.Autofill;\n',''),
 ('the form keeps it to itself',F,'            autofill: Autofill)','            autofill: null)'),
 ('the browser is told of no textarea',V,'if (entry.Autofill is { } autofill)','if (!multiline && entry.Autofill is { } autofill)'),
 ('the browser is told of no password',V,'if (entry.Autofill is { } autofill)','if (!entry.Obscure && entry.Autofill is { } autofill)'),
 ('none says nothing',V,'if (entry.Autofill is { } autofill)','if (entry.Autofill is { } autofill and not Autofill.None)'),
 ('a city is a region',V,'Autofill.City => "address-level2"','Autofill.City => "address-level1"'),
 ('the keyboard does not start over',K,' && kind == Kind && autofill == Autofill;',' && kind == Kind;'),
 ('the keyboard is told nothing',K,'field?.Autofill ?? Autofill.None','Autofill.None'),
 ('only the edited field is told of',H,'            if (Asks(stop) is { } field) fields.Add(field);','            if (Asks(stop) is { Editing: true } field) fields.Add(field);'),
 ('a field that refuses is told of',H,'Autofill: { } autofill and not Autofill.None','Autofill: { } autofill'),
 ('a hidden field is told of as plain',H,', entry.Obscure, _textAt',', false, _textAt'),
 ('a field with no name says none',H,'entry.Label is { Length: > 0 } name ? name : entry.Placeholder','entry.Label'),
 ('a field that asked for nothing is filled',H,' stop || Asks(stop) is null) return false;',' stop) return false;'),
 ('a read-only field says it was filled',H,'{ Entry: { OnChanged: not null } entry }','{ Entry: { } entry }'),
 ('the edited field is filled behind the caret',H,'        if (_textAt?.Id == id) return UpdateEditingValue(TextEditingValue.Collapsed(text, text.Length));\n',''),
 ('the caret is left before the text',H,'UpdateEditingValue(TextEditingValue.Collapsed(text, text.Length))','UpdateEditingValue(TextEditingValue.Collapsed(text, 0))'),
 ('a line break is written in a line',H,'        if (entry.Lines <= 1) text = Flattened(TextEditingValue.Collapsed(text, text.Length)).Text;\n',''),
 ('the handler is not run',H,'        entry.OnChanged(text);\n',''),
 ('what is entered is said every frame',S,'            _entered = editing;\n',''),
 ('a field left is not said',S,'            left = _entered?.Id;\n',''),
 ('a field that asks anew is not entered again',S,' || editing?.Autofill != _entered?.Autofill',''),
 ('a change is said every frame',S,'            _told[asking.Id] = asking.Text;\n',''),
 ('a form is finished every frame',S,'        if (!stands) _told.Clear();\n',''),
 ('a form nobody heard of is finished',S,'        if (_told.Count == 0) return new AutofillChange(left, entered, [], false);\n',''),
 ('the fields told of before stay told of',S,'        _told.Clear();\n        foreach','        foreach'),
 ('a disabled form is over',H,'            if (frame.DisabledFields[i] == id) return true;\n','            if (frame.DisabledFields[i] == id) return false;\n'),
 ('no disabled field is kept',C+'InputSink.cs','        regions.DisabledFields.Add(field.Id);\n',''),
 ('a covered form is over',S,'_told.Keys.Any(_host.Draws)','fields.Any(f => _told.ContainsKey(f.Id))'),
 ('a covered field is told of',H,' && Reachable(stop)',''),
 ('nothing is reached under a dialog',H,'chain[i].Node, _modalLayers[^1].Scope)) return true;','chain[i].Node, _modalLayers[^1].Scope)) return false;'),
 ('a field that moved is not entered again',S,'if (moved || editing','if (editing'),
 ('a field is entered again at each step',S,' && field.Bounds == _seenAt;',';'),
 ('a field at rest is never said to have moved',S,'at != known.Bounds;','at != at;'),
 ('two are asked for in the same words',N,'Autofill.StreetAddressLine1 => ["streetAddress"]','Autofill.StreetAddressLine1 => ["streetAddress", "postalAddress"]'),
 ('one has no hint',N,'Autofill.Url => ["url"]','Autofill.Url => []'),
 ('the measured line has the widest width',X,'editing ? float.PositiveInfinity : node.Bounds.Width, 1, motion.RenderScale','editing ? float.MaxValue : node.Bounds.Width, 1, motion.RenderScale'),
 ('the drawn line has the widest width',X,'editing ? float.PositiveInfinity : node.Bounds.Width, 1, drawn','editing ? float.MaxValue : node.Bounds.Width, 1, drawn'),
 ('the text before the caret has the widest width',X,'motion.TypeScale, float.PositiveInfinity, 1,','motion.TypeScale, float.MaxValue, 1,'),
 ('the composing caret has the widest width',P,'_settings.TypeScale, float.PositiveInfinity, 1, RenderScale','_settings.TypeScale, float.MaxValue, 1, RenderScale'),
 ('a field at rest has no width',X,'editing ? float.PositiveInfinity : node.Bounds.Width, 1, motion.RenderScale','float.PositiveInfinity, 1, motion.RenderScale'),
 ('the census trusts what it drew before',L,'if (again == before || Fingerprint(form, cell, moved, out _) != again) return true;','return true;'),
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
# EQ_SHARD=k/n runs every n-th mistake, so four runners share them
k,n=map(int,os.environ.get('EQ_SHARD','0/1').split('/')); cases=cases[k::n]
for name,f,old,new in cases:
    if only and not any(x in name for x in only): continue
    src=open(f).read(); assert src.count(old)==1,name
    open(f,'w').write(src.replace(old,new))
    try:
        fails=[]
        web=(WEB,'FullyQualifiedName~TextEntryKindRealizerTests|FullyQualifiedName~TextFieldKnobsTests')
        eng=(ENG,'FullyQualifiedName~AutofillSessionTests|FullyQualifiedName~ALineBeingEditedHasNoWidthTests|FullyQualifiedName~PhoneKeyboardTests|FullyQualifiedName~ADayThatTurns')
        for p,flt in ([web] if f in (T,F,V) else [web,eng] if f==E else [eng]):
            got,why=run(p,flt)
            if got is None: print('NO BUILD ',name,'|',why,flush=True); break
            fails+=got
        else: print('CAUGHT ' if fails else 'MISSED ',name,'|',len(fails),' ; '.join(x[:110] for x in fails[:3]),flush=True)
    finally: open(f,'w').write(src)
