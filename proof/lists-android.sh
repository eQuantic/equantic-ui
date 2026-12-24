# The Wallet built for Android from the source tree, with a manifest of its own, and what the merged manifest asks for (#2689):
# with the network's state declared, without the call, and with the call over main's generator.
. "$GITHUB_WORKSPACE/proof/common.sh"
F=$GITHUB_WORKSPACE/proof/lists; A=samples/WalletMobile
dotnet workload install android --version 10.0.404 > "$O/workload.txt" 2>&1; echo "workload: exit $?"
sed -i 's|<TargetFrameworks>.*</TargetFrameworks>|<TargetFrameworks>net10.0-android</TargetFrameworks>|' $A/WalletMobile.csproj; grep -c '<TargetFrameworks>net10.0-android<' $A/WalletMobile.csproj  # no iOS on Linux
for v in declared undeclared main-generator; do
  git checkout -q HEAD -- src; cp -r "$F" "$RUNNER_TEMP/$v"
  cp "$F/AndroidManifest.xml" $A/ProofManifest.xml # .NET for Android reads the path from the project's folder, an absolute one too
  [ $v = undeclared ] && sed -i '/UseNetworkStatus/d' "$RUNNER_TEMP/$v/Declarations.cs"
  [ $v = main-generator ] && git checkout -q "$(git merge-base HEAD origin/main)" -- src/eQuantic.UI.Native.Generators
  find $A/obj -name AndroidManifest.xml -delete 2>/dev/null
  start=$SECONDS
  timeout 1500 dotnet build $A -f net10.0-android -p:CustomAfterMicrosoftCommonTargets="$RUNNER_TEMP/$v/Wallet.targets" -v m > "$O/lists-$v.txt" 2>&1; echo "== $v: exit $? in $((SECONDS-start)) s"
  m=$A/obj/Debug/net10.0-android/android/AndroidManifest.xml
  if [ -s $m ]; then cp $m "$O/lists-$v.xml"; grep -o 'android.permission[A-Z_.a-z]*' $m | sort | uniq -c; else echo "NOT WRITTEN"; grep -hE ' error ' "$O/lists-$v.txt" | sort -u | cut -c1-300 | head -8; fi
done
