#!/usr/bin/env bash
# Runs a command with an Android emulator started for it, and stops the emulator after:
#
#   ./scripts/with-android-emulator.sh <api level> <command> [arguments]
#
# For a runner, which has the Android SDK's tools and no emulator: it DOWNLOADS the emulator and the system image of that
# level, some hundreds of megabytes each. The device it makes is in a folder of its own, removed at the end, so none of the
# machine's is touched. The command finds it as the one device `adb` names.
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
    wait "$emulator" 2> /dev/null || true
  fi
  rm -rf "$work"
}
trap stop EXIT

# `yes` ends by a broken pipe when the tool has read enough, which pipefail would call a failure.
(yes 2> /dev/null || true) | "$tools/sdkmanager" --licenses > /dev/null 2>&1 || true
"$tools/sdkmanager" emulator platform-tools "$image" > "$work/sdk.log" 2>&1 || { tail -20 "$work/sdk.log"; fail "the Android SDK did not install $image"; }
echo no | "$tools/avdmanager" create avd --name proof --package "$image" --device pixel > "$work/avd.log" 2>&1 \
  || { tail -20 "$work/avd.log"; fail "no Android device was made from $image"; }

export PATH="$sdk/platform-tools:$PATH"
"$sdk/emulator/emulator" -avd proof -no-window -no-audio -no-boot-anim -no-snapshot -gpu swiftshader_indirect > "$work/emulator.log" 2>&1 &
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
