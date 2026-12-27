# A page loads before it is built: the suites that reach it, then five wrong versions of the change.
O=$GITHUB_WORKSPACE/out
built() { for p in "$@"; do timeout 1500 dotnet build "tests/eQuantic.UI.$p.Tests" -v q > "$O/build-$p.txt" 2>&1 || { echo "BUILD FAILED: $p"; grep -hoE '[A-Za-z]*\.cs\([0-9,]*\): error .*' "$O/build-$p.txt" | sort -u | head -20; tail -5 "$O/build-$p.txt"; return 1; }; done; echo "built $*"; }
said() { local f=$O/$1.txt; echo "== $1: $(grep -hoE '(Passed|Failed)! .*Total: *[0-9]+' "$f" | tr -s ' ')"; grep -hoE '^  Failed .*' "$f" | sort -u | cut -c1-230 | head -${2:-30}; }
bad=0; for p in Testing Server Web Compiler; do built $p || bad=1; done; [ $bad = 0 ] || exit 1
for p in Testing Server Compiler Web; do timeout 1800 dotnet test "tests/eQuantic.UI.$p.Tests" --no-build --nologo --blame-hang-timeout 10m --blame-hang-dump-type none > "$O/$p-all.txt" 2>&1; said $p-all 40; done
F='FullyQualifiedName~APageLoadsBeforeItIsBuilt|FullyQualifiedName~TreePrefetch|FullyQualifiedName~ServerDataByPosition|FullyQualifiedName~AppLayout|FullyQualifiedName~ClientNavigationState'
G='FullyQualifiedName~ComponentTesterTests|FullyQualifiedName~LoadedData|FullyQualifiedName~AnEditorAPageKeeps'
wrong() { # name, file, from, to
  cp "$2" "$O/kept.cs"; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p,newline='').read(); assert s.count(a)==1,(s.count(a),a); open(p,'w',newline='').write(s.replace(a,b))
P
  echo "#### $1"; built Testing Server > "$O/built-$1.txt" || cat "$O/built-$1.txt"
  timeout 900 dotnet test tests/eQuantic.UI.Server.Tests --no-build --nologo --filter "$F" > "$O/$1-server.txt" 2>&1; said $1-server
  timeout 900 dotnet test tests/eQuantic.UI.Testing.Tests --no-build --nologo --filter "$G" > "$O/$1-testing.txt" 2>&1; said $1-testing
  cp "$O/kept.cs" "$2"; }
W=src/eQuantic.UI.Web/ServerDataRounds.cs; V=src/eQuantic.UI.Server/Rendering/ServerRenderingService.cs
wrong the-build-first $W 'known.OfType<UiComponent>()' 'known.OfType<UiComponent>().Take(0)'
wrong what-it-was-handed-is-not-noted $W '                data?.Meet(component);' ''
wrong a-request-without-the-layout $V '[tree!, page!.Node], DrawRound' '[page!.Node], DrawRound'
wrong a-navigation-builds-first $V '[tree, page.Node], Round' '[], Round'
wrong a-navigation-carries-only-services $V 'instance is Primitives.IServerPrefetch || CarriesProjection(instance, bundle)' 'CarriesProjection(instance, bundle)'
exit 0
