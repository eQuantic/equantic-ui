# What a test keeps of what the server loaded (#2726): the suites that share the rounds.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Testing Server Web
timeout 900 dotnet test tests/eQuantic.UI.Testing.Tests --no-build > "$O/Testing-now.txt" 2>&1; said now Testing 30
timeout 1500 dotnet test tests/eQuantic.UI.Server.Tests --no-build > "$O/Server-now.txt" 2>&1; said now Server 30
one now Web 'FullyQualifiedName~ServerData|FullyQualifiedName~ComponentIdentity|FullyQualifiedName~Hydration|FullyQualifiedName~OneTypePerFile|FullyQualifiedName~RepeatedCode|FullyQualifiedName~Ledger|FullyQualifiedName~MarkupHost|FullyQualifiedName~WebRealizer'; said now Web 30
exit 0
