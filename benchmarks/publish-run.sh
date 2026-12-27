#!/usr/bin/env bash
# A full run of the benchmark publishes itself through a pull request (#2314), which a person reads and merges.
# .github/workflows/benchmarks.yml calls this in three jobs, so only the last one, which builds nothing, may write:
#
#   publish-run.sh name                      the run the harness has just written under benchmarks/results/, or
#                                            nothing: a quick run writes elsewhere, and a run whose parity failed
#                                            or that stopped halfway left no report.
#   publish-run.sh report <results> <run>    in a checkout of the branch the numbers go to: takes the run's folder
#                                            from <results>, without the servers' logs, and has the harness write
#                                            REPORT.md, REPORT.json and the README's section from the latest run.
#   publish-run.sh open <run> <base>         commits those files and nothing else on a branch named after the run,
#                                            pushes it and opens the pull request into <base>.
#   publish-run.sh --self-test               the three, over a repository of its own, with a gh that answers here.
#
# After --editors, the first three are the code editors' benchmark's (benchmarks/editors): its own runs, under
# benchmarks/editors/results/, and its own REPORT.md and REPORT.json, with nothing written in the README.
#
# Environment of `open`:
#   GH_TOKEN       a token that may push a branch and open a pull request (contents and pull-requests: write)
#   EQ_RUN_URL     the Actions run, which the pull request links: its artifact holds the servers' logs too
set -euo pipefail

SELF="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/$(basename "${BASH_SOURCE[0]}")"
RESULTS=benchmarks/results
REPORTS=benchmarks
PUBLISHED=(benchmarks/REPORT.md benchmarks/REPORT.json README.md)
SUITE=()
BRANCH=docs/benchmark-run
WHAT="the benchmark"
if [ "${1:-}" = --editors ]; then
  shift
  RESULTS=benchmarks/editors/results
  REPORTS=benchmarks/editors
  PUBLISHED=(benchmarks/editors/REPORT.md benchmarks/editors/REPORT.json)
  SUITE=(--editors)
  BRANCH=docs/editors-run
  WHAT="the code editors' benchmark"
fi

die() { echo "publish-run.sh: $*" >&2; exit 1; }

# A run's folder is its start and its commit, as the harness names it. It reaches a path, a branch and a title.
known() { [[ "$1" =~ ^[0-9]{8}-[0-9]{6}-[0-9a-f]{8}$ ]] || die "'$1' is not a run's name"; }

# A run that may be published: measured whole, and reported, which the harness does last and only when parity held.
whole() { [ -f "$1/REPORT.json" ] && [ "$(jq -r '.quick' "$1/run.json" 2>/dev/null)" = false ]; }

name() {
  local folder run=""
  for folder in "$RESULTS"/*/; do
    folder="${folder%/}"
    # What the checkout brought is published already.
    [ -z "$(git ls-files -- "$folder" | head -n 1)" ] || continue
    whole "$folder" || continue
    [ -z "$run" ] || die "two runs are new under $RESULTS: $run and $(basename "$folder")"
    run="$(basename "$folder")"
    known "$run"
  done
  echo "$run"
}

harness() { dotnet run --project benchmarks/harness/BenchBoard.Harness -c Release -- "$@"; }

report() {
  local from="$1" run="$2" latest
  known "$run"
  whole "$from/$run" || die "$run is a quick run, or one that was never reported"
  [ ! -e "$RESULTS/$run" ] || die "$run is published already"
  mkdir -p "$RESULTS"
  cp -R "$from/$run" "$RESULTS/$run"
  find "$RESULTS/$run" -name '*.log' -type f -delete
  # A run on an older tag may end after a newer one was published: the report stays the latest run's, and its history
  # gains the older one.
  # A folder's name begins with its run's start, so the last name is the latest run, as the harness's tests read it.
  latest="$(basename "$(dirname "$(find "$RESULTS" -mindepth 2 -maxdepth 2 -name run.json | sort | tail -n 1)")")"
  known "$latest"
  ${EQ_BENCH_HARNESS:-harness} report --repo "$PWD" --out "$RESULTS/$latest" --publish "${SUITE[@]+"${SUITE[@]}"}"
}

# The table a person reads first, as the harness wrote it: the README's own, or how the three editors compare.
table() {
  if [ "${#SUITE[@]}" = 0 ]; then sed -n '/<!-- eq:bench-summary -->/,/<!-- \/eq:bench-summary -->/p' README.md
  else sed -n '/^## The three$/,/^## [^T]/p' "$REPORTS/REPORT.md"; fi | grep '^|'
}

# What was measured, in words: the release when the commit is one, or the commit.
measured() { jq -r 'if .releaseTag then .releaseTag else "commit " + .commit[0:9] end' "$RESULTS/$1/run.json"; }

body() {
  local run="$1" base="$2"
  echo "A run of $WHAT, \`$run\`, of $(measured "$run"), as the harness wrote it from the raw data in \`$RESULTS/$run\`."
  echo "Merging this publishes its numbers, so read them first."
  echo
  # The harness's own table, from the run's report: nothing here writes a number.
  table
  echo
  echo "- Measured on: $(jq -r '.run.machine' "$RESULTS/$run/REPORT.json")"
  echo "- The run, with the servers' logs in its artifact: ${EQ_RUN_URL:?}"
  if [ "$base" = main ]; then
    echo "- Its checks start when a person with write access selects **Approve workflows to run** below: GitHub holds the"
    echo "  runs of a pull request that a workflow opened until then."
  else
    echo "- CI runs for pull requests into \`main\`, so these files are checked with \`$base\`'s own."
  fi
  if [ "$(jq -r '.run.id' "$REPORTS/REPORT.json")" != "$run" ]; then
    echo "- A newer run is published on \`$base\` already, so the report and the table above stay that one's, and this adds the"
    echo "  run to the history."
  fi
}

open() {
  local run="$1" base="$2" branch text title
  known "$run"
  branch="$BRANCH-$run"
  if git ls-remote --exit-code --heads origin "refs/heads/$branch" >/dev/null; then
    die "$branch is there already: open its pull request from it, or delete it and run this again"
  fi
  title="📝 docs: $WHAT's run of $(measured "$run") is published"
  text="$(mktemp)"
  body "$run" "$base" >"$text"

  git switch --quiet --create "$branch"
  git add -- "$RESULTS/$run" "${PUBLISHED[@]}"
  git -c user.name='github-actions[bot]' -c user.email='41898282+github-actions[bot]@users.noreply.github.com' \
    commit --quiet --message "$title" --message "Run $run, written by the harness's report writer from its raw data."
  git push --quiet origin "HEAD:refs/heads/$branch"
  gh pr create --base "$base" --head "$branch" --title "$title" --body-file "$text"
}

self_test() {
  local root failures=0 run=20260102-030405-0a1b2c3d older=20250102-030405-0a1b2c3e
  root="$(mktemp -d)"
  trap 'rm -rf "$root"' RETURN
  check() { if [ "$2" = "$3" ]; then echo "ok: $1"; else echo "FAILED: $1: expected '$3', got '$2'"; failures=$((failures + 1)); fi; }

  # <folder> <run> <started> <quick> <release>: a run as the harness leaves it.
  written() {
    mkdir -p "$1/$2/rounds"
    printf '{"runId":"%s","startedAt":"%s","commit":"0a1b2c3d4e5f","releaseTag":%s,"quick":%s}\n' "$2" "$3" "$5" "$4" >"$1/$2/run.json"
    printf '{"run":{"id":"%s","machine":"a machine"}}\n' "$2" >"$1/$2/REPORT.json"
    echo '{}' >"$1/$2/rounds/round-01.json"
    echo 'a line of a server' >"$1/$2/server.log"
  }

  mkdir -p "$root/bin"
  # The harness writes the published files from the run it is handed; gh keeps what it was asked.
  cat >"$root/bin/harness" <<'H'
#!/usr/bin/env bash
run="$(basename "$5")"
if [ "${7:-}" = --editors ]; then
  cp "$5/REPORT.json" benchmarks/editors/REPORT.json
  printf '## This run\n\n| no | row |\n\n## The three\n\n| run | %s |\n\n## Opening\n\n| no | row |\n' "$run" >benchmarks/editors/REPORT.md
  exit 0
fi
cp "$5/REPORT.json" benchmarks/REPORT.json
echo "report of $run" >benchmarks/REPORT.md
printf '# App\n<!-- eq:bench-summary -->\n| run | %s |\n\n[a link](benchmarks/REPORT.md)\n<!-- /eq:bench-summary -->\n' "$run" >README.md
H
  cat >"$root/bin/gh" <<'G'
#!/usr/bin/env bash
printf '%s\n' "$@" >"$ASKED"
while [ $# -gt 0 ]; do if [ "$1" = --body-file ]; then cp "$2" "$ASKED.body"; fi; shift; done
G
  chmod +x "$root/bin/harness" "$root/bin/gh"
  export PATH="$root/bin:$PATH" EQ_BENCH_HARNESS="$root/bin/harness" ASKED="$root/asked" EQ_RUN_URL=https://example.test/runs/1
  export GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_SYSTEM=/dev/null

  # A repository with one commit on main, a remote, and the clone each job checks out.
  seed() {
    rm -rf "$root/origin" "$root/work"
    git init --quiet --bare --initial-branch=main "$root/origin"
    git clone --quiet "$root/origin" "$root/work" 2>/dev/null
    cd "$root/work"
    git switch --quiet --orphan main 2>/dev/null || true
    mkdir -p benchmarks/results
    echo '*.log' >.gitignore; echo '# App' >README.md; echo '{}' >benchmarks/REPORT.json; echo pending >benchmarks/REPORT.md; touch benchmarks/results/.keep
    mkdir -p benchmarks/editors/results; echo '{}' >benchmarks/editors/REPORT.json; echo pending >benchmarks/editors/REPORT.md; touch benchmarks/editors/results/.keep
    git add -A
    git -c user.name=t -c user.email=t@t commit --quiet -m seed
    git push --quiet origin main
  }

  seed
  check "no run is new" "$("$SELF" name)" ""
  written benchmarks/results "$run" 2026-01-02T03:04:05.1234567+00:00 true null
  check "a quick run is not published" "$("$SELF" name)" ""
  rm -r "benchmarks/results/$run"
  written benchmarks/results "$older" 2025-01-02T03:04:05.7654321+00:00 false null
  git add -A && git -c user.name=t -c user.email=t@t commit --quiet -m published
  check "a run the checkout brought is not new" "$("$SELF" name)" ""
  written benchmarks/results "$run" 2026-01-02T03:04:05.1234567+00:00 false null
  rm "benchmarks/results/$run/REPORT.json"
  check "a run with no report is not published" "$("$SELF" name)" ""
  written benchmarks/results "$run" 2026-01-02T03:04:05.1234567+00:00 false null
  check "the new run is named" "$("$SELF" name)" "$run"

  seed
  written "$root/artifact" "$run" 2026-01-02T03:04:05.1234567+00:00 false '"v1.2.3"'
  "$SELF" report "$root/artifact" "$run"
  echo stray >stray.txt; echo changed >>.gitignore
  "$SELF" open "$run" main
  check "the branch is named after the run" "$(git ls-remote --heads origin "docs/benchmark-run-$run" | wc -l | tr -d ' ')" 1
  check "the commit holds the run and what the writer wrote, and nothing else" "$(git show --name-only --format= HEAD | sort | tr '\n' ' ')" \
    "README.md benchmarks/REPORT.json benchmarks/REPORT.md benchmarks/results/$run/REPORT.json benchmarks/results/$run/rounds/round-01.json benchmarks/results/$run/run.json "
  check "the title names the release" "$(git log -1 --format=%s)" "📝 docs: the benchmark's run of v1.2.3 is published"
  check "the pull request goes to its base" "$(tr '\n' ' ' <"$ASKED" | grep -o -- '--base main --head [^ ]*')" "--base main --head docs/benchmark-run-$run"
  check "the body carries the writer's table" "$(grep -c "^| run | $run |" "$ASKED.body")" 1
  check "the body links the run" "$(grep -c 'https://example.test/runs/1' "$ASKED.body")" 1
  check "the body says how its checks start" "$(grep -c 'Approve workflows to run' "$ASKED.body")" 1
  check "main is as it was" "$(git ls-remote origin refs/heads/main | cut -f1)" "$(git rev-parse HEAD~1)"
  check "a run opens one pull request" "$("$SELF" open "$run" main >/dev/null 2>&1 && echo opened || echo refused)" refused

  seed
  written benchmarks/results "$run" 2026-01-02T03:04:05.1234567+00:00 false null
  written "$root/artifact" "$older" 2025-01-02T03:04:05.7654321+00:00 false null
  "$SELF" report "$root/artifact" "$older"
  check "an older run leaves the latest one's report" "$(cat benchmarks/REPORT.md)" "report of $run"
  check "and joins the history" "$([ -f "benchmarks/results/$older/run.json" ] && echo kept)" kept
  "$SELF" open "$older" main
  check "and its pull request says so" "$(grep -c 'A newer run is published' "$ASKED.body")" 1
  check "the title names the commit when no release was measured" "$(git log -1 --format=%s)" "📝 docs: the benchmark's run of commit 0a1b2c3d4 is published"

  seed
  written "$root/artifact" "$run" 2026-01-02T03:04:05.1234567+00:00 true null
  check "a quick run handed by name is refused" "$("$SELF" report "$root/artifact" "$run" >/dev/null 2>&1 && echo taken || echo refused)" refused
  check "a name that is a path is refused" "$("$SELF" open '../../x' main >/dev/null 2>&1 && echo taken || echo refused)" refused

  seed
  written benchmarks/results "$run" 2026-01-02T03:04:05.1234567+00:00 false null
  check "a run of the frameworks is none of the editors'" "$("$SELF" --editors name)" ""
  written benchmarks/editors/results "$older" 2025-01-02T03:04:05.7654321+00:00 false null
  check "the editors' run is named" "$("$SELF" --editors name)" "$older"
  seed
  written "$root/artifact" "$older" 2025-01-02T03:04:05.7654321+00:00 false '"v1.2.3"'
  "$SELF" --editors report "$root/artifact" "$older"
  "$SELF" --editors open "$older" main
  check "the editors' commit holds its run and its two files, and nothing else" "$(git show --name-only --format= HEAD | sort | tr '\n' ' ')" \
    "benchmarks/editors/REPORT.json benchmarks/editors/REPORT.md benchmarks/editors/results/$older/REPORT.json benchmarks/editors/results/$older/rounds/round-01.json benchmarks/editors/results/$older/run.json "
  check "its branch is its own" "$(git ls-remote --heads origin "docs/editors-run-$older" | wc -l | tr -d ' ')" 1
  check "its title says which benchmark" "$(git log -1 --format=%s)" "📝 docs: the code editors' benchmark's run of v1.2.3 is published"
  check "its body carries the table of the three, and no other" "$(grep '^|' "$ASKED.body")" "| run | $older |"

  cd /
  [ "$failures" = 0 ] || die "$failures case(s) failed"
  echo "every case holds"
}

case "${1:-}" in
  name) name ;;
  report) report "${2:?the folder of results}" "${3:?the run}" ;;
  open) open "${2:?the run}" "${3:?the base branch}" ;;
  --self-test) self_test ;;
  *) sed -n '2,20p' "$SELF" >&2; exit 64 ;;
esac
