# #3279 over #3278 over #3277: the pins the build writes, then the suites whole.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Web Compiler Conformance Server
timeout 1200 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build --nologo > "$O/Compiler-all.txt" 2>&1; said all Compiler 40
timeout 2400 dotnet test tests/eQuantic.UI.Conformance.Tests --no-build --nologo > "$O/Conformance-all.txt" 2>&1; said all Conformance 40
timeout 1500 dotnet test tests/eQuantic.UI.Server.Tests --no-build --nologo > "$O/Server-all.txt" 2>&1; said all Server 40
timeout 1500 dotnet test tests/eQuantic.UI.Web.Tests --no-build --nologo --filter "FullyQualifiedName~Transpil|FullyQualifiedName~PrimitivesRuntimeExport|FullyQualifiedName~ServerValueProjection|FullyQualifiedName~Repeat|FullyQualifiedName~Documented|FullyQualifiedName~Ledger|FullyQualifiedName~DocsIndex|FullyQualifiedName~Surface" > "$O/Web-some.txt" 2>&1; said some Web 40
exit 0
