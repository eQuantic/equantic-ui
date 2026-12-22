# The three real apps, as the workflow runs them, and what the check wrote.
sudo apt-get install --yes cloc > /dev/null 2>&1
time BENCH_PLAYWRIGHT_DEPS=1 timeout 3000 ./benchmarks/run.sh --quick > ../out/run.txt 2>&1; echo "exit $?"
tail -40 ../out/run.txt | cut -c1-300
cp -r benchmarks/.smoke ../out/smoke
python3 - <<'PY'
import json,glob
for p in glob.glob('benchmarks/.smoke/*/parity.json'):
    r=json.load(open(p)); print(p, 'passed', r['passed'], 'failures', r['failures'], 'differences', len(r['differences']))
    for k,v in r['browser'].items():
        print(k, 'console', len(v['console']), 'failed', v['failedRequests'][:5])
        for c in v['console'][:12]: print('   ', c['step'], '|', c['type'], '|', c['text'][:140])
PY
