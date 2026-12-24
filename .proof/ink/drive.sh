#!/bin/bash
# drive.sh <api>: starts an emulator of the API, runs the app and prints what it says.
set -uo pipefail
SDK=${ANDROID_HOME:-/usr/local/lib/android/sdk}; M=$SDK/cmdline-tools/latest/bin
image="system-images;android-$1;google_apis;x86_64"
# `yes` ends on a closed pipe, which pipefail would call a failed install.
set +o pipefail
yes | $M/sdkmanager --install emulator platform-tools "$image" > /tmp/sdk.log 2>&1 || { tail -5 /tmp/sdk.log; exit 1; }
echo no | $M/avdmanager create avd -n ink -k "$image" --force > /dev/null
set -o pipefail
$SDK/emulator/emulator -avd ink -no-window -no-audio -no-boot-anim -no-snapshot -gpu swiftshader_indirect -memory 3072 > /tmp/emulator.log 2>&1 &
adb=$SDK/platform-tools/adb
timeout 300 $adb wait-for-device shell 'while [ "$(getprop sys.boot_completed)" != 1 ]; do sleep 2; done' || { tail -20 /tmp/emulator.log; exit 1; }
$adb install -r .proof/ink/bin/Release/net10.0-android/android-x64/tech.equantic.ink-Signed.apk
$adb logcat -c
$adb shell monkey -p tech.equantic.ink -c android.intent.category.LAUNCHER 1 > /dev/null
for i in $(seq 1 60); do $adb logcat -d -s INKAPP:I > /tmp/ink.log; grep -qE "DONE|FAILED" /tmp/ink.log && break; sleep 2; done
grep INKAPP /tmp/ink.log
grep -q DONE /tmp/ink.log
