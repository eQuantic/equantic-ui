# Drives the probe on a running emulator and says what each touch reached.  drive.py <out> <apk> <name>   Exit 1 when one missed.
import subprocess,re,time,sys,os
OUT,APK,NAME=sys.argv[1:4]; os.makedirs(OUT,exist_ok=True); bad=[]; P='tech.equantic.touchprobe'
def adb(*a): return subprocess.run(['adb',*a],capture_output=True,text=True,timeout=120).stdout
def sh(*a): return adb('shell',*a)
def shot(n):
    with open(f'{OUT}/{NAME}-{n}.png','wb') as f: f.write(subprocess.run(['adb','exec-out','screencap','-p'],capture_output=True,timeout=90).stdout)
def nodes():
    for _ in range(20):
        sh('rm','-f','/sdcard/u.xml'); sh('uiautomator','dump','/sdcard/u.xml'); x=sh('cat','/sdcard/u.xml')
        if 'content-desc="Left"' in x:
            open(f'{OUT}/{NAME}-last.xml','w').write(x)
            return [(n,list(map(int,re.search(r'bounds="\[(-?\d+),(-?\d+)\]\[(-?\d+),(-?\d+)\]"',n).groups()))) for n in re.findall(r'<node [^>]*>',x) if P in n]
        time.sleep(2)
    return []
def mid(b): return (b[0]+b[2])//2,(b[1]+b[3])//2
def named(all,what): return [b for n,b in all if f'content-desc="{what}"' in n][0]
def tap(p,*how): sh('input',*how,'tap',str(p[0]),str(p[1])); time.sleep(5)
def held():
    said=[l.split('PROBE held ',1)[1].strip() for l in adb('logcat','-d').splitlines() if 'PROBE held ' in l]; return said[-1] if said else ''
def check(what,ok,seen=''):
    print('ok  ' if ok else 'BAD ',f'{NAME}: {what} |',str(seen)[:300],flush=True)
    if not ok: bad.append(what)
def bars():
    # The bar of the display as it stands: the dump names the bar of each way the display can turn.
    x=sh('dumpsys','window'); w=re.search(r'(\d+)x',sh('wm','size'))[1]
    found=set(re.findall(r'type=statusBars[^\n]{0,40}?rame=\[0,0\]\['+w+r',(\d+)\]',x)); print('     bars',NAME,sorted(found)); return max(map(int,found),default=None)
def turned(way):
    # Until the window stands that way and says the same place twice.
    sh('wm','user-rotation','lock',str(way)); last=None
    for _ in range(12):
        time.sleep(4); all=nodes(); view=[b for n,b in all if 'class="android.view.View"' in n][:1]
        if view and (view[0][2]>view[0][3])==(way==1) and view+[named(all,'Left')]==last: return all
        last=view and view+[named(all,'Left')]
    return all
adb('uninstall',P); adb('install','-r',APK); adb('logcat','-c')
# The keyboard's own sheet about writing with a stylus would stand over the app.
sh('settings','put','secure','stylus_handwriting_enabled','0'); sh('wm','user-rotation','lock','0'); time.sleep(3)
sh('monkey','-p',P,'-c','android.intent.category.LAUNCHER','1'); time.sleep(15)
seen=nodes(); shot('1-form')
if not seen: print('BAD ',NAME,'the app draws nothing',adb('logcat','-d','-t','200')[-4000:]); sys.exit(1)
view=[b for n,b in seen if 'class="android.view.View"' in n and 'statusBar' not in n and 'navigationBar' not in n][0]
first=named(seen,'Name'); fields=[b for n,b in seen if 'class="android.widget.EditText"' in n]; left=named(seen,'Left'); right=named(seen,'Right'); bar=bars() or 128
print('    ',NAME,'the bar ends at',bar,'the view is',view,'the first title is',first)
check('the first title stands right under the bar',abs(first[1]-bar)<=3,(first[1],bar))
tap(mid(fields[1])); sh('input','text','ab'); time.sleep(5); shot('2-typed')
check('a tap on the second field edits it',held().startswith('/ab '),held())
sh('input','keyevent','111'); time.sleep(8)
def count(): m=re.search(r'left (\d+) right (\d+)',held()); return int(m[1]),int(m[2])
a=count(); tap(mid(left)); b=count(); check('a tap on a button runs it',b==(a[0]+1,a[1]),(a,b))
a=count(); tap(mid(right),'mouse'); b=count(); check("a mouse's click on a button runs it",b==(a[0],a[1]+1),(a,b))
# On its side.
seen=turned(1); shot('3-side'); side=[b for n,b in seen if 'class="android.view.View"' in n][0]; there=named(seen,'Left')
print('    ',NAME,'on its side the view is',side,'the first title is',named(seen,'Name'),'the button is',there)
check('the phone turned on its side',side[2]>side[3],side)
a=count(); tap(mid(there)); b=count(); check('on its side, a tap on a button runs it',b==(a[0]+1,a[1]),(a,b))
seen=turned(0); left=named(seen,'Left'); right=named(seen,'Right')
# Two fingers at once: written to the screen's own device, which input cannot do.
adb('root'); time.sleep(4); adb('wait-for-device')
dev=None
for part in re.split(r'add device \d+: ',sh('getevent','-pl'))[1:]:
    m=re.search(r'ABS_MT_POSITION_X\s*:.*?max (\d+)',part); n=re.search(r'ABS_MT_POSITION_Y\s*:.*?max (\d+)',part)
    if m and n and (not dev or '"virtio_input_multi_touch_1"' in part): dev=(part.split()[0],int(m[1]),int(n[1]),re.search(r'name:\s*"([^"]*)"',part)[1])
if not dev: check('two fingers: the screen has a device',False,sh('getevent','-pl')[:300])
else:
    d,mx,my,_=dev; size=list(map(int,re.search(r'(\d+)x(\d+)',sh('wm','size')).groups()))
    def at(p): return p[0]*mx//size[0],p[1]*my//size[1]
    def ev(t,c,v): return f'sendevent {d} {t} {c} {v}'
    def down(slot,p): x,y=at(p); return [ev(3,47,slot),ev(3,57,100+slot),ev(3,55,0),ev(3,53,x),ev(3,54,y),ev(3,58,50),ev(1,330,1)]
    def up(slot): return [ev(3,47,slot),ev(3,57,4294967295)]
    a=count()
    sh('; '.join(down(0,mid(left))+[ev(0,0,0),'sleep 1']+down(1,mid(right))+[ev(0,0,0),'sleep 2']+up(0)+[ev(0,0,0),'sleep 1']+up(1)+[ev(1,330,0),ev(0,0,0)])); time.sleep(6)
    b=count(); check('two fingers at once run a button each',b==(a[0]+1,a[1]+1),(a,b,dev))
crash=adb('logcat','-d','-b','crash'); check('nothing crashed','touchprobe' not in crash,crash[-1200:])
print('BAD:' if bad else 'ALL OK',NAME,bad); sys.exit(1 if bad else 0)
