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
def find(text,own=None,tries=15):
    x=''
    for _ in range(tries):
        x=dump()
        for n in re.findall(r'<node [^>]*>',x):
            if own in n if own else re.search(r'(text|content-desc|hint)="[^"]*'+text,n):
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
# Play services download the device's settings minutes after a first boot, and Android drops every autofill session when they land, the offer on
# the screen with it: seen at 04:21:48 of proof 15. The walk keeps them out.
adb('shell','device_config','set_sync_disabled_for_tests','persistent'); adb('shell','svc','wifi','disable'); adb('shell','svc','data','disable'); time.sleep(5)
print('    settings sync',adb('shell','device_config','get_sync_disabled_for_tests').strip())
adb('logcat','-G','16M'); adb('logcat','-c'); adb('shell','cmd','autofill','set','log_level','verbose'); adb('shell','settings','put','secure','autofill_service','tech.probe/.Probe'); time.sleep(3)
print('service',adb('shell','settings','get','secure','autofill_service').strip())
adb('shell','monkey','-p','tech.equantic.autofillprobe','-c','android.intent.category.LAUNCHER','1'); time.sleep(12)
user=find('User','class="android.widget.EditText"'); check('the app draws its form',user is not None); shot('1-form')
if user is None: print(adb('logcat','-d','-t','300')[-6000:]); sys.exit(1)
print('   ',[l for l in app() if l.startswith('widest')])
password=find('Password','password="true"'); enter=find('Enter','content-desc="Enter"'); check('the form has its password and its button',bool(password and enter))
tap(user); time.sleep(4); shot('2-user')
seen=log(); nodes=[l for l in seen if l.startswith('NODE')]
for l in seen: print('   ',l)
check('the service is asked','FILL' in seen)
check('it is told of the two fields that ask, and no other',[re.search(r'hint=(\S+)',n)[1] for n in nodes]==['username','password'],nodes)
check('each is told of by its name',[re.search(r'name=(\S+)',n)[1] for n in nodes]==['User','Password'])
check('the one being edited is focused',[('focused=true' in n) for n in nodes]==[True,False])
def corner(n): b=re.search(r'bounds="\[(\d+),(\d+)\]',n); return [int(b[1]),int(b[2])]
told=[list(map(int,re.search(r'box=(\S+)',n)[1].split(',')))[:2] for n in nodes]; drawn=[corner(user[2]),corner(password[2])]
check('each is told of where it is drawn',len(told)==2 and all(abs(a-b)<3 for t,d in zip(told,drawn) for a,b in zip(t,d)),(told,drawn))
# Android 15's dump answers no window while the offer stands: the system's own log says it shows, and it stands under the field, from its left edge.
open(f'{OUT}/windows.txt','w').write(adb('shell','dumpsys','window','windows')); open(f'{OUT}/autofill.txt','w').write(adb('shell','dumpsys','autofill'))
shot('3-offer'); check('what it offers shows and stands','showFillUi()' in adb('logcat','-d','-s','AutofillUI') and 'Autofill UI}' in adb('shell','dumpsys','window','windows'))
box=list(map(int,re.search(r'bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"',user[2]).groups())); tap((box[0]+104,box[3]+63))
time.sleep(4); shot('4-filled')
check('one touch filled both, each handler once',held()=='held ada/s3cret runs 1/1',held())
tap(password); adb('shell','input','keyevent','123'); adb('shell','input','text','X'); time.sleep(3); shot('5-typed')
check('typing goes on where the caret is',held()=='held ada/s3cretX runs 1/2',held())
def saves(step,user,word):
    # the system's own sheet: its button has an id, whatever the language or the version calls it
    b=[]
    for _ in range(8):
        x=dump(); b=[n for n in re.findall(r'<node [^>]*>',x) if 'autofill_save_yes' in n]
        if b: break
        time.sleep(2)
    open(f'{OUT}/{step}-save.xml','w').write(x); shot(f'{step}-save'); check(f'{step}: the system offers to save',bool(b))
    if b:
        r=list(map(int,re.search(r'bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"',b[0]).groups())); tap(((r[0]+r[2])//2,(r[1]+r[3])//2)); time.sleep(4)
    saved=[l for l in log() if l.startswith('SAVE')]; check(f'{step}: it saves what was typed',any(f'username={user}' in l and f'password={word}' in l for l in saved),saved)
# Sent by the button. A frame takes a second here, and a tap made while the keyboard closes goes to nobody.
adb('shell','input','keyevent','111'); time.sleep(8)
for _ in range(3):
    tap(enter); time.sleep(4)
    if 'sent' in app(): break
shot('6-sent'); check('button: the form left','sent' in app(),app()[-1:]); saves('button','ada','s3cretX')
# Sent by the keyboard's own key, right after the last letter, before a frame draws it.
open(f'{OUT}/logcat-first.txt','w').write(adb('logcat','-d')); adb('shell','am','force-stop','tech.equantic.autofillprobe'); adb('logcat','-c')
adb('shell','monkey','-p','tech.equantic.autofillprobe','-c','android.intent.category.LAUNCHER','1'); time.sleep(12)
tap(user); time.sleep(4); adb('shell','input','text','bob'); time.sleep(5)
tap(password); time.sleep(4); adb('shell','input','text','pw'); time.sleep(5); shot('8-typed')
adb('shell','input text z; input keyevent 66'); time.sleep(6)
shot('9-sent'); check('key: the form left','sent' in app(),app()[-1:]); saves('key','bob','pwz')
# Sent by a finger, right after the last letter: the app is slow over the letter before, so both wait for it and no frame comes between them.
open(f'{OUT}/logcat-second.txt','w').write(adb('logcat','-d')); adb('shell','am','force-stop','tech.equantic.autofillprobe'); adb('logcat','-c')
adb('shell','monkey','-p','tech.equantic.autofillprobe','-c','android.intent.category.LAUNCHER','1'); time.sleep(12)
tap(user); time.sleep(4); adb('shell','input','text','cat'); time.sleep(5)
tap(password); time.sleep(4); adb('shell','input','text','pw'); time.sleep(5); adb('shell','input','keyevent','111'); time.sleep(8); shot('10-typed')
check('finger: the app holds what was typed',held()=='held cat/pw runs 3/2',held())
adb('shell',f'input text S & sleep 1; input text q & sleep 0.8; input tap {enter[0]} {enter[1]}; wait'); time.sleep(8)
print('   ',[l for l in app()][-4:]); shot('11-sent'); check('finger: the form left','sent' in app(),app()[-1:]); saves('finger','cat','pwSq')
crash=adb('logcat','-d','-b','crash'); check('nothing crashed','autofillprobe' not in crash,crash[-1500:])
print('BAD:',bad); sys.exit(1 if bad else 0)
