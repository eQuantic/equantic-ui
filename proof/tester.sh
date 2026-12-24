# What a test keeps of what the server loaded (#2726): the suites that share the rounds and the rule, and the public surface.
. "$GITHUB_WORKSPACE/proof/common.sh"
for p in Primitives Web Testing Generators; do timeout 900 dotnet build "src/eQuantic.UI.$p" -v q > "$O/surface-$p.txt" 2>&1; echo "== surface $p: exit $? $(grep -hoE '(RS0016|RS0017|CS[0-9]+): .*' "$O/surface-$p.txt" | grep -i 'error' | sort -u | head -5)"; grep -hoE 'error [A-Z]+[0-9]+: .*' "$O/surface-$p.txt" | sort -u | cut -c1-220 | head -8; done
built Testing Server Web Compiler
timeout 900 dotnet test tests/eQuantic.UI.Testing.Tests --no-build > "$O/Testing-now.txt" 2>&1; said now Testing 30
timeout 1500 dotnet test tests/eQuantic.UI.Server.Tests --no-build > "$O/Server-now.txt" 2>&1; said now Server 30
timeout 1500 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build > "$O/Compiler-now.txt" 2>&1; said now Compiler 30
one now Web 'FullyQualifiedName~ServerData|FullyQualifiedName~ComponentIdentity|FullyQualifiedName~Hydration|FullyQualifiedName~OneTypePerFile|FullyQualifiedName~RepeatedCode|FullyQualifiedName~Ledger|FullyQualifiedName~MarkupHost|FullyQualifiedName~WebRealizer|FullyQualifiedName~Contract|FullyQualifiedName~Surface|FullyQualifiedName~PublicApi'; said now Web 30
# A probe of the browser's side, over main's behaviour: it says what is, and fails nothing.
python3 "$GITHUB_WORKSPACE/proof/argument.py"; bun=$(dotnet msbuild -restore src/eQuantic.UI.Runtime -t:ResolveEmbeddedBun -getProperty:_BunPath | tail -1)
(cd src/eQuantic.UI.Runtime && "$bun" install --frozen-lockfile > "$O/bun.txt" 2>&1; "$bun" x vitest run src/shared/lowering/argument.spec.ts -t PROBE > "$O/probe.txt" 2>&1; echo "== probe exit $?"; grep -E "✓|✗|×|AssertionError|Tests |Expected|Received|^ *[-+] " "$O/probe.txt" | head -30)
exit 0
