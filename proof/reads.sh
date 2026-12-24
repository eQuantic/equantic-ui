#!/usr/bin/env bash
# The reads checkout-wiki.sh makes in a merge queue's run, and the ones commit-proof.sh makes on a tag, with this job's token.
set -uo pipefail
repo=eQuantic/equantic-ui sha=826f8111d74eacf08c5cd5795bf045adab0de884
read_one() { local out; if out=$(gh api "$2" --jq "$3" 2>&1); then echo "$MODE | $1 | answered: $(head -c 80 <<< "$out" | tr '\n' ' ')"; else echo "$MODE | $1 | REFUSED: $(tr '\n' ' ' <<< "$out")"; fi; }
read_one "compare" "repos/$repo/compare/ff2807e979d07b65c29243f021034ab496136f3f...$sha" '.commits[].commit.message | split("\n")[0]'
read_one "closed pulls" "repos/$repo/pulls?state=closed&base=main&sort=updated&direction=desc&per_page=5" '.[].number'
read_one "open pulls" "repos/$repo/pulls?state=open&base=main&per_page=5" '.[].number'
read_one "one pull" "repos/$repo/pulls/2812" '[.head.repo.full_name // "", .head.ref] | @tsv'
read_one "runs" "repos/$repo/actions/workflows/ci.yml/runs?head_sha=$sha&per_page=5" '.workflow_runs[].id'
read_one "jobs" "repos/$repo/actions/runs/51476167468/jobs?per_page=5" '.jobs[].name'
for name in 'test (macos-latest)' samples; do
  if GITHUB_SHA=$sha GITHUB_REF_NAME=v0.0.0 EQ_PROOF_POLL=2 EQ_PROOF_GRACE=2 EQ_PROOF_DEADLINE=20 EQ_PROOF_RETRIES=1 bash proof/commit-proof.sh "$name" > out.txt 2>&1; then
    echo "$MODE | commit-proof $name | PASSED: $(tail -1 out.txt)"
  else echo "$MODE | commit-proof $name | FAILED: $(head -3 out.txt | tr '\n' ' ')"; fi
done
