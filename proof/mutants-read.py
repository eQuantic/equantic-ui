# Each wrong version of the kept reading, run against the driver's tests in a copy of the runtime's source.
import subprocess, shutil, os, re, sys
R=os.environ.get('EQ_TREE','/Volumes/Data/edgar/projects/equantic/equantic-ui-field-focus')+'/src/eQuantic.UI.Runtime'
W=os.environ.get('EQ_COPY_READ','/Volumes/Data/edgar/projects/equantic/.tools/drafts/text-focus/mutant-runtime')
M='src/dom/focus-manager.ts'; F='src/dom/focusables.ts'
muts=[
 ('never forgets the reading',M,"if (page !== null && records.some(movesAStop)) page = null;","void records;"),
 ('does not ask the browser for what it has not told yet',M,"  noteChanges(observer.takeRecords());\n",""),
 ('ignores what the browser tells between reads',M,"new MutationObserver(noteChanges)","new MutationObserver(() => {})"),
 ('keeps an arm the window has closed',M,"if (page?.arms.hold()) return page;","if (page) return page;"),
 ('reads every time',M,"if (page?.arms.hold()) return page;",""),
 ('reads again for any text a write changes',F,"node.nodeType === Node.ELEMENT_NODE","node !== null"),
 ('reads again for nothing a class says',F,"return [record.oldValue, now].some((classes) => adaptiveGatesIn(classes ?? '').length > 0);","return false;"),
 ('keeps the nodes of the hosts too',M,"  const chains = new Map<Element, FocusAttachment[]>();\n  const chainOf","  const chains = ((marks as any).chains ??= new Map<Element, FocusAttachment[]>());\n  const chainOf"),
 ('does not see an element that comes or goes',F,"if (record.type === 'childList') {","if (record.type === 'childList') { return false;"),
]
for name in ['class','contenteditable','controls','data-eq-exiting','disabled','hidden','href','inert','tabindex','type']:
    muts.append((f'does not watch {name}',F,re.compile(r"'%s',\s?"%re.escape(name) if name!='type' else r" 'type',"),''))
muts.append(('does not watch a host’s mark',M,"[...READ_FROM, 'data-eq-focus', 'data-eq-trap']","[...READ_FROM, 'data-eq-trap']"))
muts.append(('does not watch a layer’s mark',M,"[...READ_FROM, 'data-eq-focus', 'data-eq-trap']","[...READ_FROM, 'data-eq-focus']"))
shutil.rmtree(W,ignore_errors=True); os.makedirs(W)
shutil.copytree(R+'/src',W+'/src')
for f in ['package.json','tsconfig.json','vitest.config.ts','vitest.config.mts','vitest.setup.ts']:
    if os.path.exists(f'{R}/{f}'): shutil.copy(f'{R}/{f}',W)
os.symlink(R+'/node_modules',W+'/node_modules')
def run():
    r=subprocess.run(['./node_modules/.bin/vitest','run','src/dom/focus-manager.spec.ts','src/dom/modal-focus.spec.ts','--testTimeout','60000'],cwd=W,capture_output=True,text=True)
    out=re.sub(r'\x1b\[[0-9;]*m','',r.stdout+r.stderr)
    return re.findall(r'^\s+× (.*?)(?: \d+ms)?$',out,re.M), re.search(r'Tests .*',out)
only=sys.argv[1:]
if only: muts=[x for x in muts if any(o in x[0] for o in only)]
print('as written:',run()[1].group(0))
missed=0
for name,file,a,b in muts:
    src=open(f'{R}/{file}',encoding='utf-8').read()
    if isinstance(a,str):
        assert src.count(a)==1,(name,src.count(a)); new=src.replace(a,b)
    else:
        i=src.index('export const READ_FROM'); j=src.index('];',i); block,n=a.subn(b,src[i:j],count=1); assert n==1,name; new=src[:i]+block+src[j:]
    open(f'{W}/{file}','w',encoding='utf-8').write(new)
    failed,_=run(); missed+=not failed
    print(('caught ' if failed else 'MISSED ')+name+' -> '+(failed[0][:110] if failed else 'nothing')+(f' (+{len(failed)-1})' if len(failed)>1 else ''),flush=True)
    open(f'{W}/{file}','w',encoding='utf-8').write(src)
print('missed',missed,'of',len(muts))
os.unlink(W+'/node_modules'); shutil.rmtree(W)
