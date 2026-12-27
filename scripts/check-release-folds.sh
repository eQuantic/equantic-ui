#!/usr/bin/env bash
# Runs the files a change writes for itself and a release folds (#1489) through what writes and folds
# them, in repositories of their own, and asserts what a change and a release ask of each:
#
#   scripts/public-api.sh          `update` against a stub `dotnet`, and `ship`
#   scripts/fold-runtime-budget.sh the served runtime's deltas folded into its base
#   scripts/fold-document-budget.sh the documents' deltas folded into each route's record (#2878)
#
# `update` rebuilds every project, and both folds run only at a release, so none of it ran anywhere a
# pull request could see before this did. CI's publish-packages job runs it on every pull request and
# on main, beside the check of the loop that publishes.
#
#   ./scripts/check-release-folds.sh
#
# The stub prints the diagnostics a build of the one project would, RS0016 against a source file and
# RS0017 against the file that declares the entry, as the warnings `update` asks for. It answers for the
# first round's build and is quiet after, which is a build whose surface settled, and it keeps the
# solution filter and the property it was handed, which say what `update` read (#2615).
# Where a case writes them in another language, it answers in that one unless it is asked for English.
set -uo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
failures=0

fail() {
  echo "FAIL: $*" >&2
  failures=$((failures + 1))
}

# A repository with one shipping project, on BRANCH, and the stub on PATH.
fixture() {
  local branch="$1"
  repo="$work/$2"
  rm -rf "$repo"
  mkdir -p "$repo/scripts" "$repo/src/eQuantic.UI.Probe" "$repo/stub"
  cp "$root/scripts/public-api.sh" "$repo/scripts/"
  api="$repo/src/eQuantic.UI.Probe"
  printf '<Project Sdk="Microsoft.NET.Sdk"></Project>\n' > "$api/eQuantic.UI.Probe.csproj"
  printf '#nullable enable\nProbe.Shipped -> int\nProbe.Kept -> int\n' > "$api/PublicAPI.Shipped.txt"
  printf '#nullable enable\nProbe.Root -> int\n' > "$api/PublicAPI.Unshipped.txt"
  : > "$repo/stub/calls"
  : > "$repo/stub/diagnostics"
  cat > "$repo/stub/dotnet" <<EOF
#!/usr/bin/env bash
calls=\$(wc -l < "$repo/stub/calls")
echo build >> "$repo/stub/calls"
for a in "\$@"; do
  case "\$a" in *.slnf) cp "\$a" "$repo/stub/filter" ;; -p:EqReadApiOf=*) echo "\${a#*=}" > "$repo/stub/read" ;; esac
done
[ "\$calls" -lt 1 ] || exit 0
said="$repo/stub/translated"
[ -f "\$said" ] && [ "\${DOTNET_CLI_UI_LANGUAGE:-}" != en ] || said="$repo/stub/diagnostics"
sed "s|@API@|$api|g" "\$said"
exit \$(cat "$repo/stub/exit" 2>/dev/null || echo 0)
EOF
  chmod +x "$repo/stub/dotnet"
  git -C "$repo" init -q
  git -C "$repo" checkout -q -b "$branch"
  git -C "$repo" add -A
  git -C "$repo" -c user.email=check@example.invalid -c user.name=check commit -q -m fixture
}

# A diagnostic the stub prints: RS0016 for ENTRY, or RS0017 for ENTRY declared in FILE.
added() { echo "@API@/Probe.cs(1,1): warning RS0016: Symbol '$1' is not part of the declared public API (https://example.invalid)" >> "$repo/stub/diagnostics"; }
gone() { echo "@API@/$2(2,1): warning RS0017: Symbol '$1' is part of the declared API, but is either not public or could not be found (https://example.invalid)" >> "$repo/stub/diagnostics"; }

update() { (cd "$repo" && PATH="$repo/stub:$PATH" "$@" ./scripts/public-api.sh update) > "$repo/out" 2>&1; }

lines() { grep -v '^#nullable enable$' "$1" 2>/dev/null | sort; }

# --- a change writes its own file ---------------------------------------------------------------

fixture feat/a-probe-grows grows
added 'Probe.Added -> int'
gone 'Probe.Shipped -> int' PublicAPI.Shipped.txt
gone 'Probe.Root -> int' PublicAPI.Unshipped.txt
update env || fail "update on a branch exited non-zero: $(tail -3 "$repo/out")"
own="$api/PublicAPI.Unshipped.feat-a-probe-grows.txt"
[ -f "$own" ] || fail "update wrote no PublicAPI.Unshipped.feat-a-probe-grows.txt, the file the branch names"
[ "$(lines "$own")" = "$(printf '%s\n' '*REMOVED*Probe.Shipped -> int' 'Probe.Added -> int' | sort)" ] \
  || fail "the change's file holds $(lines "$own" | tr '\n' '|'), not the addition and the retired shipped entry"
[ -z "$(lines "$api/PublicAPI.Unshipped.txt")" ] \
  || fail "the project's own Unshipped holds $(lines "$api/PublicAPI.Unshipped.txt" | tr '\n' '|'): nothing is written there, and the entry RS0017 named goes"

# --- an entry another change declared is declared once ------------------------------------------

fixture fix/a-probe-repeats repeats
printf '#nullable enable\nProbe.Added -> int\n' > "$api/PublicAPI.Unshipped.feat-other.txt"
printf '#nullable enable\nProbe.Leaving -> int\n' > "$api/PublicAPI.Unshipped.feat-leaving.txt"
added 'Probe.Added -> int'
gone 'Probe.Leaving -> int' PublicAPI.Unshipped.feat-leaving.txt
update env || fail "update exited non-zero: $(tail -3 "$repo/out")"
[ ! -f "$api/PublicAPI.Unshipped.fix-a-probe-repeats.txt" ] \
  || fail "an entry another change's file declares was declared again, which is RS0025"
[ -z "$(lines "$api/PublicAPI.Unshipped.feat-other.txt")" ] && fail "another change's entry was taken out of its file"
[ ! -f "$api/PublicAPI.Unshipped.feat-leaving.txt" ] \
  || fail "the entry RS0017 named in a change's file stayed, or the file it emptied did"

# --- no branch names no file --------------------------------------------------------------------

fixture main on-main
added 'Probe.Added -> int'
update env && fail "update on main wrote somewhere instead of refusing"
grep -q 'EQ_API_CHANGE' "$repo/out" || fail "the refusal on main does not name EQ_API_CHANGE, the way on"
update env EQ_API_CHANGE=chore/named-by-hand || fail "update with EQ_API_CHANGE exited non-zero: $(tail -3 "$repo/out")"
[ -f "$api/PublicAPI.Unshipped.chore-named-by-hand.txt" ] || fail "EQ_API_CHANGE did not name the change's file"

# --- update reads the projects the change touched, and says which ------------------------------

# A second project that ships, one that links a file of src/Shared, and one that ships nothing, on main;
# then the change's branch. Every case below edits files there and asks what `update` read.
scope_fixture() {
  fixture main "$1"
  mkdir -p "$repo/src/eQuantic.UI.Other" "$repo/src/eQuantic.UI.Links" "$repo/src/eQuantic.UI.Tool" "$repo/src/Shared"
  for name in Other Links; do
    printf '#nullable enable\n' > "$repo/src/eQuantic.UI.$name/PublicAPI.Shipped.txt"
    printf '#nullable enable\n' > "$repo/src/eQuantic.UI.$name/PublicAPI.Unshipped.txt"
  done
  printf '<Project Sdk="Microsoft.NET.Sdk"></Project>\n' > "$repo/src/eQuantic.UI.Other/eQuantic.UI.Other.csproj"
  printf '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><Compile Include="..\\Shared\\Rule.cs" /></ItemGroup></Project>\n' > "$repo/src/eQuantic.UI.Links/eQuantic.UI.Links.csproj"
  printf '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><IsPackable>false</IsPackable></PropertyGroup></Project>\n' > "$repo/src/eQuantic.UI.Tool/eQuantic.UI.Tool.csproj"
  echo '// rule' > "$repo/src/Shared/Rule.cs"
  echo '<Project />' > "$repo/Directory.Build.props"
  printf 'stub/\nout\n' > "$repo/.gitignore"
  git -C "$repo" add -A && git -C "$repo" -c user.email=check@example.invalid -c user.name=check commit -q -m "main"
  git -C "$repo" checkout -q -b feat/scoped
}
read_projects() { [ "$(cat "$repo/stub/read" 2>/dev/null)" = "$1" ] || fail "$2: update read $(cat "$repo/stub/read" 2>/dev/null || echo nothing), not $1"; }

scope_fixture scope-one
echo '// new' > "$api/New.cs"
update env || fail "a scoped update exited non-zero: $(tail -3 "$repo/out")"
read_projects '|eQuantic.UI.Probe|' "a new file in one project"
grep -q '"src\\\\eQuantic.UI.Probe\\\\eQuantic.UI.Probe.csproj"' "$repo/stub/filter" || fail "the filter does not name the project read: $(cat "$repo/stub/filter")"
grep -q 'eQuantic.UI.Other' "$repo/stub/filter" && fail "the filter names a project the change did not touch"
grep -q 'eQuantic.UI.Probe' "$repo/out" || fail "update does not say which projects it read"

scope_fixture scope-committed
echo '// new' > "$repo/src/eQuantic.UI.Other/New.cs"
git -C "$repo" add -A && git -C "$repo" -c user.email=check@example.invalid -c user.name=check commit -q -m "a change"
update env || fail "update after a commit exited non-zero: $(tail -3 "$repo/out")"
read_projects '|eQuantic.UI.Other|' "a committed file"

scope_fixture scope-moved
seq 1 40 | sed 's|^|// |' > "$repo/src/eQuantic.UI.Other/Moves.cs"
git -C "$repo" checkout -q main && git -C "$repo" add -A && git -C "$repo" -c user.email=check@example.invalid -c user.name=check commit -q -m "a type to move"
git -C "$repo" checkout -q -B feat/scoped main
git -C "$repo" mv src/eQuantic.UI.Other/Moves.cs src/eQuantic.UI.Probe/Moves.cs
update env || fail "update on a moved file exited non-zero: $(tail -3 "$repo/out")"
read_projects '|eQuantic.UI.Other|eQuantic.UI.Probe|' "a file that moved from one project to another"

scope_fixture scope-linked
echo '// changed' >> "$repo/src/Shared/Rule.cs"
update env || fail "update on a linked file exited non-zero: $(tail -3 "$repo/out")"
read_projects '|eQuantic.UI.Links|' "a file one project links from another folder"

for imported in Directory.Build.props .editorconfig global.json nuget.config; do
  scope_fixture scope-imported
  echo '<!-- changed -->' >> "$repo/$imported"
  update env || fail "update on $imported exited non-zero: $(tail -3 "$repo/out")"
  read_projects '|eQuantic.UI.Links|eQuantic.UI.Other|eQuantic.UI.Probe|' "$imported, which every project reads"
done

scope_fixture scope-no-main
echo '// new' > "$api/New.cs"
git -C "$repo" branch -q -D main
update env || fail "update with no main exited non-zero: $(tail -3 "$repo/out")"
read_projects '|eQuantic.UI.Links|eQuantic.UI.Other|eQuantic.UI.Probe|' "a repository with no main to compare with"

scope_fixture scope-none
echo '// a tool' > "$repo/src/eQuantic.UI.Tool/New.cs"
update env || fail "update with nothing to read exited non-zero: $(tail -3 "$repo/out")"
[ ! -s "$repo/stub/calls" ] || fail "update built something for a change that touches no declared API"
grep -q -- '--all' "$repo/out" || fail "update read nothing and does not name --all, the way to read every project"
(cd "$repo" && PATH="$repo/stub:$PATH" ./scripts/public-api.sh update --all) > "$repo/out" 2>&1 || fail "update --all exited non-zero: $(tail -3 "$repo/out")"
read_projects '|eQuantic.UI.Links|eQuantic.UI.Other|eQuantic.UI.Probe|' "--all"

# --- a build that fails fails update, and one this host cannot make does not --------------------

scope_fixture broken
echo '// new' > "$api/New.cs"; echo 1 > "$repo/stub/exit"
echo "@API@/New.cs(1,1): error CS1002: ; expected [@API@/eQuantic.UI.Probe.csproj]" >> "$repo/stub/diagnostics"
added 'Probe.Added -> int'
touch -t 202001010000 "$api/PublicAPI.Shipped.txt"
# Broken in every round: the stub answers each call.
sed -i.bak 's/^\[ "\$calls" -lt 1 \] || exit 0$//' "$repo/stub/dotnet"
update env && fail "update passed over a project that did not compile"
grep -q 'CS1002' "$repo/out" || fail "the failure does not carry the build's own words: $(tail -5 "$repo/out")"
grep -q 'eQuantic.UI.Probe.csproj' "$repo/out" || fail "the failure does not name the project"
[ -n "$(find "$api/PublicAPI.Shipped.txt" -newermt 2021-01-01)" ] \
  || fail "a run that stopped left the project up to date, so its next build would report nothing"

# Windows' dotnet ends a line with a carriage return, and the project is what the line ends with.
scope_fixture carriage
echo '// new' > "$api/New.cs"; echo 1 > "$repo/stub/exit"
printf '%s\r\n' "@API@/New.cs(1,1): error CS1002: ; expected [@API@/eQuantic.UI.Probe.csproj]" >> "$repo/stub/diagnostics"
sed -i.bak 's/^\[ "\$calls" -lt 1 \] || exit 0$//' "$repo/stub/dotnet"
update env && fail "update passed over a project that did not compile, on Windows' line endings"
grep -v 'error' "$repo/out" | grep -q 'eQuantic.UI.Probe.csproj' \
  || fail "the failure is not listed under its project on Windows' line endings: $(tail -8 "$repo/out")"

scope_fixture unnamed
echo '// new' > "$api/New.cs"; echo 1 > "$repo/stub/exit"
echo "error : PublicAPI.Shipped.txt is missing [@API@/eQuantic.UI.Probe.csproj]" >> "$repo/stub/diagnostics"
sed -i.bak 's/^\[ "\$calls" -lt 1 \] || exit 0$//' "$repo/stub/dotnet"
update env && fail "update passed over an error with no code"

# The analyzer's sentences are translated, and both parsers read the entry out of an English one. The stub speaks
# Portuguese unless it is asked for English, as a contributor's dotnet does.
scope_fixture translated
echo '// new' > "$api/New.cs"
added 'Probe.Added -> int'
sed "s/warning RS0016: Symbol '\(.*\)' is not part of the declared public API/warning RS0016: O símbolo '\1' não faz parte da API pública declarada/" \
  "$repo/stub/diagnostics" > "$repo/stub/translated"
update env -u DOTNET_CLI_UI_LANGUAGE || fail "update on a machine that speaks Portuguese exited non-zero: $(tail -3 "$repo/out")"
grep -qx 'Probe.Added -> int' "$api/PublicAPI.Unshipped.feat-scoped.txt" 2>/dev/null \
  || fail "update on a machine that speaks Portuguese declared nothing: $(tail -3 "$repo/out")"

# A sentence neither parser reads is a surface undeclared, and never a success.
scope_fixture unread
echo '// new' > "$api/New.cs"
echo "@API@/Probe.cs(1,1): warning RS0016: something this script does not read (https://example.invalid)" >> "$repo/stub/diagnostics"
sed -i.bak 's/^\[ "\$calls" -lt 1 \] || exit 0$//' "$repo/stub/dotnet"
update env && fail "update reported success while the build still said RS0016"
grep -q 'something this script does not read' "$repo/out" || fail "the refusal does not carry what the build said: $(tail -5 "$repo/out")"

scope_fixture platform
echo '// new' > "$api/New.cs"; echo 1 > "$repo/stub/exit"
echo "x.targets(1,1): error NETSDK1147: the workload is missing [@API@/eQuantic.UI.Probe.csproj]" >> "$repo/stub/diagnostics"
update env || fail "update failed over a project this host cannot build: $(tail -5 "$repo/out")"

# --- a release folds every file -----------------------------------------------------------------

fixture main ships
printf '#nullable enable\nProbe.Added -> int\n*REMOVED*Probe.Shipped -> int\n' > "$api/PublicAPI.Unshipped.feat-one.txt"
printf '#nullable enable\nProbe.Other -> int\n' > "$api/PublicAPI.Unshipped.fix-two.txt"
(cd "$repo" && ./scripts/public-api.sh ship) > "$repo/out" 2>&1 || fail "ship exited non-zero: $(tail -3 "$repo/out")"
[ "$(lines "$api/PublicAPI.Shipped.txt")" = "$(printf '%s\n' 'Probe.Added -> int' 'Probe.Kept -> int' 'Probe.Other -> int' 'Probe.Root -> int' | sort)" ] \
  || fail "Shipped holds $(lines "$api/PublicAPI.Shipped.txt" | tr '\n' '|') after the fold, not every file's entries less the retired one"
[ -z "$(lines "$api/PublicAPI.Unshipped.txt")" ] || fail "the project's own Unshipped was not emptied by the fold"
ls "$api"/PublicAPI.Unshipped.*.txt >/dev/null 2>&1 && fail "a change's file is still there after the fold"

# --- the runtime budget's deltas fold into its base ---------------------------------------------

budget_fixture() {
  repo="$work/$1"
  rm -rf "$repo"
  budgets="$repo/tests/eQuantic.UI.Server.Tests/Budgets"
  mkdir -p "$budgets/served-runtime" "$repo/docs"
  printf '<Project>\n  <PropertyGroup>\n    <Version>9.9.9-preview.1</Version>\n  </PropertyGroup>\n</Project>\n' > "$repo/Directory.Build.props"
  printf '# What each pull request added to the served runtime\n' > "$repo/docs/SERVED-RUNTIME-GROWTH.md"
  printf '{\n  "gzipBytes": 1000,\n  "measuredWith": "gzip, CompressionLevel.SmallestSize"\n}\n' > "$budgets/served-runtime.json"
  # Each delta added by a squash of its own, so the fold can name the pull request that added it.
  git -C "$repo" init -q && git -C "$repo" config user.email probe@example.invalid && git -C "$repo" config user.name probe
  git -C "$repo" add -A && git -C "$repo" commit -q -m "the base"
  printf '{ "deltaBytes": 30, "bought": "a component | with a pipe" }\n' > "$budgets/served-runtime/feat-a-grows.json"
  git -C "$repo" add -A && git -C "$repo" commit -q -m "feat: a component (#101)"
  printf '{ "deltaBytes": -10, "bought": "a smaller lowering" }\n' > "$budgets/served-runtime/fix-b-shrinks.json"
  git -C "$repo" add -A && git -C "$repo" commit -q -m "fix: a smaller lowering (#102)"
}

budget_fixture folds
"$root/scripts/fold-runtime-budget.sh" "$repo" > "$repo/out" 2>&1 || fail "the fold exited non-zero: $(tail -3 "$repo/out")"
grep -q '"gzipBytes": 1020,' "$budgets/served-runtime.json" \
  || fail "the base is $(grep gzipBytes "$budgets/served-runtime.json"), not 1000 plus both deltas"
grep -q '"measuredWith": "gzip, CompressionLevel.SmallestSize"' "$budgets/served-runtime.json" \
  || fail "the fold lost how the base is measured"
ls "$budgets"/served-runtime/*.json >/dev/null 2>&1 && fail "a delta is still there after the fold"
grep -q 'a component' "$repo/out" || fail "the fold did not print what each delta bought"
# Every delta is a row of the growth page, under the release's version, with the pull request that added it (#1922).
page="$repo/docs/SERVED-RUNTIME-GROWTH.md"
grep -q '^## The deltas 9.9.9-preview.1 folded$' "$page" || fail "the fold wrote no section of the release's deltas"
grep -qF '| `feat-a-grows` | #101 | +30 | a component \| with a pipe |' "$page" || fail "the growth delta's row is not $(grep feat-a-grows "$page")"
grep -qF '| `fix-b-shrinks` | #102 | -10 | a smaller lowering |' "$page" || fail "the shrink's row is not $(grep fix-b-shrinks "$page")"
[ "$(grep -c '^| `' "$page")" -eq 2 ] || fail "the page holds $(grep -c '^| `' "$page") delta rows, not one per delta"

budget_fixture refuses
printf '{ "deltaBytes": 5 }\n' > "$budgets/served-runtime/feat-c-says-nothing.json"
"$root/scripts/fold-runtime-budget.sh" "$repo" > "$repo/out" 2>&1 && fail "the fold took a delta that says nothing it bought"
grep -q '"gzipBytes": 1000,' "$budgets/served-runtime.json" || fail "a refused fold wrote the base anyway"
[ -f "$budgets/served-runtime/feat-a-grows.json" ] || fail "a refused fold removed a delta"
grep -q '^## The deltas' "$repo/docs/SERVED-RUNTIME-GROWTH.md" && fail "a refused fold wrote the growth page anyway"

# --- the documents' deltas fold into each route's record ----------------------------------------

documents_fixture() {
  repo="$work/$1"
  documents="$repo/tests/eQuantic.UI.Server.Tests/Budgets/documents"
  rm -rf "$repo"
  mkdir -p "$documents/changes"
  printf '{\n  "route": "/",\n  "bytes": 1000\n}\n' > "$documents/root.json"
  printf '{\n  "route": "/sheet",\n  "bytes": 5000\n}\n' > "$documents/sheet.json"
  printf '{\n  "route": "/new",\n  "bytes": 2743,\n  "holds": [\n    "feat-a-shell",\n    "feat-the-page"\n  ]\n}\n' > "$documents/new.json"
  printf '{ "deltaBytes": 743, "routes": { "/sheet": 800, "/gone": 9 }, "bought": "a shell that grew" }\n' > "$documents/changes/feat-a-shell.json"
  printf '{ "deltaBytes": 0, "routes": { "/sheet": -100 }, "bought": "a smaller sheet" }\n' > "$documents/changes/fix-a-sheet.json"
  printf '{ "deltaBytes": 5, "bought": "a tag" }\n' > "$documents/changes/fix-a-tag.json"
}

documents_fixture folds-documents
"$root/scripts/fold-document-budget.sh" "$repo" > "$repo/out" 2>&1 || fail "the documents' fold exited non-zero: $(tail -3 "$repo/out")"
[ "$(cat "$documents/root.json")" = "$(printf '{\n  "route": "/",\n  "bytes": 1748\n}')" ] \
  || fail "the record of / is $(cat "$documents/root.json"), not 1000 and what every route moved by"
[ "$(cat "$documents/sheet.json")" = "$(printf '{\n  "route": "/sheet",\n  "bytes": 5705\n}')" ] \
  || fail "the record of /sheet is $(cat "$documents/sheet.json"), not 5000 and what each change says of it"
[ "$(cat "$documents/new.json")" = "$(printf '{\n  "route": "/new",\n  "bytes": 2748\n}')" ] \
  || fail "the record of /new is $(cat "$documents/new.json"), not 2743 and the one delta it was not measured with"
[ "$(ls "$documents")" = "$(printf 'changes\nnew.json\nroot.json\nsheet.json')" ] || fail "the fold left $(ls "$documents" | tr '\n' ' ')"
ls "$documents"/changes/*.json >/dev/null 2>&1 && fail "a document's delta is still there after the fold"
grep -q 'a shell that grew' "$repo/out" || fail "the documents' fold did not print what each delta bought"

for wrong in '{ "deltaBytes": 5 }' '{ "routes": { "/": 5 }, "bought": "no first number" }' '{ "deltaBytes": 5, "routes": { "/": "5" }, "bought": "a route in words" }'; do
  documents_fixture refuses-documents
  printf '%s\n' "$wrong" > "$documents/changes/feat-z-is-no-delta.json"
  "$root/scripts/fold-document-budget.sh" "$repo" > "$repo/out" 2>&1 && fail "the documents' fold took $wrong"
  grep -q 'feat-z-is-no-delta.json is not a delta' "$repo/out" || fail "the documents' fold does not name the file it refuses for $wrong: $(tail -1 "$repo/out")"
  grep -q '"bytes": 1000' "$documents/root.json" || fail "a refused fold of $wrong wrote a record anyway"
  [ -f "$documents/changes/feat-a-shell.json" ] || fail "a refused fold of $wrong removed a delta"
done

if [ "$failures" -gt 0 ]; then
  echo "$failures check(s) failed." >&2
  exit 1
fi
echo "The declared API and both budgets are written per change and folded whole: every case holds."
