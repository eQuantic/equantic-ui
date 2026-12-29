#!/bin/bash
# On a Linux runner with KVM: boots the emulator of one API level and drives each apk on it.  run.sh <api> <proof folder> <out> <after.apk> <before.apk>
api=$1; p=$2; o=$3; after=$4; before=$5; S=$ANDROID_HOME; w=$(mktemp -d)
export ANDROID_AVD_HOME=$w/avd; mkdir -p $ANDROID_AVD_HOME
image="system-images;android-$api;google_apis;x86_64"
yes | $S/cmdline-tools/latest/bin/sdkmanager "$image" emulator platform-tools > $o/sdkmanager.log 2>&1 || true
echo no | $S/cmdline-tools/latest/bin/avdmanager create avd -f -n probe -k "$image" -d pixel_6 > $o/avd.log 2>&1
export PATH=$S/platform-tools:$PATH
nohup $S/emulator/emulator -avd probe -no-window -no-audio -no-boot-anim -no-snapshot -gpu swiftshader_indirect -memory 4096 > $o/emulator.log 2>&1 &
timeout 420 bash -c 'adb wait-for-device; until [ "$(adb shell getprop sys.boot_completed 2>/dev/null | tr -d "\r")" = 1 ]; do sleep 3; done'
adb shell settings put global window_animation_scale 0; adb shell settings put global transition_animation_scale 0
adb shell wm dismiss-keyguard; sleep 5
# A phone that has just been turned on installs and syncs for minutes, and an app that waits for the processor "isn't responding".
adb shell svc wifi disable; adb shell svc data disable
for i in $(seq 1 40); do l=$(adb shell cat /proc/loadavg | cut -d. -f1); [ "${l:-9}" -lt 2 ] && break; sleep 10; done
echo "== settled after $((i*10)) s, load $(adb shell cat /proc/loadavg | cut -d' ' -f1-3)" | tee -a $o/results.txt
for n in after before; do
  python3 $p/drive.py $o/android "${!n}" "$n$api" 2>&1 | tee -a $o/results.txt
  adb logcat -d > $o/logcat-$n.txt
done
adb emu kill || true
