#!/usr/bin/env bash
# Pictures on Android are the ones the other shells show (#302):
#
#   ./scripts/check-android-pictures.sh [the serial of a device]
#
# tests/AndroidPictures is built, installed on the device or emulator that runs, and opened. The app reads the table of
# pictures every platform is held to (tests/Shared/PictureCases.cs) through the shell's own loader and says each in the
# device's log, and draws three of them on its page. Two things are read here, and either alone would pass on half of it:
#   what the app said, held to the count of cases written HERE, since a case that never ran says nothing;
#   what the SCREEN shows, since a loader that reads every picture and that no host is given draws none.
# It needs the android workload, a JDK, adb, and a device or emulator already booted. The app is removed at the end.
set -euo pipefail

cd "$(dirname "$0")/.."
device=(adb)
if [ $# -gt 0 ]; then device=(adb -s "$1"); fi
package=tech.equantic.tests.pictures
# How many cases tests/AndroidPictures/LoaderCheck.cs reads. The app counts none: one that lost its table would agree with itself.
cases=19
work="$(mktemp -d)"
trap '"${device[@]}" uninstall "$package" > /dev/null 2>&1 || true; rm -rf "$work"' EXIT
fail() { echo "::error::$1"; exit 1; }

"${device[@]}" get-state > /dev/null 2>&1 || fail "no Android device or emulator is ready; start one, or name one of: $(adb devices | tail -n +2 | tr '\n\t' '  ')"
abi="$("${device[@]}" shell getprop ro.product.cpu.abi | tr -d '\r')"
case "$abi" in
  arm64-v8a) rid=android-arm64 ;;
  x86_64) rid=android-x64 ;;
  *) fail "the device is $abi, which Photon does not ship for" ;;
esac

if [ -z "${EQ_ANDROID_PICTURES_BUILT:-}" ]; then
  # Interpreted, since the code compiled ahead of time changes no pixel and takes most of the build.
  dotnet build tests/AndroidPictures -c Release -p:RuntimeIdentifier="$rid" -p:RunAOTCompilation=false > "$work/build.log" 2>&1 \
    || { grep -E 'error' "$work/build.log" | sort -u | head -10; fail "the app did not build"; }
fi
apk="$(find "tests/AndroidPictures/bin/Release/net10.0-android/$rid" -name "$package-Signed.apk" -print | head -1)"
[ -n "$apk" ] || fail "no signed package in tests/AndroidPictures/bin/Release/net10.0-android/$rid"

"${device[@]}" uninstall "$package" > /dev/null 2>&1 || true
"${device[@]}" install -r "$apk" > "$work/install.log" 2>&1 || { cat "$work/install.log"; fail "the app did not install"; }
"${device[@]}" shell input keyevent KEYCODE_WAKEUP
# The log is read from now on, and never emptied: a device refuses that at times ("failed to clear the 'main' log").
since="$("${device[@]}" shell "date '+%m-%d %H:%M:%S.000'" | tr -d '\r')"
"${device[@]}" shell monkey -p "$package" -c android.intent.category.LAUNCHER 1 > /dev/null 2>&1 || fail "the app did not open"

said() { "${device[@]}" logcat -d -T "$since" -s Pictures:I -v raw | tr -d '\r' | grep -E '^((ok|WRONG) |done$)' || true; }
for _ in $(seq 60); do
  said > "$work/said"
  if grep -qx done "$work/said"; then break; fi
  sleep 1
done
cat "$work/said"
grep -qx done "$work/said" || { "${device[@]}" logcat -d -b crash | tail -20; fail "the app did not say it read its pictures in a minute"; }
wrong="$(grep -c '^WRONG ' "$work/said" || true)"
[ "$wrong" = 0 ] || fail "$wrong of the pictures are not what they are on the other platforms"
read_cases="$(grep -c '^ok ' "$work/said" || true)"
[ "$read_cases" = "$cases" ] || fail "$read_cases cases were read, where $cases are expected; a case added or removed changes the count in this script"

# The page draws three pictures of 200 by 100 dp, each half of one colour, so each colour covers 3 x 100 x 100 dp, less
# the strip where one passes into the other: a pixel of the picture is 6 dp there.
density="$("${device[@]}" shell wm density | sed -n 's/.*: *\([0-9]*\).*/\1/p' | tail -1)"
seen() {
  "${device[@]}" exec-out screencap > "$work/screen"
  python3 -I - "$work/screen" "$density" <<'PY'
import struct, sys
data = open(sys.argv[1], 'rb').read()
width, height, form = struct.unpack('<3I', data[:12])
if form != 1: sys.exit(f'the screen was captured in the format {form}, where RGBA was expected')
pixels = data[len(data) - width * height * 4:]
expected = 3 * (100 * int(sys.argv[2]) / 160) ** 2
short = []
for name, colour in (('left', (220, 30, 40)), ('right', (20, 90, 200))):
    near = [bytes(v for v in range(256) if abs(v - c) <= 6) for c in colour]
    # One plane a channel, marked where it is near: counting in Python alone takes seconds a frame.
    marks = [pixels[i::4].translate(bytes(1 if v in near[i] else 0 for v in range(256))) for i in range(3)]
    count = bin(int.from_bytes(marks[0], 'big') & int.from_bytes(marks[1], 'big') & int.from_bytes(marks[2], 'big')).count('1')
    if abs(count - expected) > expected * 0.06: short.append(f'{count} pixels of the {name} colour, where {expected:.0f} were expected')
print('; '.join(short) if short else 'drawn')
PY
}
for _ in $(seq 20); do
  shown="$(seen)"
  if [ "$shown" = drawn ]; then break; fi
  sleep 1
done
if [ "$shown" != drawn ]; then
  if [ -n "${EQ_ANDROID_PICTURES_SCREEN:-}" ]; then "${device[@]}" exec-out screencap -p > "$EQ_ANDROID_PICTURES_SCREEN"; fi
  fail "the page does not show its pictures: $shown"
fi
echo "Android $("${device[@]}" shell getprop ro.build.version.release | tr -d '\r'): $read_cases cases read, and the page shows its three pictures."
