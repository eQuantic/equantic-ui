#!/usr/bin/env bash
# The declared public API (#242): one entry point for the two things anyone ever does to it.
#
#   ./scripts/public-api.sh update         after changing a public signature — writes what changed
#   ./scripts/public-api.sh update --all   the same, reading every project and not the change's alone
#   ./scripts/public-api.sh ship           at a release — folds Unshipped into Shipped
#
# WHAT `update` READS (#2615): the projects the change touched, each compiled once a round, in one build.
# It used to rebuild every project one after another, twice a round, and `-t:Rebuild` rebuilds a project's
# references too: 836 project builds for a change to one, with the host's build lock held all along.
#
# A FILE PER CHANGE (#1489). `update` writes into PublicAPI.Unshipped.<branch>.txt beside each
# project, named by the whole branch with its `/` as `-`, never into the project's own Unshipped:
# every change used to append to that one file, so any two pull requests that each added a public
# member conflicted there, and the merge queue ejected one of them. The analyzer reads every file
# whose name starts with PublicAPI.Unshipped, and `ship` folds them all, as fold-ledger.sh folds
# docs/ledger/. On main or a detached HEAD there is no branch to name the file, so `update` refuses
# unless EQ_API_CHANGE names it.
#
# WHY A SCRIPT AT ALL, when the analyzer ships a code fix: `dotnet format` applies the ADDITION
# (RS0016) and not the REMOVAL. Measured on a clean compile — "Formatted 0 of 158 files" — because
# RS0017 is reported against the .txt file rather than against any C#, so there is no document for
# the fixer to rewrite. The analyzer's own convention for a removal is to LEAVE the line in Shipped
# and add `*REMOVED*<entry>` to Unshipped, which is what the second half below does.
#
# The release notes' list of breaks is then the build's: the `*REMOVED*` lines a release folds in,
# plus the diff of the Shipped files between two tags.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"

# Every project the analyzer covers, DERIVED the same way Directory.Build.targets derives it — a
# project that ships an assembly packs and includes its build output. Listing them here instead
# would be a second place the rule lives, and the two would drift.
projects() {
    for csproj in src/*/[!.]*.csproj; do
        # An unmatched glob is the literal pattern, and every caller would then act on a path that
        # does not exist — creating "src/*/PublicAPI.Shipped.txt" rather than reporting nothing.
        [ -f "$csproj" ] || continue
        grep -q "<IsPackable>false</IsPackable>" "$csproj" && continue
        grep -q "<IncludeBuildOutput>false</IncludeBuildOutput>" "$csproj" && continue
        printf '%s\n' "$csproj"
    done
}

# The path a diagnostic names, as THIS bash names it. MSBuild prints a file the way its host does, and on
# Windows that is C:\projects\..., while Git for Windows' bash and $ROOT say /c/projects/...: both parsers
# below took the project apart by `/`, found none, and `update` declared nothing and said it succeeded
# (#2186). cygpath is the conversion Git for Windows ships; where there is none, the path already is this
# shell's.
unix_path() {
    if command -v cygpath >/dev/null 2>&1; then cygpath -u "$1"; else printf '%s' "$1"; fi
}

usage() {
    echo "usage: $0 {update [--all]|ship}" >&2
    exit 2
}

# Every file the change touched, against where its branch left main: committed, staged, edited and new. A file that
# moved is listed where it was too (--no-renames), since the project it left is the one whose surface shrank.
# Fails where there is nothing to compare, no main or a checkout that is main itself, and `update` then
# reads every project.
changed_files() {
    local base ref
    case "$(git rev-parse --abbrev-ref HEAD 2>/dev/null)" in ""|main) return 1 ;; esac
    for ref in origin/main main; do
        base="$(git merge-base HEAD "$ref" 2>/dev/null)" && break
        base=""
    done
    [ -n "$base" ] || return 1
    git -c core.quotePath=false diff --no-renames --name-only "$base" || return 1
    git -c core.quotePath=false ls-files --others --exclude-standard
}

# THE PROJECTS `update` READS, one csproj a line: those whose folder holds a changed file, and those that
# link one from another folder (`<Compile Include="../Shared/X.cs">`). A file every project imports (the
# root's Directory.Build.*, its .editorconfig, the SDK global.json pins) changes how all of them compile,
# so it widens this to every project. A project whose surface moves with no file of its own changed (a type
# it exposes moved to another namespace) is outside it, and says so itself: its next build, and CI's, fail
# with RS0016. `--all` reads it.
touched_projects() {
    local files csproj name file links
    if [ "$1" = all ] || ! files="$(changed_files)"; then
        projects
        return
    fi
    # Read from a here-string and never a pipe: `grep -q` leaves at its first match, and under pipefail the
    # writer it leaves behind would turn a match into a miss.
    if grep -Eq '^(Directory\.[^/]*|\.editorconfig|global\.json|nuget\.config)$' <<< "$files"; then
        projects
        return
    fi
    for csproj in $(projects); do
        name="$(dirname "$csproj")"
        if grep -Fq -- "$name/" <<< "$files"; then
            printf '%s\n' "$csproj"
            continue
        fi
        links="$(tr '\\' '/' < "$csproj")"
        while IFS= read -r file; do
            case "$file" in src/*) ;; *) continue ;; esac
            if grep -Fq -- "Include=\"../${file#src/}\"" <<< "$links"; then
                printf '%s\n' "$csproj"
                break
            fi
        done <<< "$files"
    done
}

# The name of the change's own file: the branch, whole and with its `/` as `-`, so two branches never
# share one (`feat/a-x` and `fix/a-x` are two files). EQ_API_CHANGE names it where no branch does.
change_name() {
    local name="${EQ_API_CHANGE:-}"
    if [ -z "$name" ]; then
        name="$(git rev-parse --abbrev-ref HEAD 2>/dev/null || true)"
        case "$name" in
            ""|HEAD|main)
                echo "update writes into the change's own PublicAPI.Unshipped.<name>.txt, and ${name:-this checkout} names no change." >&2
                echo "Run it on the change's branch, or name the change: EQ_API_CHANGE=<name> $0 update" >&2
                return 1 ;;
        esac
    fi
    name="${name//\//-}"
    if ! printf '%s' "$name" | grep -Eq '^[A-Za-z0-9][A-Za-z0-9._-]*$'; then
        echo "The change's name \"$name\" is not a file name a build reads back: use letters, digits, '.', '-' and '_'." >&2
        return 1
    fi
    printf '%s' "$name"
}

# The change's file in a project's folder, created with the header the analyzer expects.
change_file() {
    local file="$1/PublicAPI.Unshipped.$CHANGE.txt"
    [ -f "$file" ] || printf '#nullable enable\n' > "$file"
    printf '%s' "$file"
}

# Every Unshipped file of a project's folder: its own and each change's.
unshipped_files() {
    local file
    for file in "$1"/PublicAPI.Unshipped.txt "$1"/PublicAPI.Unshipped.*.txt; do
        [ -f "$file" ] && printf '%s\n' "$file"
    done
}

# Whether ENTRY (exactly) is a line of any Unshipped file of the folder.
declared_unshipped() {
    local dir="$1" entry="$2" file
    while IFS= read -r file; do
        grep -Fxq -- "$entry" "$file" && return 0
    done < <(unshipped_files "$dir")
    return 1
}

# A change's file that holds nothing but its header declares nothing, so it goes.
remove_empty_change_files() {
    local csproj dir file
    for csproj in $(projects); do
        dir="$(dirname "$csproj")"
        for file in "$dir"/PublicAPI.Unshipped.*.txt; do
            [ -f "$file" ] || continue
            grep -qvxE '#nullable enable|[[:space:]]*' "$file" && continue
            rm -f "$file"
            echo "  removed ${file#"$ROOT"/}: it declares nothing"
        done
    done
}

# WHAT APPEARED: RS0016 names a signature that is not declared, and the entry it wants is quoted in
# the message — so the entry is read from the build rather than written by the analyzer's own fix.
#
# `dotnet format analyzers --diagnostics RS0016` is the obvious tool and it does not work here,
# measured twice: with any RS0017 outstanding it writes NOTHING (eQuantic.UI.Web, 204 additions and
# 68 removals pending, wrote 0 entries; with the declared file emptied so no removal could be
# reported, the same command wrote 893), and with the declared file POPULATED it writes nothing
# either — Primitives, 142 additions outstanding and no removals, wrote 0 across three passes.
# Seeding an empty file is the one case it serves, which is why it seeded the .55 surface and does
# not maintain it.
#
# Reading both directions out of the build instead means ONE mechanism and one parser, and neither
# half can drift from what the compiler actually said.
declare_new_entries() {
    local line path entry dir shipped declared=0
    while IFS= read -r line; do
        path="$(unix_path "${line%%(*}")"
        entry="${line#* RS0016: Symbol \'}"
        entry="${entry%%\' is not part of*}"
        [ -n "$entry" ] || continue

        # RS0016 is reported against the SOURCE file, so the project is the src/<Name> it sits in.
        dir="$ROOT/$(printf '%s' "${path#"$ROOT"/}" | cut -d/ -f1,2)"
        shipped="$dir/PublicAPI.Shipped.txt"
        if ! [ -f "$shipped" ] || ! [ -f "$dir/PublicAPI.Unshipped.txt" ]; then
            printf 'RS0016 %s: %s\n' "$path" "$entry" >> "$UNPLACED"
            continue
        fi

        # Declared once, across every file: an entry two files hold is RS0025.
        grep -Fxq -- "$entry" "$shipped" && continue
        declared_unshipped "$dir" "$entry" && continue
        printf '%s\n' "$entry" >> "$(change_file "$dir")"
        declared=$((declared + 1))
    done < <(grep -E "(error|warning) RS0016: Symbol '" "$BUILD" | sort -u)
    echo "  $declared entries declared"
}

# WHAT WENT: RS0017 names an entry that is declared and no longer exists. A SHIPPED entry is
# retired with a `*REMOVED*` line in Unshipped, so the release can still list it; an UNSHIPPED one
# never shipped, so it simply goes.
#
# The diagnostic is reported against the .txt FILE, so the entry is retired in the file it NAMES, never
# in the project being built: measured, a build of eQuantic.UI.Web reported sixty-four removals, every
# one of them Primitives'.
retire_missing_entries() {
    local line path entry dir retired=0
    while IFS= read -r line; do
        path="$(unix_path "${line%%(*}")"
        entry="${line#* RS0017: Symbol \'}"
        entry="${entry%%\' is part of*}"
        [ -n "$entry" ] || continue
        if ! [ -f "$path" ]; then
            printf 'RS0017 %s: %s\n' "$path" "$entry" >> "$UNPLACED"
            continue
        fi

        # The diagnostic names the FILE that declares the entry: Shipped, the project's own
        # Unshipped, or a change's. Told apart by the file's NAME: read by comparing the whole path to
        # the Shipped file's, a path this bash did not write (C:\..., before unix_path) matched no Shipped
        # file, and a shipped entry was dropped from Shipped as if it had never shipped, so the release
        # notes lost the break (#2186). A name that is neither is placed nowhere, and said.
        dir="$(dirname "$path")"
        case "${path##*/}" in
            PublicAPI.Shipped.txt)
                grep -Fxq -- "$entry" "$path" || continue
                declared_unshipped "$dir" "*REMOVED*$entry" \
                    || printf '*REMOVED*%s\n' "$entry" >> "$(change_file "$dir")"
                echo "  retired (shipped)   ${dir##*/}: $entry"
                retired=$((retired + 1)) ;;
            PublicAPI.Unshipped*.txt)
                grep -Fxq -- "$entry" "$path" || continue
                grep -Fxv -- "$entry" "$path" > "$path.tmp" && mv "$path.tmp" "$path"
                echo "  dropped (unshipped) ${dir##*/}/${path##*/}: $entry"
                retired=$((retired + 1)) ;;
            *)
                printf 'RS0017 %s: %s\n' "$path" "$entry" >> "$UNPLACED" ;;
        esac
    done < <(grep -E "(error|warning) RS0017: Symbol '" "$BUILD" | sort -u)
    echo "  $retired entries retired"
}

# THE MACHINE CANNOT BUILD IT, or the build is broken, and the two are not the same. A project whose
# restore or compile dies before the analyzer runs emits no RS diagnostic at all, so both parsers
# read silence and `update` reported success over an API change nobody declared.
#
# The one legitimate silence is a target this HOST cannot build: Shell.iOS wants the iOS workload
# (NETSDK1178) and Shell.Android the Android SDK (XA5300), and neither exists off macOS. Those are
# named, and their surfaces come from CI instead. Every other failure is a failure: it is reported
# with the build's own last words and `update` exits non-zero rather than declaring a surface it
# never saw.
# THE ONLY ERRORS A FAILED BUILD MAY CARRY. RS0016 and RS0017 are the two this script reads, so a
# build reporting them did the job it was asked to do. The four platform codes say this HOST cannot
# build that target at all — Shell.iOS wants the iOS workload, Shell.Android the Android SDK — and
# their surfaces come from CI instead.
#
# EVERY code must be on this list, not merely one of them: "contains an RS00 error" was the first
# attempt and it let RS0026, RS0027, RS0041 — real analyzer findings that neither parser reads —
# stand in for a build that did its job, and a compile error riding beside an RS0016 would have
# gone the same way.
EXPECTED_ERROR='^(RS0016|RS0017|NETSDK1147|NETSDK1178|NETSDK1100|XA5300)$'
WORK="$(mktemp -d)"
UNEXPLAINED="$WORK/unexplained"
# What the round's build printed.
BUILD="$WORK/build"
# A diagnostic neither parser could place in a project: the build said the surface moved, and nothing was
# written for it. It fails `update`, which once reported success over fifteen of them (#2186).
UNPLACED="$WORK/unplaced"
trap leave_nothing_unsaid EXIT

# ONE BUILD A ROUND, of the projects read and what they reference, into $BUILD, which both parsers read.
#
# A solution filter, so MSBuild builds them together, each project once, and goes on past one that fails.
# EqReadApiOf names the projects read: Directory.Build.targets compiles those again even when they are up
# to date, since no analyzer runs in one that is not compiled, and leaves RS0016 and RS0017 warnings there.
# As errors, a project whose surface moved built no assembly, so nothing that references it was read until
# the next round.
#
# In English, whatever the contributor's machine speaks: the analyzer's messages are translated, and both
# parsers read the entry out of the sentence around it.
build_the_projects_read() {
    local csproj names="|" list="" status line code project
    for csproj in $READ; do
        names="$names$(basename "$csproj" .csproj)|"
        list="$list${list:+,}\"$(printf '%s' "$csproj" | sed 's#/#\\\\#g')\""
    done
    printf '{"solution":{"path":"%s","projects":[%s]}}\n' "$(host_path "$ROOT/eQuantic.UI.sln" | sed 's#\\#\\\\#g')" "$list" > "$WORK/read.slnf"
    DOTNET_CLI_UI_LANGUAGE=en dotnet build "$(host_path "$WORK/read.slnf")" --nologo -v quiet "-p:EqReadApiOf=$names" > "$BUILD" 2>&1 && status=0 || status=$?
    [ "$status" -eq 0 ] && return 0

    # Every error is read, and one this script does not expect is the build's own failure, under the project
    # it names at the end of its line. A diagnostic id is not always shouted (xUnit2013 is one), and an
    # MSBuild <Error> with no Code prints "error :", which is what this repository's own missing-declaration
    # check emits: a line that cannot be classified is unexplained too.
    local said=0
    while IFS= read -r line; do
        said=1
        line="${line%$'\r'}" # Windows' dotnet ends its lines with one
        code="$(printf '%s' "$line" | sed -nE 's/.*error ([A-Za-z]+[0-9]+).*/\1/p')"
        grep -qiE "$EXPECTED_ERROR" <<< "$code" && continue
        project="$(printf '%s' "$line" | sed -nE 's/.*\[([^][]*)\]$/\1/p')"
        printf '%s\n      %s\n' "${project:-the build}" "$(printf '%s' "$line" | grep -oE 'error.*')" >> "$UNEXPLAINED"
    done < <(grep -E '(^|[ :])error( [A-Za-z]+[0-9]+)? ?:' "$BUILD" | sort -u)
    [ "$said" -eq 1 ] || { echo "the build failed and named no error:"; tail -5 "$BUILD" | sed 's/^/      /'; } >> "$UNEXPLAINED"
}

# A path of this bash as the host's dotnet reads it, the other way from unix_path.
host_path() {
    if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else printf '%s' "$1"; fi
}

# A run that stops before the surface settles, by itself or interrupted, leaves projects built with what is undeclared as a warning, and
# up to date: their next build would compile nothing and report nothing. Their declaration files are marked
# as changed, so it compiles them again and fails as it should.
leave_nothing_unsaid() {
    local csproj
    if [ -n "${READ:-}" ] && [ "${SETTLED:-0}" -eq 0 ]; then
        for csproj in $READ; do touch -c "$(dirname "$csproj")/PublicAPI.Shipped.txt"; done
    fi
    rm -rf "$WORK"
}

# Read when the rounds end: a project reported here was never analysed, so whatever its
# public surface did this run is undeclared and unnoticed.
report_unexplained_failures() {
    [ -s "$UNEXPLAINED" ] || return 0
    echo >&2
    echo "These projects did not build, and not for a reason this host explains:" >&2
    awk '!seen[$0]++' "$UNEXPLAINED" >&2
    echo >&2
    echo "Their public API is undeclared rather than unchanged: either the analyzer never ran," >&2
    echo "or it said something this script does not read. Neither is an unchanged surface." >&2
    echo "Fix the build and run update again." >&2
    return 1
}

# Read after the rounds: an entry the build reported and no file received is a surface undeclared, and
# "declared what changed" over it is the one success this script must never report.
report_unplaced_diagnostics() {
    [ -s "$UNPLACED" ] || return 0
    echo >&2
    echo "The build reported these, and this script declared nothing for them:" >&2
    sort -u "$UNPLACED" >&2
    echo >&2
    echo "Their public API is undeclared. Either the path the build printed names no project under src/ with" >&2
    echo "a PublicAPI.Shipped.txt and a PublicAPI.Unshipped.txt beside it, or the line says the entry in a way" >&2
    echo "this script does not read. Declare it by hand in the change's file." >&2
    return 1
}

# A DERIVED PROJECT WITH NO DECLARATION FILES is a new project, and the analyzer's answer to it is
# RS0016 on every symbol it has — loud, but not fixable by this script, which would find no file to
# write and skip it in silence. So the pair is created empty first: the same run that reports the
# surface then declares it, and adding a project stays one command rather than two plus a tip.
ensure_declaration_files() {
    local csproj dir file created=0
    for csproj in $(projects); do
        dir="$(dirname "$csproj")"
        for file in "$dir/PublicAPI.Shipped.txt" "$dir/PublicAPI.Unshipped.txt"; do
            [ -f "$file" ] && continue
            printf '#nullable enable\n' > "$file"
            echo "  created ${file#"$ROOT"/}"
            created=$((created + 1))
        done
    done
    [ "$created" -eq 0 ] || echo "  $created declaration file(s) created"
}

# UNTIL IT SETTLES, because declaring one entry can reveal another: measured on this tree from the .55
# surface, 111 entries, then 3, then 0. A single pass leaves a build that still fails, and the person
# running it would have no way to know except by running it again.
update() {
    local round=0 retired declared scope=change
    [ "${1:-}" = "--all" ] && scope=all
    CHANGE="$(change_name)" || return 1
    echo "Writing into PublicAPI.Unshipped.$CHANGE.txt beside each project that changed."
    : > "$UNEXPLAINED"
    : > "$UNPLACED"
    ensure_declaration_files
    READ="$(touched_projects "$scope")"
    if [ -z "$READ" ]; then
        echo "The change touches no project that declares a public API. --all reads every one."
        return 0
    fi
    if [ "$READ" = "$(projects)" ]; then
        echo "Reading every project that declares a public API."
    else
        echo "Reading the projects the change touches (--all reads every one):"
        printf '%s\n' "$READ" | sed 's#.*/#  #; s#\.csproj$##'
    fi
    while :; do
        round=$((round + 1))
        echo "Round $round"
        : > "$UNEXPLAINED"
        build_the_projects_read
        retired="$(retire_missing_entries)"
        printf '%s\n' "$retired"
        declared="$(declare_new_entries)"
        printf '%s\n' "$declared"

        case "$retired$declared" in
            *"  0 entries retired"*) case "$declared" in *"  0 entries declared"*) break ;; esac ;;
        esac
        [ "$round" -lt 8 ] || { echo "Stopped at $round rounds — something is not settling." >&2; return 1; }
    done
    remove_empty_change_files
    # Settled means the last build said nothing of the surface. One that still does, in a sentence neither
    # parser read, is a surface undeclared.
    grep -E '(error|warning) RS001[67]( |:)' "$BUILD" | sort -u >> "$UNPLACED" || true
    report_unexplained_failures || return 1
    report_unplaced_diagnostics || return 1
    SETTLED=1
    echo "Declared what changed. Read the diff before committing it — that IS the API review."
}

# THE RELEASE STEP: what was unshipped has now shipped. A `*REMOVED*` pair cancels — the retired
# entry leaves Shipped and the marker leaves Unshipped — and everything else moves across. Every
# Unshipped file folds, the project's own and each change's, and a change's file goes once folded.
ship() {
    local csproj dir shipped unshipped missing=""
    for csproj in $(projects); do
        dir="$(dirname "$csproj")"
        [ -f "$dir/PublicAPI.Shipped.txt" ] && [ -f "$dir/PublicAPI.Unshipped.txt" ] \
            || missing="$missing${missing:+$'\n'}  ${dir#"$ROOT"/}"
    done
    # A RELEASE MAY NOT SKIP A PROJECT. `update` creates the pair for a project that has none, so a
    # pair still missing here means update was never run since that project was added — and the
    # release would otherwise fold every other project and exit 0, silently leaving one assembly's
    # whole surface out of the notes. That is the failure this file exists to make impossible.
    if [ -n "$missing" ]; then
        echo "No declared API for:" >&2
        printf '%s\n' "$missing" >&2
        echo "Run ./scripts/public-api.sh update first: a release cannot leave a project's surface undeclared." >&2
        return 1
    fi

    for csproj in $(projects); do
        dir="$(dirname "$csproj")"
        shipped="$dir/PublicAPI.Shipped.txt"
        unshipped="$dir/PublicAPI.Unshipped.txt"

        python3 - "$shipped" "$unshipped" "$dir"/PublicAPI.Unshipped.*.txt <<'PY'
import os
import sys

shipped_path, unshipped_path = sys.argv[1], sys.argv[2]
# A glob that matched nothing is its own pattern: only files that exist are a change's.
changes = [path for path in sys.argv[3:] if os.path.isfile(path)]
header = "#nullable enable"

def entries(path):
    with open(path, encoding="utf-8") as handle:
        return [line.rstrip("\n") for line in handle if line.strip() and line.strip() != header]

shipped = entries(shipped_path)
unshipped = entries(unshipped_path) + [entry for path in changes for entry in entries(path)]

removed = {line[len("*REMOVED*"):] for line in unshipped if line.startswith("*REMOVED*")}
added = [line for line in unshipped if not line.startswith("*REMOVED*")]

# A retired entry leaves Shipped; everything unshipped joins it. Sorted, because the file is read
# as a diff between two tags and an unstable order would drown the change in noise.
kept = sorted(set(shipped) - removed | set(added))

with open(shipped_path, "w", encoding="utf-8") as handle:
    handle.write(header + "\n")
    handle.writelines(entry + "\n" for entry in kept)

with open(unshipped_path, "w", encoding="utf-8") as handle:
    handle.write(header + "\n")

for path in changes:
    os.remove(path)
PY
    done
    echo "Folded every Unshipped file into Shipped. The *REMOVED* lines you just retired are the release's breaks."
}

case "${1:-}" in
    update) case "${2:-}" in ""|--all) update "${2:-}" ;; *) usage ;; esac ;;
    ship)   ship ;;
    *)      usage ;;
esac
