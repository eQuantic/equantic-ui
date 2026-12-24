# An app's id: the template's app built for the iPhone against this source tree, with the SDK's id and without it.
. "$GITHUB_WORKSPACE/proof/common.sh"
dotnet workload install ios --version 10.0.404 > "$O/workload.txt" 2>&1; echo "workload: exit $?"
start=$SECONDS; scripts/check-iphone-app.sh 2>&1 | cut -c1-400; echo "fix: exit ${PIPESTATUS[0]} in $((SECONDS-start)) s"
T=src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets; grep -c 'EqAppId.targets' $T; sed -i '' 's|<Import Project="EqAppId.targets" */>||' $T
start=$SECONDS; scripts/check-iphone-app.sh 2>&1 | cut -c1-400; echo "without the id: exit ${PIPESTATUS[0]} in $((SECONDS-start)) s"
