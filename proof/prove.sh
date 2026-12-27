#!/bin/bash
# What loads is built once, from its data: the pins it moves, the suites that reach it, then wrong versions of the change.
O=$GITHUB_WORKSPACE/out
built() { for p in "$@"; do timeout 1500 dotnet build "tests/eQuantic.UI.$p.Tests" -v q > "$O/build-$p.txt" 2>&1 || { echo "BUILD FAILED: $p"; grep -hoE '[A-Za-z]*\.(cs|ts)\([0-9,]*\): (error|warning) .*' "$O/build-$p.txt" | sort -u | head -30; tail -5 "$O/build-$p.txt"; return 1; }; done; echo "built $*"; grep -hoE '[A-Za-z]*\.cs\([0-9,]*\): warning .*' "$O"/build-*.txt | sort -u | head -10; }
said() { local f=$O/$1.txt; echo "== $1: $(grep -hoE '(Passed|Failed)! .*Total: *[0-9]+' "$f" | tr -s ' ')"; grep -E -A6 '^  Failed ' "$f" | cut -c1-330 | head -${2:-60}; }
git checkout -q -B fix/a-component-loads-before-it-is-built
bad=0; for p in Testing Server Web; do built $p || bad=1; done; [ $bad = 0 ] || exit 1
for p in Testing Server Web; do timeout 1800 dotnet test "tests/eQuantic.UI.$p.Tests" --no-build --nologo --blame-hang-timeout 10m --blame-hang-dump-type none > "$O/$p-all.txt" 2>&1; said $p-all 80; done
F='FullyQualifiedName~APageLoadsBeforeItIsBuilt|FullyQualifiedName~TreePrefetch|FullyQualifiedName~ServerDataByPosition|FullyQualifiedName~AppLayout|FullyQualifiedName~ClientNavigationState'
G='FullyQualifiedName~ComponentTesterTests|FullyQualifiedName~LoadedData|FullyQualifiedName~AnEditorAPageKeeps'
wrong() { # name, file, from, to
  cp "$2" "$O/kept.cs"; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p,newline='').read(); assert s.count(a)==1,(s.count(a),a); open(p,'w',newline='').write(s.replace(a,b))
P
  echo "#### $1"; built Testing Server Web > "$O/built-$1.txt" || cat "$O/built-$1.txt"
  timeout 900 dotnet test tests/eQuantic.UI.Server.Tests --no-build --nologo --filter "$F" > "$O/$1-server.txt" 2>&1 &
  timeout 900 dotnet test tests/eQuantic.UI.Testing.Tests --no-build --nologo --filter "$G" > "$O/$1-testing.txt" 2>&1 &
  timeout 900 dotnet test tests/eQuantic.UI.Web.Tests --no-build --nologo --filter 'FullyQualifiedName~ALoaderAnywhere' > "$O/$1-web.txt" 2>&1 &
  wait; for w in server testing web; do echo "== $w: $(grep -hoE '(Passed|Failed)! .*Total: *[0-9]+' "$O/$1-$w.txt" | tr -s ' ')"; grep -hoE '^  Failed .*' "$O/$1-$w.txt" | sort -u | cut -c1-170 | head -12; done
  cp "$O/kept.cs" "$2"; }
W=src/eQuantic.UI.Web/ServerDataRounds.cs; H=src/eQuantic.UI.Web/MarkupHost.cs; V=src/eQuantic.UI.Server/Rendering/ServerRenderingService.cs
wrong a-hand-written-page-past-the-bound $V 'Draw(loadsFirst: false);' ''
wrong a-hand-written-page-builds-first $V 'DrawRound() => Draw(loadsFirst: true)' 'DrawRound() => Draw(loadsFirst: false)'
wrong a-navigation-carries-only-what-loaded $V '        // client has no identity check of its own and would hand its state to whatever landed on the name.
        foreach (var (key, instance) in settled.Expanded)
        {
            if (instance is Primitives.IServerPrefetch' '        foreach (var (key, instance) in settled.Expanded)
        {
            if (loaded.ContainsKey(key)'
wrong a-builder-asked-every-round src/eQuantic.UI.Web/ElementFrame.cs 'if (position.State is not AnimatedChild kept || !ReferenceEquals(kept.Node, node))' 'AnimatedChild kept;'
wrong what-was-not-drawn-stays-unbuilt $W '            _host.Waits = null;
            _host.BuildWhatNoLongerWaits();
            if' '            _host.Waits = null;
            if'
exit 0
