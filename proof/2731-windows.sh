. "$GITHUB_WORKSPACE/proof/common.sh"
T=tests/eQuantic.UI.Server.Tests/ARequestBodyThatDoesNotArriveTests.cs
git apply --ignore-whitespace "$GITHUB_WORKSPACE/proof/2731-test.patch" || exit 1
sed -i 's/await arrived.WaitAsync(timeout.Token);/if (System.Environment.GetEnvironmentVariable("EQ_DEFECT") is not "at-once") await arrived.WaitAsync(timeout.Token);/' $T
grep -c at-once $T
built Server
F='FullyQualifiedName~ARequestBodyThatDoesNotArriveTests'
one warm Server "$F"; said warm Server
for i in $(seq 1 15); do one fixed Server "$F"; said fixed Server; done
export Logging__LogLevel__Default=Debug Logging__LogLevel__Microsoft__AspNetCore__Server__Kestrel=Trace
for i in 1 2; do one at-once Server "$F"; said at-once Server; done
grep -nE 'Now listening|Connection id|Request starting|Bad request|FIN|  (Passed|Failed) ' "$O/Server-at-once.txt" | cut -c1-230 | head -60
