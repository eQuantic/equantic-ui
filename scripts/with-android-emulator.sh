#!/usr/bin/env bash
# Runs a command with an Android emulator started for it, and stops the emulator after:
#
#   ./scripts/with-android-emulator.sh <api level> <command> [arguments]
#
# For a runner, which has the Android SDK's tools and no emulator. It changes the SDK that ANDROID_HOME names: it accepts the
# SDK's licences, installs or updates `emulator` and `platform-tools`, and DOWNLOADS the system image of that level, some
# hundreds of megabytes each, which all stay. An adb server it started stays too. The device it makes is in a folder of its
# own, removed at the end, and the command is given that device alone, by ANDROID_SERIAL, whatever else is connected.
set -euo pipefail

level="${1:?usage: $0 <api level> <command> [arguments]}"
shift
[ $# -gt 0 ] || { echo "usage: $0 <api level> <command> [arguments]"; exit 2; }
fail() { echo "::error::$1"; exit 1; }

sdk="${ANDROID_HOME:-${ANDROID_SDK_ROOT:-}}"
[ -d "$sdk" ] || fail "ANDROID_HOME names no Android SDK"
tools="$sdk/cmdline-tools/latest/bin"
[ -x "$tools/sdkmanager" ] || fail "the Android SDK at $sdk has no cmdline-tools/latest"
case "$(uname -m)" in
  x86_64) abi=x86_64 ;;
  arm64 | aarch64) abi=arm64-v8a ;;
  *) fail "no Android system image runs on $(uname -m)" ;;
esac
# With no hardware behind it a system of another age takes most of an hour to boot, and looks like one that hangs.
if [ "$(uname)" = Linux ] && [ ! -w /dev/kvm ]; then fail "/dev/kvm is not writable by $(id -un), and an emulator without it does not boot in time"; fi

image="system-images;android-$level;default;$abi"
work="$(mktemp -d)"
export ANDROID_AVD_HOME="$work/avd" ANDROID_EMULATOR_HOME="$work/home"
mkdir -p "$ANDROID_AVD_HOME" "$ANDROID_EMULATOR_HOME"
emulator=
stop() {
  if [ -n "$emulator" ]; then
    kill "$emulator" 2> /dev/null || true
    # One that does not end when asked would hold the job until its limit.
    for _ in $(seq 20); do
      kill -0 "$emulator" 2> /dev/null || break
      sleep 1
    done
    kill -9 "$emulator" 2> /dev/null || true
    wait "$emulator" 2> /dev/null || true
  fi
  rm -rf "$work"
}
trap stop EXIT

# `yes` ends by a broken pipe when the tool has read enough, which pipefail would call a failure.
(yes 2> /dev/null || true) | "$tools/sdkmanager" --licenses > /dev/null 2>&1 || true
# A download that breaks off says nothing about the change under test, so it is asked for again.
for try in 1 2 3; do
  if "$tools/sdkmanager" emulator platform-tools "$image" > "$work/sdk.log" 2>&1; then break; fi
  tail -20 "$work/sdk.log"
  [ "$try" -lt 3 ] || fail "the Android SDK did not install $image in three tries"
  sleep $((try * 15))
done
echo no | "$tools/avdmanager" create avd --name proof --package "$image" --device pixel > "$work/avd.log" 2>&1 \
  || { tail -20 "$work/avd.log"; fail "no Android device was made from $image"; }

export PATH="$sdk/platform-tools:$PATH"
# The device by its own name from here on: with a phone connected, the first `adb` would answer from the phone, which has
# booted, and the command would run there.
port=
for candidate in $(seq 5584 2 5680); do
  if ! adb devices | grep -q "^emulator-$candidate[[:space:]]"; then port=$candidate; break; fi
done
[ -n "$port" ] || fail "every port an emulator takes is another's"
export ANDROID_SERIAL="emulator-$port"
"$sdk/emulator/emulator" -avd proof -port "$port" -no-window -no-audio -no-boot-anim -no-snapshot -gpu swiftshader_indirect > "$work/emulator.log" 2>&1 &
emulator=$!
started=$SECONDS
until [ "$(adb shell getprop sys.boot_completed 2> /dev/null | tr -d '\r')" = 1 ]; do
  kill -0 "$emulator" 2> /dev/null || { tail -20 "$work/emulator.log"; fail "the emulator ended before Android $level booted"; }
  [ $((SECONDS - started)) -lt 420 ] || { tail -20 "$work/emulator.log"; fail "Android $level did not boot in seven minutes"; }
  sleep 2
done
echo "Android $level booted in $((SECONDS - started)) s"
adb shell wm dismiss-keyguard

"$@"
