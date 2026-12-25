# Does what a base of another project loads into a private field reach the browser? A served page over main, measured, failing nothing.
. "$GITHUB_WORKSPACE/proof/common.sh"; . "$GITHUB_WORKSPACE/proof/browser.sh"
S=samples/SharedLibrary; python3 "$GITHUB_WORKSPACE/proof/probe.py" || exit 1
timeout 1500 dotnet build $S/SharedLibrary.Web -v n > "$O/build.txt" 2>&1; echo "== build: exit $?"; grep -hoE '(error|warning) (EQ|CS)[0-9]+: .*' "$O/build.txt" | sort -u | cut -c1-260 | head -12
cp -r $S/SharedLibrary.Web/obj/Debug/net10.0/generated "$O/generated" 2>/dev/null; find $S/SharedLibrary.Web/obj -name '*LoadedPrivately*' -o -name 'Privately*' | head; grep -rh "HydratedMember(\|HandedMember(" $S/SharedLibrary.Web/obj --include='*.g.cs' | sort -u | cut -c1-240 | head -30
ASPNETCORE_ENVIRONMENT=Production dotnet run --project $S/SharedLibrary.Web --no-build --no-launch-profile --urls http://localhost:5300 > "$O/server.txt" 2>&1 &
for i in $(seq 60); do curl -sf http://localhost:5300/ > /dev/null && break; sleep 1; done
cp "$GITHUB_WORKSPACE/proof/probe.mjs" tests/e2e/probe.mjs; (cd tests/e2e && timeout 200 node probe.mjs); tail -n 5 "$O/server.txt" | cut -c1-200
exit 0
