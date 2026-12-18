#!/usr/bin/env bash
# Clones the wiki the docs guards read (WikiDiagnosticsTests and its siblings in
# tests/eQuantic.UI.Web.Tests) beside this repository, at the wiki branch named like the branch the
# run is for when the wiki has one (#406, #2516).
#
# The guards compare a pull request's code with the wiki. Reading master for every run tied the two
# together when they cannot move together: a pull request that added a diagnostic failed its own
# guard until its rows were published, and once they were, every other pull request based on main
# failed the same guard from the other side until the first one merged. So a pull request that
# changes what the wiki must say carries its pages on a wiki branch named like its own branch, and
# CI reads that branch. Master moves when the pull request merges, and a run with no such branch (a
# pull request that changes no page, a push to main) reads master. A run dispatched on a branch reads
# that branch's, as its pull request's run does (#2516): a pull request that changes the Apple track asks
# for the macOS jobs that way, and they read master and failed the wiki guards its pull request passed.
#
#   scripts/checkout-wiki.sh <destination>   clone into <destination>, which must not exist
#   scripts/checkout-wiki.sh --self-test     prove every path against a local fixture wiki
#
# A merge queue's run (#1308) holds the code of every pull request between the target branch and its
# head, the ones queued ahead of it and its own group's, and their wiki branches reach master only
# after they merge, so it reads master with each one's wiki branch merged onto it, in the queue's
# order: the wiki as it will be once they merge. Those pull requests are read from the commits between
# the target branch's tip and the head through the API: a squash commit's subject ends with ` (#N)`, a
# merge commit's starts with `Merge pull request #N`, and the last one must be the pull request the
# queue's ref names, or the run fails instead of guessing. A fork's pull request is left out, as on a
# pull request's run, and two wiki branches that conflict fail the run.
#
# The branch is decided here, from the run's own facts, which each step passes through its
# environment as GitHub names them (ci.yml), never written into a command: a branch name is text
# someone else wrote, so it is only ever compared and passed as one argument.
# EQ_EVENT        the run's event (`github.event_name`)
# EQ_HEAD_REPO    a pull request's head repository, `owner/name`, compared with GITHUB_REPOSITORY
# EQ_HEAD_REF     a pull request's head branch (`github.head_ref`)
# EQ_REF          the run's ref (`github.ref`), whose branch a dispatched run reads
# EQ_QUEUE_HEAD   a merge group's head commit and its head ref
# EQ_QUEUE_REF    (`refs/heads/gh-readonly-queue/main/pr-<N>-<sha>`), empty outside a merge group.
#                 The pull requests behind them are asked of the API with `gh`, for GITHUB_REPOSITORY.
# EQ_WIKI_URL     the wiki's repository; the self-test points it at its fixture.
set -euo pipefail

readonly DEFAULT_URL="https://github.com/eQuantic/equantic-ui.wiki.git"

# True when the listing of the wiki's heads holds a branch of exactly this name. An exact name,
# compared in the shell: `git ls-remote <url> <pattern>` matches a pattern against the TAIL of a ref,
# so `some-change` would have found `fix/some-change`, and a `grep -q` that stops at the first match
# can fail its pipeline under pipefail and read master by mistake.
has_branch() {
  local heads=$1 name=$2 sha ref
  [ -n "$name" ] || return 1
  while IFS=$'\t' read -r sha ref; do
    ref=${ref%$'\r'} # a Windows runner's git may end its lines with a carriage return
    if [ "$ref" = "refs/heads/$name" ]; then return 0; fi
  done <<< "$heads"
  return 1
}

# Prints the branch of each "<repository><TAB><branch>" line whose repository is this one, so a
# fork's branch, whose name can repeat one of ours, is never read. Compared in the shell rather than
# inside a jq filter, where the repository's name would have to be written into the expression.
own_branches() {
  local repo=$1 owner branch
  while IFS=$'\t' read -r owner branch; do
    branch=${branch%$'\r'} # gh on a Windows runner may end its lines with a carriage return
    if [ "$owner" = "$repo" ] && [ -n "$branch" ]; then printf '%s\n' "$branch"; fi
  done
}

# The wiki branches a merge group's run reads, one a line, in the order they merge onto master.
#
# First those of the pull requests already on main whose wiki branch is still waiting: the queue
# merges a pull request on its own, and its wiki branch reaches master only when someone merges it,
# so a group that starts in between holds that code and would read master without its pages. They are
# read from the base branch's last hundred closed pull requests, one call, oldest merge first; a wiki
# branch merged into master already merges as nothing.
#
# Then those of the pull requests between the target branch's tip and the run's head, in the queue's
# order: the ones queued ahead of it that have not merged yet, then its own group's (#2442). The
# event's base is not the target's tip when the run's entry sits behind one that has not merged: it is
# that one's queue commit, so a range from it left out a pull request that is still open, and so in
# neither list. They are read from the commits: a squash commit's subject ends with ` (#N)`; with the
# merge method, only `Merge pull request #N` subjects count, since the range then also holds each pull
# request's own commits, whose subjects may cite an issue. The last one must be the pull request the
# queue's ref names, or the run fails instead of guessing. A pull request ahead that merges between the
# reading of the range and that of the merged list is named twice, and the checkout merges it once.
queue_branches() {
  local repo=${GITHUB_REPOSITORY:-} head=${EQ_QUEUE_HEAD:-} ref=${EQ_QUEUE_REF:-}
  if [ -z "$repo" ] || [ -z "$head" ]; then
    echo "::error::A merge group's run needs GITHUB_REPOSITORY and EQ_QUEUE_HEAD." >&2
    return 1
  fi

  local target="" named=""
  if [[ $ref =~ gh-readonly-queue/(.+)/pr-([0-9]+)-[0-9a-fA-F]+$ ]]; then
    target=${BASH_REMATCH[1]}
    named=${BASH_REMATCH[2]}
  else
    echo "::error::'$ref' is not a merge queue's ref." >&2
    return 1
  fi

  local subjects
  if ! subjects=$(gh api "repos/$repo/compare/$target...$head" --jq '.commits[].commit.message | split("\n")[0]'); then
    echo "::error::The commits between '$target' and the merge group's head could not be read ($head)." >&2
    return 1
  fi

  # One method for the whole group, as the queue has one. A squash group is one in which EVERY commit
  # ends with a pull request's ` (#N)`, read in order, even one whose title starts with "Merge pull
  # request". Otherwise it is a merge group, read by its `Merge pull request #N` commits, and its last
  # commit must be one: a pull request's own commits carry no number of their own, and one citing an
  # issue as `(#N)` is never read as a pull request. The macOS runner's bash is 3.2, so the arrays keep
  # their last element apart, with no negative index.
  local squashed=() merged=() last_merged="" every_squashed=yes final="" subject
  while IFS= read -r subject; do
    subject=${subject%$'\r'}
    [ -n "$subject" ] || continue
    final=$subject
    if [[ $subject =~ \(#([0-9]+)\)$ ]]; then
      squashed+=("${BASH_REMATCH[1]}")
    else
      every_squashed=""
    fi
    if [[ $subject =~ ^Merge\ pull\ request\ \#([0-9]+)\  ]]; then
      merged+=("${BASH_REMATCH[1]}")
      last_merged=${BASH_REMATCH[1]}
    fi
  done <<< "$subjects"
  local numbers=() last=""
  if [ -n "$final" ] && [ -n "$every_squashed" ]; then
    numbers=("${squashed[@]}")
    [[ $final =~ \(#([0-9]+)\)$ ]] && last=${BASH_REMATCH[1]}
  elif [[ $final =~ ^Merge\ pull\ request\ \#([0-9]+)\  ]]; then
    numbers=("${merged[@]}")
    last=$last_merged
  fi
  if [ -z "$last" ] || [ "$last" != "$named" ]; then
    echo "::error::The commits between '$target' and the merge group's head end with pull request '${last:-none}', and its ref names '$named'." >&2
    return 1
  fi

  local landed
  if ! landed=$(gh api "repos/$repo/pulls?state=closed&base=$target&sort=updated&direction=desc&per_page=100" \
    --jq '[.[] | select(.merged_at != null)] | sort_by(.merged_at) | .[] | [.head.repo.full_name // "", .head.ref] | @tsv'); then
    echo "::error::The pull requests already merged into '$target' could not be read." >&2
    return 1
  fi
  # A branch name an open pull request uses now is that pull request's, whatever a closed one under
  # the same name merged: its wiki branch waits for its own merge, and is never read for another's.
  local open
  if ! open=$(gh api "repos/$repo/pulls?state=open&base=$target&per_page=100" \
    --jq '.[] | [.head.repo.full_name // "", .head.ref] | @tsv'); then
    echo "::error::The pull requests open against '$target' could not be read." >&2
    return 1
  fi
  local opened branch
  opened=$'\n'$(own_branches "$repo" <<< "$open")$'\n'
  while IFS= read -r branch; do
    [ -n "$branch" ] || continue
    case "$opened" in *$'\n'"$branch"$'\n'*) continue ;; esac
    printf '%s\n' "$branch"
  done < <(own_branches "$repo" <<< "$landed")

  local number line
  for number in "${numbers[@]}"; do
    if ! line=$(gh api "repos/$repo/pulls/$number" --jq '[.head.repo.full_name // "", .head.ref] | @tsv'); then
      echo "::error::Pull request #$number of the merge group could not be read." >&2
      return 1
    fi
    own_branches "$repo" <<< "$line"
  done
}

# Clones the wiki into $1 for a merge group: its default branch, with each branch queue_branches names
# merged onto it in order, once. Nothing is left behind when it fails.
queue_checkout() {
  local destination=$1
  local url=${EQ_WIKI_URL:-$DEFAULT_URL}
  local branches heads

  branches=$(queue_branches) || return 1
  if ! heads=$(git ls-remote --heads "$url"); then
    echo "::error::The wiki's branches could not be listed at $url." >&2
    return 1
  fi
  # Nothing is left behind on any failure from here on: a clone that fails partway, or a
  # configuration that fails after it, removes the destination before it returns.
  #
  # The wiki's .gitattributes merges its Upgrading pages with the union driver (#2401), so two
  # branches that each append an entry under the next release's heading merge, each entry whole. In
  # git's default conflict style a union shares the blank line two entries end with, and the second
  # entry's heading meets the first one's last line; in the diff3 style each side is kept as it was
  # written. The style changes nothing else here: any other conflict still fails the run.
  if ! git clone --quiet -- "$url" "$destination" \
    || ! git -C "$destination" config user.name "eQuantic CI" \
    || ! git -C "$destination" config user.email "ci@equantic.invalid" \
    || ! git -C "$destination" config commit.gpgsign false \
    || ! git -C "$destination" config merge.conflictStyle diff3; then
    echo "::error::The wiki could not be cloned and prepared at $destination." >&2
    rm -rf "$destination"
    return 1
  fi

  local branch merged="" seen=$'\n' now home fetched
  home=$(git -C "$destination" rev-parse --abbrev-ref HEAD)
  while IFS= read -r branch; do
    has_branch "$heads" "$branch" || continue
    case "$seen" in *$'\n'"$branch"$'\n'*) continue ;; esac
    seen="$seen$branch"$'\n'
    if ! fetched=$(git -C "$destination" fetch --quiet origin "refs/heads/$branch" 2>&1); then
      # Listed, then gone (#1862). The step after a pull request lands merges its wiki branch into master and
      # deletes it, and it may do so between the listing above and this fetch: the pages are master's then, so
      # master is read again, and the run goes on. Only a branch that is still there and cannot be fetched fails.
      if now=$(git ls-remote --heads "$url") && ! has_branch "$now" "$branch" \
        && git -C "$destination" fetch --quiet origin "refs/heads/$home" \
        && git -C "$destination" merge --quiet --no-edit --no-ff FETCH_HEAD > /dev/null; then
        merged="$merged '$branch' (on $home since the listing)"
        continue
      fi
      [ -z "$fetched" ] || printf '%s\n' "$fetched" >&2
      echo "::error::The wiki branch '$branch' does not merge with master and the ones before it." >&2
      rm -rf "$destination"
      return 1
    fi
    if ! git -C "$destination" merge --quiet --no-edit --no-ff FETCH_HEAD > /dev/null; then
      echo "::error::The wiki branch '$branch' does not merge with master and the ones before it." >&2
      rm -rf "$destination"
      return 1
    fi
    merged="$merged '$branch'"
  done <<< "$branches"

  if [ -n "$merged" ]; then
    echo "A merge group: the wiki is read at its default branch with$merged merged onto it."
  else
    echo "A merge group with no wiki branch, so the wiki is read at its default branch."
  fi
  echo "Checked out: $(git -C "$destination" rev-parse --abbrev-ref HEAD) at $(git -C "$destination" rev-parse --short HEAD)."
}

# The wiki branch a run reads, named like the branch the run is for, or nothing for the default branch:
# - a pull request's run reads its head branch's, when the pull request is this repository's: a branch
#   name is unique here, and only here can anyone push a wiki branch, while a fork's branch can repeat
#   one of ours and would read another pull request's pages;
# - a run dispatched on a branch reads that branch's, as its pull request's run does (#2516). A dispatch
#   runs in this repository only, so no fork's branch reaches here; a dispatch on a tag reads none;
# - anything else, a push or a tag, reads none. A merge group reads as queue_checkout says.
wiki_branch() {
  case "${EQ_EVENT:-}" in
    pull_request)
      if [ -n "${GITHUB_REPOSITORY:-}" ] && [ "${EQ_HEAD_REPO:-}" = "$GITHUB_REPOSITORY" ]; then
        printf '%s' "${EQ_HEAD_REF:-}"
      fi
      ;;
    workflow_dispatch)
      case "${EQ_REF:-}" in
        refs/heads/?*) printf '%s' "${EQ_REF#refs/heads/}" ;;
      esac
      ;;
  esac
}

# Clones the wiki into $1, at the branch wiki_branch names when the wiki has a branch of exactly that
# name, and at its default branch otherwise, then says which one it read. A merge group reads it as
# queue_checkout says.
checkout() {
  local destination=$1
  if [ -n "${EQ_QUEUE_HEAD:-}" ]; then
    queue_checkout "$destination"
    return
  fi
  local url=${EQ_WIKI_URL:-$DEFAULT_URL}
  local branch heads
  branch=$(wiki_branch)

  # The listing decides which branch is read, so a wiki that cannot be listed fails here rather
  # than falling back: master would be the wrong pages for a pull request that carries its own.
  if ! heads=$(git ls-remote --heads "$url"); then
    echo "::error::The wiki's branches could not be listed at $url." >&2
    return 1
  fi

  if has_branch "$heads" "$branch"; then
    git clone --quiet --depth 1 --branch="$branch" -- "$url" "$destination" || return 1
    echo "The wiki is read at its branch '$branch', named like the branch this run is for."
  else
    git clone --quiet --depth 1 -- "$url" "$destination" || return 1
    if [ -n "$branch" ]; then
      echo "The wiki has no branch named '$branch', so it is read at its default branch."
    else
      echo "No branch of this repository's to read for this run (a push, a tag, a fork's pull request), so the wiki is read at its default branch."
    fi
  fi
  echo "Checked out: $(git -C "$destination" rev-parse --abbrev-ref HEAD) at $(git -C "$destination" rev-parse --short HEAD)."
}

# Builds a fixture wiki whose default branch and whose pull request branch hold different text in
# one page, and asserts which text each run reads: a run proves what it read by the page, not by an
# exit code. Each run is this script in a process of its own, as CI runs it: called as a function
# inside an `if`, bash would switch `set -e` off in it, and the test would run a different script.
self_test() {
  local self=${BASH_SOURCE[0]}
  local work
  work=$(mktemp -d)
  # shellcheck disable=SC2064 # expanded now, on purpose: $work is local to this function
  trap "rm -rf '$work'" EXIT

  local fixture="$work/wiki"
  git init --quiet "$fixture"
  git -C "$fixture" symbolic-ref HEAD refs/heads/master
  git -C "$fixture" config user.name "Self Test"
  git -C "$fixture" config user.email "self-test@example.invalid"
  git -C "$fixture" config commit.gpgsign false
  printf 'master\n' > "$fixture/Page.md"
  printf '## To 2\n\n- one\n\n### Old\n\nold text.\n\n---\n\n## To 1\n' > "$fixture/Upgrading.md"
  git -C "$fixture" add Page.md Upgrading.md
  git -C "$fixture" commit --quiet -m "the default branch"
  # Two pull requests that each add an entry under the next release's heading of Upgrading, at the same place,
  # on branches cut before the default branch's attributes marked the page union (#2401), as every wiki branch
  # open when that landed was: the attributes a merge reads are those of the branch it merges into.
  local entry
  for entry in one two; do
    git -C "$fixture" checkout --quiet -b "feat/entry-$entry"
    printf '## To 2\n\n- one\n- entry %s\n\n### Old\n\nold text.\n\n### Entry %s\n\n%s text.\n\n---\n\n## To 1\n' \
      "$entry" "$entry" "$entry" > "$fixture/Upgrading.md"
    git -C "$fixture" commit --quiet -am "an entry of Upgrading, $entry"
    git -C "$fixture" checkout --quiet master
  done
  printf 'Upgrading.md merge=union\n' > "$fixture/.gitattributes"
  git -C "$fixture" add .gitattributes
  git -C "$fixture" commit --quiet -m "the Upgrading page merges with the union driver"
  git -C "$fixture" checkout --quiet -b fix/some-change
  printf 'branch\n' > "$fixture/Page.md"
  git -C "$fixture" commit --quiet -am "a pull request's pages"
  git -C "$fixture" checkout --quiet master
  # Two more pull requests' pages, for a merge group: one that adds a page beside the first's, and one
  # that changes the first's line another way, which cannot merge with it.
  git -C "$fixture" checkout --quiet -b feat/second
  printf 'second\n' > "$fixture/Second.md"
  git -C "$fixture" add Second.md
  git -C "$fixture" commit --quiet -m "another pull request's page"
  git -C "$fixture" checkout --quiet master
  git -C "$fixture" checkout --quiet -b feat/conflict
  printf 'conflict\n' > "$fixture/Page.md"
  git -C "$fixture" commit --quiet -am "the same line, another way"
  git -C "$fixture" checkout --quiet master
  # And the pages of a pull request the queue already put on main, whose wiki branch nobody has merged yet.
  git -C "$fixture" checkout --quiet -b feat/landed
  printf 'landed\n' > "$fixture/Landed.md"
  git -C "$fixture" add Landed.md
  git -C "$fixture" commit --quiet -m "a merged pull request's page, waiting"
  git -C "$fixture" checkout --quiet master

  # `gh api` stands in with the answers each case writes, already as its --jq prints them, and refuses
  # a call for another repository or another range, so the arguments are checked too.
  mkdir -p "$work/stub"
  cat > "$work/stub/gh" <<'STUB'
#!/usr/bin/env bash
[ "$1" = api ] || exit 2
case "$2" in
  "repos/eQuantic/equantic-ui/compare/main...head1") cat "$EQ_STUB/subjects" ;;
  "repos/eQuantic/equantic-ui/pulls?state=closed&base=main&sort=updated&direction=desc&per_page=100") cat "$EQ_STUB/landed" ;;
  "repos/eQuantic/equantic-ui/pulls?state=open&base=main&per_page=100") cat "$EQ_STUB/open" ;;
  repos/eQuantic/equantic-ui/pulls/*) number=${2##*/}; [ -f "$EQ_STUB/pull-$number" ] || exit 1; cat "$EQ_STUB/pull-$number" ;;
  *) exit 1 ;;
esac
STUB
  chmod +x "$work/stub/gh"

  local failures=0 runs=0
  # Each run states every fact the branch is decided from, then the case's own: the job that runs this
  # self-test is itself a run with an event and a ref, which must not leak into the case.
  facts() {
    env EQ_WIKI_URL="file://$fixture" GITHUB_REPOSITORY=eQuantic/equantic-ui \
      EQ_EVENT= EQ_HEAD_REPO= EQ_HEAD_REF= EQ_REF= EQ_QUEUE_HEAD= EQ_QUEUE_REF= "$@"
  }
  expect() {
    local name=$1 want=$2 got
    shift 2
    runs=$((runs + 1))
    rm -rf "$work/out"
    if ! facts "$@" bash "$self" "$work/out" > /dev/null 2>&1; then
      echo "FAIL: $name: the checkout failed" >&2
      failures=$((failures + 1))
      return
    fi
    got=$(cat "$work/out/Page.md" 2> /dev/null) || got="(no page)"
    if [ "$got" = "$want" ]; then
      echo "ok: $name"
    else
      echo "FAIL: $name: read '$got', expected '$want'" >&2
      failures=$((failures + 1))
    fi
  }

  local ours=(EQ_EVENT=pull_request EQ_HEAD_REPO=eQuantic/equantic-ui)
  expect "a pull request with a wiki branch reads it" "branch" "${ours[@]}" EQ_HEAD_REF=fix/some-change
  expect "a pull request without one reads the default branch" "master" "${ours[@]}" EQ_HEAD_REF=feat/nothing-here
  expect "a name that is only the tail of a branch is not that branch" "master" "${ours[@]}" EQ_HEAD_REF=some-change
  expect "a name that is not a ref at all reads the default branch" "master" "${ours[@]}" 'EQ_HEAD_REF=$(touch pwned) `id` ;x'
  expect "a fork's pull request reads the default branch, though its branch is named like a wiki branch" "master" \
    EQ_EVENT=pull_request EQ_HEAD_REPO=someone/equantic-ui EQ_HEAD_REF=fix/some-change
  expect "a pull request whose head repository is gone reads the default branch" "master" \
    EQ_EVENT=pull_request EQ_HEAD_REF=fix/some-change
  expect "a run that names no repository reads the default branch" "master" \
    GITHUB_REPOSITORY= EQ_EVENT=pull_request EQ_HEAD_REF=fix/some-change
  # A run dispatched on a branch, as a pull request that changes the Apple track asks for its macOS jobs (#2516).
  expect "a run dispatched on a branch reads that branch's wiki branch" "branch" \
    EQ_EVENT=workflow_dispatch EQ_REF=refs/heads/fix/some-change
  expect "a run dispatched on a branch the wiki has none of reads the default branch" "master" \
    EQ_EVENT=workflow_dispatch EQ_REF=refs/heads/feat/nothing-here
  expect "a run dispatched on a tag reads the default branch, though the tag is named like a wiki branch" "master" \
    EQ_EVENT=workflow_dispatch EQ_REF=refs/tags/fix/some-change
  expect "a push reads the default branch, whatever its ref" "master" \
    EQ_EVENT=push EQ_REF=refs/heads/fix/some-change EQ_HEAD_REF=fix/some-change
  expect "a run outside any event reads the default branch" "master"

  # A merge group (#1308): the pull requests its commits name, each one's head from the API, after the
  # ones already merged whose wiki branch still waits. The pages read are asserted, a fork's branch is
  # never merged, and a failure leaves nothing behind.
  queue() {
    local name=$1 ref=$2 want_page=$3 want_second=${4:-} want_landed=${5:-"(no page)"}
    runs=$((runs + 1))
    rm -rf "$work/out"
    if ! PATH="${EQ_FAKE_GIT:+$EQ_FAKE_GIT:}$work/stub:$PATH" EQ_STUB="$work/answers" GITHUB_REPOSITORY="eQuantic/equantic-ui" \
      EQ_WIKI_URL="file://$fixture" EQ_QUEUE_HEAD=head1 EQ_QUEUE_REF="$ref" \
      bash "$self" "$work/out" > /dev/null 2>&1; then
      if [ "$want_page" = "(fails)" ] && [ ! -e "$work/out" ]; then
        echo "ok: $name"
      elif [ "$want_page" = "(fails)" ]; then
        echo "FAIL: $name: it failed and left a directory behind" >&2
        failures=$((failures + 1))
      else
        echo "FAIL: $name: the checkout failed" >&2
        failures=$((failures + 1))
      fi
      return
    fi
    if [ "$want_page" = "(fails)" ]; then
      echo "FAIL: $name: the checkout succeeded" >&2
      failures=$((failures + 1))
      return
    fi
    local page second landed
    page=$(cat "$work/out/Page.md" 2> /dev/null) || page="(no page)"
    second=$(cat "$work/out/Second.md" 2> /dev/null) || second="(no page)"
    landed=$(cat "$work/out/Landed.md" 2> /dev/null) || landed="(no page)"
    if [ "$page" = "$want_page" ] && [ "$second" = "$want_second" ] && [ "$landed" = "$want_landed" ]; then
      echo "ok: $name"
    else
      echo "FAIL: $name: read Page '$page', Second '$second' and Landed '$landed'," \
        "expected '$want_page', '$want_second' and '$want_landed'" >&2
      failures=$((failures + 1))
    fi
  }
  # The group's commits for the next case, and the pull requests already merged (none unless a case
  # says so); the answers about each pull request stay, as the API's would.
  answers() {
    mkdir -p "$work/answers"
    printf '%s\n' "$@" > "$work/answers/subjects"
    : > "$work/answers/landed"
    : > "$work/answers/open"
  }
  pull() { printf '%s\t%s\n' "$2" "$3" > "$work/answers/pull-$1"; }

  answers "🔧 chore: the first (#1)" "✨ feat: the second (#2)"
  pull 1 eQuantic/equantic-ui fix/some-change
  pull 2 eQuantic/equantic-ui feat/second
  queue "a merge group reads master with each pull request's pages merged" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "branch" "second"

  answers "🔧 chore: the first (#1)" "✨ feat: the fourth (#4)" "🐛 fix: the seventh (#7)"
  pull 4 someone/fork feat/second
  pull 7 eQuantic/equantic-ui '$(touch pwned) `id` ;x'
  queue "a fork's pull request in a group is not merged, and a name that is not a branch is not run" \
    "refs/heads/gh-readonly-queue/main/pr-7-abc123" "branch" "(no page)"

  answers "🐛 fix: an inner commit that cites an issue (#406)" "Merge pull request #2 from eQuantic/feat/second"
  queue "with the merge method, only the merge commits name the group's pull requests" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "master" "second"

  answers "✨ feat: the second (#2)"
  printf '%s\t%s\n' "eQuantic/equantic-ui" "feat/landed" "someone/fork" "feat/conflict" > "$work/answers/landed"
  queue "a pull request already merged, whose wiki branch waits, is read too, and a fork's is not" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "master" "second" "landed"

  answers "✨ feat: the eighth (#8)"
  printf '%s\t%s\r\n' "eQuantic/equantic-ui" "feat/second" > "$work/answers/pull-8"
  queue "a branch the API answers with a carriage return, as on Windows, is still the branch" \
    "refs/heads/gh-readonly-queue/main/pr-8-abc123" "master" "second"

  answers "🔧 chore: the first (#1)" "✨ feat: the second (#2)"
  queue "a group whose commits do not end with the pull request its ref names fails" \
    "refs/heads/gh-readonly-queue/main/pr-9-abc123" "(fails)"

  answers "🔧 chore: a commit no pull request wrote"
  queue "a group whose commits name no pull request fails" \
    "refs/heads/gh-readonly-queue/main/pr-1-abc123" "(fails)"

  answers "🔧 chore: the first (#1)" "🔧 chore: a commit no pull request wrote"
  queue "a group whose last commit names no pull request fails, though an earlier one names the ref's" \
    "refs/heads/gh-readonly-queue/main/pr-1-abc123" "(fails)"

  answers "🔧 chore: a squash with no number" "✨ feat: the second (#2)"
  queue "a squash group with a commit that names no pull request fails" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "(fails)"

  answers "✨ feat: the second (#2)"
  queue "a ref that is not a merge queue's fails" "refs/heads/main" "(fails)"

  answers "🔧 chore: the first (#1)" "Merge pull request #2 from someone/feat-second (#2)"
  queue "a squash whose title starts with 'Merge pull request' is still the group's squash" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "branch" "second"

  answers "✨ feat: the second (#2)"
  printf '%s\t%s\n' "eQuantic/equantic-ui" "feat/landed" > "$work/answers/landed"
  printf '%s\t%s\n' "eQuantic/equantic-ui" "feat/landed" > "$work/answers/open"
  queue "a merged pull request's branch name that an open one reuses is not read as landed" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "master" "second"

  # An entry queued behind a pull request that has not merged yet (#2442). The event's base is that pull
  # request's queue commit, and a range from it holds only the entry's own commit: the one ahead is open,
  # so no other answer names it either. The range from main's tip holds both. A pull request that is open
  # and not in the queue is not read.
  answers "🔧 chore: the first, ahead in the queue (#1)" "✨ feat: the second (#2)"
  pull 1 eQuantic/equantic-ui fix/some-change
  pull 2 eQuantic/equantic-ui feat/second
  printf '%s\t%s\n' "eQuantic/equantic-ui" "fix/some-change" "eQuantic/equantic-ui" "feat/second" \
    "eQuantic/equantic-ui" "feat/landed" > "$work/answers/open"
  queue "an entry queued behind a pull request that has not merged reads that one's pages too, and no other open one's" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "branch" "second"

  # The one ahead merges between the reading of the range and that of the merged pull requests: both name
  # its branch, and the run reads its pages and goes on.
  answers "🔧 chore: the first, ahead in the queue (#1)" "✨ feat: the second (#2)"
  printf '%s\t%s\n' "eQuantic/equantic-ui" "fix/some-change" > "$work/answers/landed"
  printf '%s\t%s\n' "eQuantic/equantic-ui" "feat/second" > "$work/answers/open"
  queue "a pull request ahead that merges between the two readings is named twice and read once" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "branch" "second"

  # A clone that succeeds and a configuration that fails after it leave nothing behind either.
  mkdir -p "$work/fakegit"
  printf '#!/usr/bin/env bash\n[ "$1" = -C ] && [ "$3" = config ] && exit 1\nexec "%s" "$@"\n' "$(command -v git)" > "$work/fakegit/git"
  chmod +x "$work/fakegit/git"
  answers "✨ feat: the second (#2)"
  EQ_FAKE_GIT="$work/fakegit" queue "a configuration that fails after the clone fails, and leaves nothing behind" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "(fails)"

  answers "🔧 chore: the first (#1)" "🐛 fix: the fifth (#5)"
  pull 5 eQuantic/equantic-ui feat/conflict
  queue "two wiki branches that conflict fail, and leave nothing behind" \
    "refs/heads/gh-readonly-queue/main/pr-5-abc123" "(fails)"

  # Two pull requests that each added an entry under Upgrading's next release (#2401), on branches older than the
  # attribute: the union driver the default branch's attributes name merges them, and each entry is kept whole,
  # its blank lines included, in the order the group merges them. Without the attribute they conflict and the run
  # fails; in git's default conflict style the second entry's heading meets the first one's last line, and the
  # page reads otherwise.
  answers "✨ feat: an entry (#10)" "✨ feat: another entry (#11)"
  pull 10 eQuantic/equantic-ui feat/entry-one
  pull 11 eQuantic/equantic-ui feat/entry-two
  queue "two wiki branches that each add an entry under Upgrading's next release merge" \
    "refs/heads/gh-readonly-queue/main/pr-11-abc123" "master" "(no page)"
  runs=$((runs + 1))
  local want_upgrading got_upgrading
  want_upgrading=$(printf '## To 2\n\n- one\n- entry one\n- entry two\n\n### Old\n\nold text.\n\n### Entry one\n\none text.\n\n### Entry two\n\ntwo text.\n\n---\n\n## To 1')
  got_upgrading=$(cat "$work/out/Upgrading.md" 2> /dev/null) || got_upgrading="(no page)"
  if [ "$got_upgrading" = "$want_upgrading" ]; then
    echo "ok: the two entries are on Upgrading whole, each under its blank line, in the group's order"
  else
    echo "FAIL: the two entries' merge read:" >&2
    printf '%s\n' "$got_upgrading" >&2
    failures=$((failures + 1))
  fi

  # A waiting branch the step after its pull request landed merged into master and deleted between the listing
  # and its fetch (#1862): a `git` that does exactly that on the first fetch of it stands in for the race. Its
  # pages are master's, so the run reads master again and goes on. The fixture is put back afterwards.
  local master_before landed_before
  master_before=$(git -C "$fixture" rev-parse master)
  landed_before=$(git -C "$fixture" rev-parse feat/landed)
  mkdir -p "$work/racegit"
  printf '#!/usr/bin/env bash\nif [ "$1" = -C ] && [ "$3" = fetch ] && [ "${!#}" = refs/heads/feat/landed ] && "%s" -C "%s" rev-parse --verify --quiet feat/landed > /dev/null; then\n  "%s" -C "%s" merge --quiet --no-edit --no-ff feat/landed > /dev/null && "%s" -C "%s" branch --quiet -D feat/landed\nfi\nexec "%s" "$@"\n' \
    "$(command -v git)" "$fixture" "$(command -v git)" "$fixture" "$(command -v git)" "$fixture" "$(command -v git)" > "$work/racegit/git"
  chmod +x "$work/racegit/git"
  answers "✨ feat: the second (#2)"
  printf '%s\t%s\n' "eQuantic/equantic-ui" "feat/landed" > "$work/answers/landed"
  EQ_FAKE_GIT="$work/racegit" queue "a waiting branch merged into master and deleted after the listing is read from master" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "master" "second" "landed"
  git -C "$fixture" reset --quiet --hard "$master_before"
  git -C "$fixture" branch --quiet -f feat/landed "$landed_before"

  # A waiting branch already merged into master and kept, as the step after its pull request lands may leave it:
  # its merge brings nothing, and the run goes on.
  git -C "$fixture" merge --quiet --no-edit --no-ff feat/landed > /dev/null
  answers "✨ feat: the second (#2)"
  printf '%s\t%s\n' "eQuantic/equantic-ui" "feat/landed" > "$work/answers/landed"
  queue "a waiting branch master already holds merges as nothing" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "master" "second" "landed"
  git -C "$fixture" reset --quiet --hard "$master_before"

  # And a branch that is still there but cannot be fetched still fails: only a branch gone from the wiki is
  # read as merged already.
  mkdir -p "$work/stuckgit"
  printf '#!/usr/bin/env bash\nif [ "$1" = -C ] && [ "$3" = fetch ] && [ "${!#}" = refs/heads/feat/second ]; then exit 1; fi\nexec "%s" "$@"\n' \
    "$(command -v git)" > "$work/stuckgit/git"
  chmod +x "$work/stuckgit/git"
  answers "✨ feat: the second (#2)"
  EQ_FAKE_GIT="$work/stuckgit" queue "a branch still in the wiki that cannot be fetched fails, and leaves nothing behind" \
    "refs/heads/gh-readonly-queue/main/pr-2-abc123" "(fails)"

  # A wiki that cannot be reached fails, and leaves nothing behind that a guard could read as master.
  runs=$((runs + 1))
  if facts "${ours[@]}" EQ_HEAD_REF=fix/some-change EQ_WIKI_URL="file://$work/absent" bash "$self" "$work/none" > /dev/null 2>&1; then
    echo "FAIL: an unreachable wiki was checked out" >&2
    failures=$((failures + 1))
  elif [ -e "$work/none" ]; then
    echo "FAIL: an unreachable wiki left a directory behind" >&2
    failures=$((failures + 1))
  else
    echo "ok: an unreachable wiki fails, and leaves nothing behind"
  fi

  # A wiki whose branches cannot be listed fails even when it could be cloned: reading master then
  # would be the wrong pages for a pull request that carries its own. A `git` that refuses only
  # `ls-remote` stands in for a listing that fails while the clone would work.
  runs=$((runs + 1))
  local real_git
  real_git=$(command -v git)
  mkdir -p "$work/bin"
  printf '#!/usr/bin/env bash\n[ "$1" = ls-remote ] && exit 128\nexec "%s" "$@"\n' "$real_git" > "$work/bin/git"
  chmod +x "$work/bin/git"
  if PATH="$work/bin:$PATH" facts "${ours[@]}" EQ_HEAD_REF=fix/some-change bash "$self" "$work/unlisted" > /dev/null 2>&1; then
    echo "FAIL: a wiki whose branches could not be listed was read at its default branch" >&2
    failures=$((failures + 1))
  elif [ -e "$work/unlisted" ]; then
    echo "FAIL: a wiki whose branches could not be listed left a directory behind" >&2
    failures=$((failures + 1))
  else
    echo "ok: a wiki whose branches cannot be listed fails, even when it could be cloned"
  fi

  # Every step that checks the wiki out for the guards passes each fact the branch is decided from, as
  # GitHub names it: a step that lost one reads the default branch on the runs that fact decides, as a
  # dispatched run did before it had any (#2516). Read from the workflow as written.
  runs=$((runs + 1))
  local workflow report
  workflow="$(cd "$(dirname "$self")/.." && pwd)/.github/workflows/ci.yml"
  report=$(awk '
    BEGIN {
      n = split("EQ_EVENT: ${{ github.event_name }}|EQ_HEAD_REPO: ${{ github.event.pull_request.head.repo.full_name }}|EQ_HEAD_REF: ${{ github.head_ref }}|EQ_REF: ${{ github.ref }}", want, "|")
    }
    # A step starts at its list item, whatever its first key: a step that does not open with `name:`
    # must not read the facts of the one before it.
    /^[[:space:]]*- [A-Za-z_-]+:/ { delete seen; step = $0; sub(/^[[:space:]]*- /, "", step) }
    { line = $0; sub(/^[[:space:]]+/, "", line); sub(/[[:space:]]+$/, "", line); seen[line] = 1 }
    # Every line that runs the checkout with a destination, however the step writes it (a `run: |`
    # block, `bash scripts/...`), and never a comment that names it.
    !/^[[:space:]]*#/ && /checkout-wiki\.sh[[:space:]]+[^-[:space:]]/ {
      steps++
      for (i = 1; i <= n; i++) if (!(want[i] in seen)) print "the step `" step "` (line " NR ") does not pass `" want[i] "`"
    }
    END { print "steps " steps + 0 }
  ' "$workflow")
  local counted missing
  counted=$(printf '%s\n' "$report" | tail -n 1)
  missing=$(printf '%s\n' "$report" | sed '$d')
  if [ "$counted" = "steps 0" ]; then
    echo "FAIL: no step of $workflow checks the wiki out" >&2
    failures=$((failures + 1))
  elif [ -n "$missing" ]; then
    printf '%s\n' "$missing" | sed 's/^/FAIL: /' >&2
    failures=$((failures + 1))
  else
    echo "ok: every step that checks the wiki out passes the run's facts (${counted#steps } steps)"
  fi

  # The branch name above was never run: nothing it names exists.
  runs=$((runs + 1))
  if [ -e pwned ] || [ -e "$work/pwned" ]; then
    echo "FAIL: a branch name was executed" >&2
    failures=$((failures + 1))
  else
    echo "ok: a branch name is never executed"
  fi

  if [ "$failures" -ne 0 ]; then
    echo "::error::The wiki checkout's self-test failed $failures of $runs checks." >&2
    return 1
  fi
  echo "The wiki checkout's self-test passed all $runs checks."
}

case "${1:-}" in
  --self-test) self_test ;;
  "" | -*) echo "usage: $0 <destination> | --self-test" >&2; exit 2 ;;
  *) checkout "$1" ;;
esac
