# Drives the probe on a running emulator and says what each step showed. Exit 1 when one is not what the change promises.
import subprocess,re,time,sys,os
OUT=sys.argv[1]; os.makedirs(OUT,exist_ok=True); bad=[]
def adb(*a,**k): return subprocess.run(['adb',*a],capture_output=True,text=True,timeout=90,**k).stdout
def shot(n):
    with open(f'{OUT}/{n}.png','wb') as f: f.write(subprocess.run(['adb','exec-out','screencap','-p'],capture_output=True,timeout=90).stdout)
last=['']
def dump():
    for _ in range(4):
        adb('shell','rm','-f','/sdcard/u.xml'); said=adb('shell','uiautomator','dump','/sdcard/u.xml','2>&1').strip(); x=adb('shell','cat','/sdcard/u.xml')
        if said!=last[0]: print('    dump:',said[:160],flush=True); last[0]=said
        if '<node' in x: return x
        time.sleep(2)
    return ''
def find(text,tries=15):
    x=''
    for _ in range(tries):
        x=dump()
        for n in re.findall(r'<node [^>]*>',x):
            if re.search(r'(text|content-desc|hint)="[^"]*'+text,n):
                b=list(map(int,re.search(r'bounds="\[(-?\d+),(-?\d+)\]\[(-?\d+),(-?\d+)\]"',n).groups())); return (b[0]+b[2])//2,(b[1]+b[3])//2,n
        time.sleep(2)
    open(f'{OUT}/missing-{re.sub("[^a-z]","",text.lower())}.xml','w').write(x); return None
def tap(p): adb('shell','input','tap',str(p[0]),str(p[1])); time.sleep(2)
def log(): return [l.split('AUTOFILLPROBE: ',1)[1] for l in adb('logcat','-d','-s','AUTOFILLPROBE').splitlines() if 'AUTOFILLPROBE: ' in l]
def app(): return [l.split('PROBE ',1)[1].strip() for l in adb('logcat','-d').splitlines() if 'PROBE held ' in l or 'PROBE sent' in l or 'PROBE widest' in l]
def held():
    said=[l for l in app() if l.startswith('held ')]; return said[-1] if said else ''
def check(what,ok,seen=''):
    print('ok  ' if ok else 'BAD ',what,'|',str(seen)[:300],flush=True)
    if not ok: bad.append(what)
adb('logcat','-c'); adb('shell','settings','put','secure','autofill_service','tech.probe/.Probe'); time.sleep(3)
print('service',adb('shell','settings','get','secure','autofill_service').strip())
adb('shell','monkey','-p','tech.equantic.autofillprobe','-c','android.intent.category.LAUNCHER','1'); time.sleep(12)
user=find('User'); check('the app draws its form',user is not None); shot('1-form')
if user is None: print(adb('logcat','-d','-t','300')[-6000:]); sys.exit(1)
print('   ',[l for l in app() if l.startswith('widest')])
password=find('Password'); enter=find('Enter'); check('the form has its password and its button',bool(password and enter))
tap(user); time.sleep(4); shot('2-user')
seen=log(); nodes=[l for l in seen if l.startswith('NODE')]
for l in seen: print('   ',l)
check('the service is asked','FILL' in seen)
check('it is told of the two fields that ask, and no other',[re.search(r'hint=(\S+)',n)[1] for n in nodes]==['username','password'],nodes)
check('the one being edited is focused',[('focused=true' in n) for n in nodes]==[True,False])
check('each has its own box',len({re.search(r'box=(\S+)',n)[1] for n in nodes})==2 and all(int(re.search(r'box=\S+,(\d+),\d+ ',n)[1])>300 for n in nodes))
offer=find('Fill ada'); check('what it offers shows',offer is not None); shot('3-offer')
if offer: tap(offer)
time.sleep(3); shot('4-filled')
check('one touch filled both, each handler once',held()=='held ada/s3cret runs 1/1',held())
tap(password); adb('shell','input','keyevent','123'); adb('shell','input','text','X'); time.sleep(3); shot('5-typed')
check('typing goes on where the caret is',held()=='held ada/s3cretX runs 1/2',held())
adb('shell','input','keyevent','111'); time.sleep(2)
tap(enter)
time.sleep(3); shot('6-sent'); check('the form left','sent' in app(),app()[-1:])
save=None
for word in ('>Save<','Save','SAVE'):
    save=find(word,3)
    if save: break
check('the system offers to save',save is not None,save and save[2][:200]); shot('7-save')
x=dump(); open(f'{OUT}/save.xml','w').write(x)
b=[n for n in re.findall(r'<node [^>]*>',x) if 'autofill_save_yes' in n]
if b:
    r=list(map(int,re.search(r'bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"',b[0]).groups())); tap(((r[0]+r[2])//2,(r[1]+r[3])//2)); time.sleep(3)
saved=[l for l in log() if l.startswith('SAVE')]; check('it saves what was typed',any('username=ada' in l and 'password=s3cretX' in l for l in saved),saved)
crash=adb('logcat','-d','-b','crash'); check('nothing crashed','autofillprobe' not in crash,crash[-1500:])
print('BAD:',bad); sys.exit(1 if bad else 0)
