. "$GITHUB_WORKSPACE/proof/common.sh"
dotnet workload install android --version 10.0.404 > "$O/workload.txt" 2>&1; echo "workload: exit $?"; tail -2 "$O/workload.txt"
# iOS' workload does not install on Linux, and restore reads every target the project lists.
sed -i 's|<TargetFrameworks>.*</TargetFrameworks>|<TargetFrameworks>net10.0-android</TargetFrameworks>|' samples/WalletMobile/WalletMobile.csproj; git diff --stat
M=samples/WalletMobile/obj/Debug/net10.0-android/android/AndroidManifest.xml
droid() { rm -f $M; dotnet build samples/WalletMobile -f net10.0-android -v m -p:CustomAfterMicrosoftCommonTargets="$GITHUB_WORKSPACE/proof/android/$1/Wallet.targets" > "$O/$1.txt" 2>&1; echo "== $1: exit $?"; grep -E ' error ' "$O/$1.txt" | sort -u | cut -c1-400 | head -5; [ -s $M ] && { cp $M "$O/$1.xml"; cat $M; }; }
droid own; droid network
