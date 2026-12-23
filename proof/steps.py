# steps.py <ci.yml> <job>: the job's own `run` steps from the branch's workflow, one script, as Actions runs them.
import sys, re, yaml
job = yaml.safe_load(open(sys.argv[1], encoding='utf-8'))['jobs'][sys.argv[2]]
print('set -uo pipefail; status=0')
for i, s in enumerate(job['steps']):
    if 'run' not in s: print(f"echo '-- uses {s['uses']}'"); continue
    body = s['run'].replace('${{ steps.version.outputs.VERSION }}', '$VERSION').replace('${{ github.ref }}', 'refs/heads/proof').replace('${{ github.event.inputs.version }}', '')
    assert '${{' not in body, body
    print(f"cat > \"$O/step-{i}.sh\" <<'STEP_{i}_ENDS'\n{body}\nSTEP_{i}_ENDS")
    print(f"began=$SECONDS; bash --noprofile --norc -eo pipefail \"$O/step-{i}.sh\" > \"$O/step-{i}.txt\" 2>&1 && echo \"ok   {s.get('name', i)} ($((SECONDS - began)) s)\" || {{ echo 'FAIL {s.get('name', i)}'; tail -25 \"$O/step-{i}.txt\"; exit 1; }}")
    print(f"[ {1 if s.get('id') == 'version' else 0} = 0 ] || export VERSION=$(sed -n 's/^VERSION=//p' \"$GITHUB_OUTPUT\" | tail -1)")
