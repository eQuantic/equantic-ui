# wrong.py <versions.json>: each wrong version of a fix, one at a time, against the suites that hold it. A version stops at the first suite that fails.
import json, os, re, subprocess, sys, time
spec = json.load(open(sys.argv[1], encoding='utf-8')); out = os.environ['GITHUB_WORKSPACE'] + '/out/'; base = spec.get('base') or subprocess.run(['git', 'merge-base', 'HEAD', 'origin/main'], capture_output=True, text=True, check=True).stdout.strip()
def run(args, seconds): return subprocess.run(['timeout', str(seconds), *args], capture_output=True, text=True, stdin=subprocess.DEVNULL)
def suite(project, tests):
    at = f'tests/eQuantic.UI.{project}.Tests'
    built = run(['dotnet', 'build', at, '-v', 'q', '-nologo', '-p:RunAnalyzers=false'], 1500)
    if built.returncode:
        lines = [line for line in built.stdout.split('\n') if ' error ' in line]
        return 'DOES NOT BUILD ' + (lines[0][-240:] if lines else built.stdout[-240:]), True, built.stdout
    said = run(['dotnet', 'test', at, '--no-build', '--nologo', '--filter', tests], 1500); text = said.stdout + said.stderr
    total = re.search(r'Failed: +(\d+), Passed: +(\d+)', text); names = sorted({re.sub(r'\(.*', '', name).split('.')[-1] for name in re.findall(r'^  Failed ([^\[\n]+)', text, re.M)})
    return (total.group(0) if total else 'NO RESULT ' + text[-200:]) + ' ' + ', '.join(names), not total or total.group(1) != '0', text
def ask(name, stop=True):
    start = time.time(); said = []
    for project, tests in spec['suites']:
        words, failed, text = suite(project, tests); said.append(f'{project}: {words}')
        open(out + re.sub(r'\W+', '-', name)[:80] + f'-{project}.txt', 'w').write(text)
        if failed and stop: break
    print(f"{name} | {' | '.join(said)} | {int(time.time() - start)} s", flush=True)
read = lambda path: open(path, encoding='utf-8', newline='').read()
def write(path, text): open(path, 'w', encoding='utf-8', newline='').write(text)
ask('the fix', stop=False)
if spec['without']:
    was = {path: read(path) for path in spec['without']}
    for path in was:
        before = subprocess.run(['git', 'show', f'{base}:{path}'], capture_output=True, text=True)
        if before.returncode: os.remove(path)
        else: write(path, before.stdout)
    ask('without the fix', stop=False)
    for path, text in was.items(): write(path, text)
for name, path, a, b in spec['versions']:
    text = read(path)
    if text.count(a) != 1: print('CANNOT WRITE', name, text.count(a), flush=True); continue
    write(path, text.replace(a, b)); ask(name); write(path, text)
print('left:', subprocess.run(['git', 'status', '--short', 'src'], capture_output=True, text=True).stdout or 'nothing')
