# Plausible wrong versions of #1900's browser half and of the manager's twin, each run against the specs in a copy of the
# runtime, so the tree the suites read is never touched.
import subprocess,re,os,shutil,sys
W=os.environ.get('EQ_TREE','/Volumes/Data/edgar/projects/equantic/equantic-ui-field-focus')
C=os.environ.get('EQ_COPY','/Volumes/Data/edgar/projects/equantic/.tools/drafts/text-focus/mut')
R=C+'/src/eQuantic.UI.Runtime'
shutil.rmtree(C,ignore_errors=True); os.makedirs(C+'/src')
subprocess.run(['rsync','-a','--exclude','node_modules',W+'/src/eQuantic.UI.Runtime',C+'/src/'],check=True)
os.symlink(W+'/src/eQuantic.UI.Runtime/node_modules',R+'/node_modules')
os.symlink(W+'/tests',C+'/tests')
D='src/dom/focus-manager.ts'; F='src/shared/components/FocusManager.ts'; B='src/shared/lowering/focusables.ts'
H='src/shared/lowering/focus.ts'; T='src/shared/lowering/text-door.ts'; X='src/shared/lowering/text.ts'
cases=[
 ('an autofocus yields to any focused control',F,"if (this.textIsTakenIn(node.enclosingScope) || this.landing(node) < 0) continue;","if (this.focusIsInside(node.enclosingScope) || this.landing(node) < 0) continue;"),
 ('an autofocus yields to nobody',F,"if (this.textIsTakenIn(node.enclosingScope) || this.landing(node) < 0) continue;","if (this.landing(node) < 0) continue;"),
 ('a late autofocus takes it from somebody typing',F,"if (request.ticket === 0 && this.textIsTakenIn(request.node.enclosingScope)) return null;",""),
 ('unfocus asks HasFocus',F,"return this.holds(request.node) ? new","return request.node.hasFocus ? new"),
 ('a suspended manager tells its nodes',F,"if (!this._suspended) this.tell(next, owner);","this.tell(next, owner);"),
 ('a walk stops at a skipped stop',F,"if ($eq.collections.item(this._stops, stop).skipTraversal) return false;",""),
 ('any blur of the window suspends',D,"if (!document.hasFocus()) theManager().suspend();\n    else if (watching()) refresh();","theManager().suspend();"),
 ('the window never suspends',D,"if (!document.hasFocus()) theManager().suspend();\n    else if","if (false) theManager().suspend();\n    else if"),
 ('the window never gives it back',D,"  theManager().resume();\n",""),
 ('a walk selects nothing',D,"if (element instanceof HTMLInputElement && showsItsCaret(element)) element.select();",""),
 ('a walk selects a textarea too',D,"if (element instanceof HTMLInputElement && showsItsCaret(element)) element.select();","if (showsItsCaret(element)) (element as HTMLInputElement).select();"),
 ('a request selects as a walk does',D,"  if (walked) {\n    if (element instanceof","  if (true) {\n    if (element instanceof"),
 ('a request leaves the caret first',D,"  field.setSelectionRange(field.value.length, field.value.length);\n",""),
 ('a request moves a caret left at the start',D,"if (visited.has(element) || !isUntouched(element)) return;","if (!isUntouched(element)) return;"),
 ('a request moves any caret',D,"if (visited.has(element) || !isUntouched(element)) return;","if (visited.has(element)) return;"),
 ('a surface\'s textarea is a field',D,"  if (element.matches(TEXT_DOOR)) return;\n",""),
 ('the page\'s own field is not arrived at',D,"  arriveWhereThePageStarted();\n",""),
 ('any field the page focused is arrived at',D,"visited.has(active) || !active.hasAttribute('autofocus') ||","visited.has(active) ||"),
 ('a field left unheard counts as typing',D,"  if (unheard && opener === undefined) theManager().focused(active);\n",""),
 ('nobody types in a frame',D,"return element instanceof HTMLIFrameElement || showsItsCaret(element);","return showsItsCaret(element);"),
 ('nothing takes text',D,"chainOf(element), takesText(element)));","chainOf(element), false));"),
 ('Enter into a layer selects as Tab',D,"focusOn(to, move.reveals, move.reveals && move.opener === null)","focusOn(to, move.reveals, move.reveals)"),
 ('a Focus around a disabled control is a stop',H,"(holdsFocusable(child) || holdsDisabled(child))","holdsFocusable(child)"),
 ('a disabled row is no control',B," || node.attributes?.['aria-disabled'] === 'true') return true;",") return true;"),
 ('autofocus on any first stop',B,"  if (field?.tag === 'textarea' || (field?.tag === 'input' && TYPED.has(field.attributes['type'])))\n    field","  if (field)\n    field"),
 ('no parse-time autofocus',H,"  if (node.autofocus === true && mayTakeFocus && child) autofocusText(child);\n",""),
 ('autofocus on a field that may not take it',H,"node.autofocus === true && mayTakeFocus && child","node.autofocus === true && child"),
 ('a page behind another window has the focus',D,"  if (!document.hasFocus()) theManager().suspend();\n}","}"),
 ('a Focus around a field hugs it',H,"  if (isAFieldsShell(child)) mergeAtomicDeclaration(host, 'height', '100%');\n",""),
 ('a surface answers no node',T,"  answerFocus(input, new FocusAttachment(model.focusNode, changed, false));\n",""),
 ('a surface does not redraw',T,"new FocusAttachment(model.focusNode, changed, false)","new FocusAttachment(model.focusNode, null, false)"),
 ('a door keeps its composition open',T,"closes it here with it.\n  input.events['blur'] = (() => {\n    ime.open = false;","closes it here with it.\n  input.events['blur'] = (() => {"),
 ('a door with no mark',T,"      'data-eq-focus': 'node',\n",""),
 ('Tab back to a field pressed before',X,"input.events['blur'] = (() => (pressed = false)) as EventHandler;",""),
]
only=sys.argv[1:]
if '--check' in only:
    for name,f,old,new in cases:
        n=open(R+'/'+f).read().count(old)
        if n!=1: print('NOT FOUND',name,n)
    print('checked',len(cases)); sys.exit()
specs=['src/dom','src/shared/focus-traversal.spec.ts','src/shared/lowering','src/shared/code-editor.spec.ts','src/shared/spreadsheet-text-door-web.spec.ts','src/shared/sheet-surface-web.spec.ts','src/shared/text-input.spec.ts','src/shared/text-entry-knobs.spec.ts','src/shared/component-parity.spec.ts','src/shared/menu-dialog-focus.spec.ts','src/shared/wrapper-width-contract.spec.ts']
os.chdir(R)
def run():
    r=subprocess.run(['node_modules/.bin/vitest','run',*specs],capture_output=True,text=True,timeout=300)
    out=re.sub(r'\x1b\[[0-9;]*m','',r.stdout+r.stderr)
    return r.returncode,sorted(set(re.findall(r'FAIL .*? > ([^\n]+)',out))),out
if not only:
    c,f,o=run(); print('CLEAN' if c==0 else 'NOT CLEAN',f[:5],re.findall(r'Tests .*',o))
    if c: sys.exit(1)
for name,f,old,new in cases:
    if only and not any(x in name for x in only): continue
    src=open(f).read()
    if src.count(old)!=1: print('NOT FOUND',name,src.count(old)); continue
    open(f,'w').write(src.replace(old,new))
    try: c,fails,o=run()
    finally: open(f,'w').write(src)
    print('CAUGHT ' if c and fails else 'MISSED ' if c==0 else 'BROKE  ',name,'|',' ; '.join(x.split(' > ')[-1][:80] for x in fails[:3]),flush=True)
