#!/bin/bash
# On a Linux runner with KVM: builds the service, boots an emulator, installs both and drives them.  run.sh <apk> <proof folder> <out>
set -e
apk=$1; p=$2; o=$3; S=$ANDROID_HOME; B=$(ls -d $S/build-tools/* | tail -1); J=$(ls -d $S/platforms/android-3[4-6] | tail -1)/android.jar
echo "tools $B $J"
w=$(mktemp -d); cd $p/service
$B/aapt2 link -o $w/base.apk -I $J --manifest AndroidManifest.xml
javac -source 11 -target 11 -nowarn -classpath $J -d $w/c src/tech/probe/Probe.java 2>&1 | grep -v warning || true
$B/d8 --lib $J --min-api 28 --output $w $(find $w/c -name '*.class')
(cd $w && zip -q base.apk classes.dex) && $B/zipalign -f 4 $w/base.apk $w/a.apk
keytool -genkeypair -keystore $w/k.jks -storepass probe123 -keypass probe123 -alias k -dname CN=probe -keyalg RSA -validity 2 > /dev/null 2>&1
$B/apksigner sign --ks $w/k.jks --ks-pass pass:probe123 --out $w/service.apk $w/a.apk
export ANDROID_AVD_HOME=$w/avd; mkdir -p $ANDROID_AVD_HOME
image="system-images;android-${API:-35};google_apis;x86_64"
yes | $S/cmdline-tools/latest/bin/sdkmanager "$image" emulator platform-tools > $o/sdkmanager.log 2>&1 || true
echo no | $S/cmdline-tools/latest/bin/avdmanager create avd -f -n probe -k "$image" -d pixel_6 > $o/avd.log 2>&1
export PATH=$S/platform-tools:$PATH
nohup $S/emulator/emulator -avd probe -no-window -no-audio -no-boot-anim -no-snapshot -gpu swiftshader_indirect -memory 4096 > $o/emulator.log 2>&1 &
timeout 420 bash -c 'adb wait-for-device; until [ "$(adb shell getprop sys.boot_completed 2>/dev/null | tr -d "\r")" = 1 ]; do sleep 3; done'
adb shell settings put global window_animation_scale 0; adb shell settings put global transition_animation_scale 0
adb shell wm dismiss-keyguard; sleep 5
# Every key and every word the keyboard sends, in the log (a password as its length).
adb shell setprop log.tag.PhotonInput DEBUG
# A phone just turned on installs and syncs for minutes, and an app that waits for the processor "isn't responding".
adb shell svc wifi disable; adb shell svc data disable
for i in $(seq 1 40); do l=$(adb shell cat /proc/loadavg | cut -d. -f1); [ "${l:-9}" -lt 2 ] && break; sleep 10; done
echo "== Android ${API:-35}, settled after $((i*10)) s, load $(adb shell cat /proc/loadavg | cut -d' ' -f1-3)" | tee -a $o/results.txt
adb install -r $w/service.apk; adb install -r "$apk"
python3 $p/drive.py $o/android 2>&1 | tee -a $o/results.txt; r=${PIPESTATUS[0]}
adb logcat -d > $o/logcat.txt; adb emu kill || true; exit $r
