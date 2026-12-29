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
    x=sh('dumpsys','window'); m=re.search(r'type=statusBars[^\n]*?frame=\[0,0\]\[\d+,(\d+)\]',x) or re.search(r'mFrame=\[0,0\]\[\d+,(\d+)\][^\n]*type=statusBars',x); return int(m[1]) if m else None
adb('uninstall',P); adb('install','-r',APK); adb('logcat','-c')
sh('settings','put','system','accelerometer_rotation','0'); sh('settings','put','system','user_rotation','0')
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
# Two fingers at once: written to the screen's own device, which input cannot do.
adb('root'); time.sleep(4); adb('wait-for-device')
dev=None
for part in re.split(r'add device \d+: ',sh('getevent','-pl'))[1:]:
    m=re.search(r'ABS_MT_POSITION_X\s*:.*?max (\d+)',part); n=re.search(r'ABS_MT_POSITION_Y\s*:.*?max (\d+)',part)
    if m and n: dev=(part.split()[0],int(m[1]),int(n[1])); break
if not dev: check('two fingers: the screen has a device',False,sh('getevent','-pl')[:300])
else:
    d,mx,my=dev; size=list(map(int,re.search(r'(\d+)x(\d+)',sh('wm','size')).groups()))
    def at(p): return p[0]*mx//size[0],p[1]*my//size[1]
    def ev(t,c,v): return f'sendevent {d} {t} {c} {v}'
    def down(slot,p): x,y=at(p); return [ev(3,47,slot),ev(3,57,100+slot),ev(3,53,x),ev(3,54,y),ev(3,58,50),ev(1,330,1)]
    def up(slot): return [ev(3,47,slot),ev(3,57,4294967295)]
    a=count()
    sh('; '.join(down(0,mid(left))+[ev(0,0,0),'sleep 1']+down(1,mid(right))+[ev(0,0,0),'sleep 2']+up(0)+[ev(0,0,0),'sleep 1']+up(1)+[ev(1,330,0),ev(0,0,0)])); time.sleep(6)
    b=count(); check('two fingers at once run a button each',b==(a[0]+1,a[1]+1),(a,b,dev))
# On its side.
sh('settings','put','system','user_rotation','1'); time.sleep(12); seen=nodes(); shot('3-side')
if seen:
    left=named(seen,'Left'); view=[b for n,b in seen if 'class="android.view.View"' in n][0]; print('    ',NAME,'on its side the view is',view,'the first title is',named(seen,'Name'),'the button is',left)
    a=count(); tap(mid(left)); b=count(); check('on its side, a tap on a button runs it',b==(a[0]+1,a[1]),(a,b))
sh('settings','put','system','user_rotation','0'); time.sleep(3)
crash=adb('logcat','-d','-b','crash'); check('nothing crashed','touchprobe' not in crash,crash[-1200:])
print('BAD:' if bad else 'ALL OK',NAME,bad); sys.exit(1 if bad else 0)
