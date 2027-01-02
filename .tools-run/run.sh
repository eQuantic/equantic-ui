#!/usr/bin/env bash
# One side: builds the sample and runs the spec in the three browsers, and says what failed.
set -u
name=$1
dotnet build samples/DefaultUIDashboard -v q -nologo > "$RUNNER_TEMP/$name.build.txt" 2>&1 || { tail -30 "$RUNNER_TEMP/$name.build.txt"; echo "== $name: DID NOT BUILD"; exit 1; }
cd tests/e2e
npx playwright test ${SPECS:-measured-in-place} --retries=0 --workers=3 --reporter=json > "$RUNNER_TEMP/$name.json" 2> "$RUNNER_TEMP/$name.err"
python3 - "$RUNNER_TEMP/$name.json" "$name" <<'P'
import json, sys
text = open(sys.argv[1]).read(); d = json.loads(text[text.index('{\n'):])
rows = []
def walk(s):
    for x in s.get('suites', []): walk(x)
    for x in s.get('specs', []):
        for t in x['tests']: rows.append((t['projectName'], x['ok'] if len(x['tests']) == 1 else t['status'] == 'expected', x['title'], (t['results'][-1].get('error') or {}).get('message', '').split('\n')[0]))
for s in d['suites']: walk(s)
bad = [r for r in rows if not r[1]]
print(f"== {sys.argv[2]}: {len(rows) - len(bad)} passed, {len(bad)} failed of {len(rows)}")
for r in sorted(bad): print('  ', r[0], '|', r[2], '|', r[3][:110])
P
