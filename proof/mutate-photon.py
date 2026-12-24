# Plausible wrong versions of #1900's Photon half, one build each, run against the focus, field and surface cases.
import subprocess,re,os,sys
W=os.environ.get('EQ_TREE','/Volumes/Data/edgar/projects/equantic/equantic-ui-field-focus'); os.chdir(W)
N='src/eQuantic.UI.Native.Components/'
G,H,V,S,T=N+'PhotonHost.Focus.cs',N+'PhotonHost.cs',N+'EmitVisitor.Focus.cs',N+'InputSink.cs',N+'EmitVisitor.Text.cs'
cases=[
 ('a Focus around a disabled control is a stop',V,"s.Input.DisabledCount != disabled || ",""),
 ('nothing takes text',G,"TakesText: stop.Entry is not null || stop.Code is not null || stop.Sheet is not null","TakesText: false"),
 ('only a field takes text',G,"TakesText: stop.Entry is not null || stop.Code is not null || stop.Sheet is not null","TakesText: stop.Entry is not null"),
 ('a walk stops at a composite\'s field',G,"SkipTraversal: apart","SkipTraversal: false"),
 ('a composite\'s field is unknown',S,"        regions.Apart.Add(new ApartStop(","        if (regions.Apart.Count < 0) regions.Apart.Add(new ApartStop("),
 ('the window never suspends',G,"            else _focus.Suspend();\n",""),
 ('the window never gives it back',G,"            if (value) _focus.Resume();\n            else _focus.Suspend();","            if (!value) _focus.Suspend();"),
 ('a phone loses it with a shade over the app',G,"state => HasKeyboard = state == AppLifecycleState.Resumed","state => HasKeyboard = state != AppLifecycleState.Detached"),
 ('a surface reached takes no key',H,"if (key is not (\"Tab\" or \"Escape\" or \"Enter\") && ReachedSurface() is { } reached","if (key == \"\" && ReachedSurface() is { } reached"),
 ('a surface reached takes no text',H,"if (ReachedSurface() is { } reached && !Chorded)","if (ReachedSurface() is { } reached && text == \"\")"),
 ('a chord types into a surface reached',H,"if (ReachedSurface() is { } reached && !Chorded)","if (ReachedSurface() is { } reached)"),
 ('a surface reached keeps Tab',H,"if (key is not (\"Tab\" or \"Escape\" or \"Enter\")","if (key is not (\"Escape\" or \"Enter\")"),
 ('a request reaches a surface and enters nothing',H,"if (enters && Enter(stop)) return true;",""),
 ('Tab enters a surface',H,"if (enters && Enter(stop)) return true;","if (Enter(stop)) return true;"),
 ('an opener that was entered is only reached',G,"opener?.Entered ?? (move.Enters || !move.Reveals)","move.Enters || !move.Reveals"),
 ('a field entered is told at the end of the frame',H,"        _anchor = caret is null ? (entry.SelectOnFocus && _caret > 0 ? 0 : null) : _caret;\n        NeedsRender = true;\n        ReportFocus();","        _anchor = caret is null ? (entry.SelectOnFocus && _caret > 0 ? 0 : null) : _caret;\n        NeedsRender = true;"),
 ('a surface is no node\'s',T,"UnderSurface(s, surface.Model.FocusNode, surface.OnChanged)","s.Input"),
 ('the caret blinks in a window behind',H,"public bool CaretVisible => _hasKeyboard && (","public bool CaretVisible => ("),
]
only=sys.argv[1:]
if '--check' in only:
    for name,f,old,new in cases:
        if open(f).read().count(old)!=1: print('NOT FOUND',name,open(f).read().count(old))
    print('checked',len(cases)); sys.exit()
F="--disable-build-servers -p:UseSharedCompilation=false -v q -nologo -p:RunAnalyzers=false".split()
P='tests/eQuantic.UI.Native.Engine.Tests'
flt="FullyQualifiedName~Focus|FullyQualifiedName~Keyboard|FullyQualifiedName~Sheet|FullyQualifiedName~CodeSurface|FullyQualifiedName~CodeEditor|FullyQualifiedName~Modal|FullyQualifiedName~TextInput|FullyQualifiedName~Tree|FullyQualifiedName~Caret"
for name,f,old,new in cases:
    if only and not any(x in name for x in only): continue
    src=open(f).read()
    if src.count(old)!=1: print('NOT FOUND',name,src.count(old),flush=True); continue
    open(f,'w').write(src.replace(old,new))
    try:
        b=subprocess.run(['dotnet','build',P,'-c','Debug',*F],capture_output=True,text=True)
        if b.returncode: print('NO BUILD ',name,'|',' '.join(re.findall(r'error [^\[]+',b.stdout)[:2]),flush=True); continue
        try: r=subprocess.run(['dotnet','test',P,'-c','Debug','--no-build','--filter',flt],capture_output=True,text=True,timeout=400)
        except subprocess.TimeoutExpired: print('TIMED OUT',name,flush=True); continue
        fails=sorted(set(re.findall(r'^\s+Failed (?:\w+\.)*(\w+\.\w+)',r.stdout,re.M)))
        print('CAUGHT ' if fails else 'MISSED ',name,'|',len(fails),' ; '.join(x[:110] for x in fails[:3]),flush=True)
    finally: open(f,'w').write(src)
b=subprocess.run(['dotnet','build',P,'-c','Debug',*F],capture_output=True,text=True); print('restored build',b.returncode)
