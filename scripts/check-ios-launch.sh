#!/usr/bin/env bash
# Launches the Wallet sample on an iOS simulator and fails unless it DREW (#796).
#
# A build proves nothing here: an app whose shell stops connecting its scene builds green and shows a
# black screen, and one built with the iOS 27 SDK without the scene life cycle does not start at all.
# So the app is launched with a frame limit and the line it prints after its last frame is read from
# the simulator's unified log. That line exists only when the app ran and presented its frames.
#
# The simulator is a fresh one, made on the newest iOS runtime installed (or EQ_IOS_RUNTIME, a runtime
# identifier) and deleted on the way out, so a developer's own booted simulator is never touched.
#
# The Wallet's Detail screen is launched too (#2047): its sheet puts the caret in a text field on the first
# frames, which is when the phone's keyboard is configured for a field, and an app that closed there
# built green and drew its first screen.
#
# And what the app DECLARED in C# has to be in the bundle (#777): the SDK writes a partial manifest
# from the compiled assembly, with the sentence behind each permission and the URL schemes, and
# Apple's packaging merges it only when it is handed over in time. Handed over late, the build is
# green, the file is there, and the Info.plist ships without a key the app said it needed.
#
# So is every list the app declares AND its own Info.plist fills (#2658): the Wallet is built here with
# an Info.plist that lists a sign-in's scheme, the schemes it asks about, an orientation and a device
# capability, beside a scheme declared in C# (check-ios-launch/). Apple's packaging takes a list whole
# from the last manifest that holds it, so one side's went without a word. Both have to be in the
# bundle, each entry once, and a link on the declared scheme has to open the app.
#
#   ./scripts/check-ios-launch.sh            # build the sample in Release, then launch it
#   EQ_IOS_APP=<path>.app ./scripts/...      # launch an app that is already built
#   EQ_IOS_DECLARED=<folder>                 # with EQ_IOS_APP: the folder that app's build wrote its partial manifests in
#   EQ_IOS_OWN=<Info.plist>                  # with EQ_IOS_DECLARED: the app's own Info.plist, when it has one
set -euo pipefail

root=$(cd "$(dirname "$0")/.." && pwd)
frames=60

app=${EQ_IOS_APP:-}
declared=${EQ_IOS_DECLARED:-}
own=${EQ_IOS_OWN:-}
if [ -z "$app" ]; then
  # Release: a Debug build installs a .app without its assemblies, which crashes on launch. The
  # simulator runs the machine's own architecture.
  case "$(uname -m)" in
    arm64) rid=iossimulator-arm64 ;;
    *) rid=iossimulator-x64 ;;
  esac
  dotnet build "$root/samples/WalletMobile" -f net10.0-ios -r "$rid" -c Release \
    -p:CustomAfterMicrosoftCommonTargets="$root/scripts/check-ios-launch/Wallet.targets"
  # Read back from what the build wrote, rather than a path spelled here.
  app=$(find "$root/samples/WalletMobile/bin/Release" -maxdepth 4 -path "*/$rid/*" -name "*.app" | head -1)
  declared="$root/samples/WalletMobile/obj/eQuantic"
  own="$root/scripts/check-ios-launch/Info.plist"
fi
if [ ! -f "$app/Info.plist" ]; then
  echo "::error::no app at $app, so this would launch nothing"
  exit 1
fi

plist() { /usr/libexec/PlistBuddy -c "Print :$1" "$app/Info.plist" 2>/dev/null || true; }
bundle=$(plist CFBundleIdentifier)
echo "App: $app ($bundle), linked against $(plist DTSDKName)."

# What the SDK merged into the Info.plist, read back from the bundle rather than from the SDK's file.
if [ "$(plist UIApplicationSceneManifest:UIApplicationSupportsMultipleScenes)" != "false" ]; then
  echo "::error::$app/Info.plist declares no scene manifest with one scene"
  exit 1
fi

# Every key the SDK wrote from the app's own declarations, compared with what the bundle carries.
# Derived from the partial manifests, never listed here: a key the sample starts declaring is checked
# the day it is declared. The sample declares what it asks of the device and states facts about itself,
# so its build writes both files.
#
# A LIST has to hold what the app declared and what its own Info.plist lists, each entry once. A single
# value the app states by name wins over its Info.plist's, and the sentence behind a permission does not.
# What the SDK says until the app says otherwise is the app's when it does, except what the device must
# have, which is both.
json() { if [ -n "$1" ] && [ -f "$1" ]; then plutil -convert json -o - "$1"; else echo '{}'; fi; }
schemes=""
if [ -n "$declared" ]; then
  for file in Capabilities.plist Facts.plist PhotonDefaults.plist; do
    manifest="$declared/$file"
    if [ "$file" = PhotonDefaults.plist ]; then manifest="$root/src/eQuantic.UI.Sdk.Native/Sdk/$file"; fi
    # One that says nothing is what an earlier build's leaves behind once the app stops declaring.
    if [ "$(json "$manifest")" = "{}" ]; then
      echo "::error::no key in a partial manifest at $manifest, so nothing the app declared in it was checked"
      exit 1
    fi
    wrong=$(jq -rn --arg file "$file" --argjson declared "$(json "$manifest")" --argjson own "$(json "$own")" \
      --argjson built "$(json "$app/Info.plist")" '
      def entries($key): (. // []) | if $key == "CFBundleURLTypes" then [.[].CFBundleURLSchemes[]?] else . end | sort;
      $declared | to_entries[] | .key as $key
      | if (.value | type) == "array" and ($file == "Capabilities.plist" or $key == "UIRequiredDeviceCapabilities")
        then { want: ((.value | entries($key)) + ($own[$key] | entries($key)) | unique), got: ($built[$key] | entries($key)) }
        elif $file == "Facts.plist" then { want: .value, got: $built[$key] }
        else { want: (if $own | has($key) then $own[$key] else .value end), got: $built[$key] } end
      | select(.want != .got) | "\($key): \(.got) where it should be \(.want)"')
    if [ -n "$wrong" ]; then
      echo "::error::$app/Info.plist does not carry what $manifest and the app's own Info.plist say:"
      echo "$wrong"
      exit 1
    fi
    echo "Declared and in the Info.plist: $(json "$manifest" | jq -r 'keys | join(", ")')."
  done
  schemes=$(json "$declared/Capabilities.plist" | jq -r '.CFBundleURLTypes[]?.CFBundleURLSchemes[]?')
fi

runtime=${EQ_IOS_RUNTIME:-$(xcrun simctl list runtimes --json | jq -r '
  [.runtimes[] | select(.platform == "iOS" and .isAvailable)]
  | sort_by(.version | split(".") | map(tonumber)) | last | .identifier // empty')}
if [ -z "$runtime" ]; then
  echo "::error::no iOS simulator runtime is installed"
  exit 1
fi
# The runtime lists the phones it supports newest first.
devicetype=$(xcrun simctl list runtimes --json | jq -r --arg runtime "$runtime" '
  [.runtimes[] | select(.identifier == $runtime) | .supportedDeviceTypes[]
   | select(.productFamily == "iPhone") | .identifier] | first // empty')
if [ -z "$devicetype" ]; then
  echo "::error::$runtime supports no iPhone"
  exit 1
fi

udid=$(xcrun simctl create "eq-ios-launch-$$" "$devicetype" "$runtime")
trap 'xcrun simctl shutdown "$udid" >/dev/null 2>&1 || true; xcrun simctl delete "$udid" >/dev/null 2>&1 || true' EXIT
echo "Simulator: $udid ($devicetype on $runtime)."
xcrun simctl boot "$udid"
xcrun simctl bootstatus "$udid" -b >/dev/null
xcrun simctl install "$udid" "$app"

# The app's own lines in the simulator's log, and only the process that was just launched: the one
# before it printed the same line a second earlier, and a log read by time alone would take it for this
# one's.
app_log() {
  xcrun simctl spawn "$udid" log show --start "$start" --style compact \
    --predicate "processID == $pid" 2>/dev/null || true
}

# Whether the app's process is still there. An app that crashed at launch, the defect this step
# exists for, is reported now rather than after the whole wait.
running() {
  xcrun simctl spawn "$udid" launchctl list 2>/dev/null \
    | awk -v label="UIKitApplication:$bundle[" 'index($3, label) == 1 && $1 != "-" { found = 1 } END { exit !found }'
}

# launch_and_check <screen> <what it shows>
#
# Launches the app on a screen of the Wallet (the first launch's own, when none is named), waits for
# the line the controller prints after its last frame, and fails unless it is there. The line exists
# only when the process stayed up through its frames AND the keyboard's first look at whatever the
# screen puts the caret in, which is read after every frame: an app that died on the way, an
# uncaught exception in the shell included, never prints it.
#
# And only when nothing was CONTAINED and no face went missing: those it appends to the same line, so
# the line is matched to its end. Polled, because a cold simulator takes its time. Matched on a
# here-string, never `| grep -q`: under pipefail a grep that stops at the first match can fail the
# pipeline it stopped, and read a found line as a missing one.
launch_and_check() {
  local screen=$1 shows=$2
  local done_line="\[photon\] frames presented: $frames\$"
  xcrun simctl terminate "$udid" "$bundle" >/dev/null 2>&1 || true
  start=$(date "+%Y-%m-%d %H:%M:%S")
  local launched
  if [ -n "$screen" ]; then
    launched=$(SIMCTL_CHILD_screen="$screen" SIMCTL_CHILD_Eq__Photon__MaxFrames=$frames xcrun simctl launch "$udid" "$bundle")
  else
    launched=$(SIMCTL_CHILD_Eq__Photon__MaxFrames=$frames xcrun simctl launch "$udid" "$bundle")
  fi
  echo "$launched"
  pid=${launched##*: }
  case "$pid" in
    '' | *[!0-9]*) echo "::error::simctl did not say which process it launched: $launched"; exit 1 ;;
  esac

  log=""
  for _ in $(seq 1 120); do
    log=$(app_log)
    if grep -qE "\[photon\] frames presented: " <<<"$log"; then break; fi
    if ! running; then
      sleep 2
      log=$(app_log)
      echo "::error::$bundle is no longer running on $runtime."
      break
    fi
    sleep 2
  done

  grep -F "[photon]" <<<"$log" || true

  if ! grep -qE "$done_line" <<<"$log"; then
    echo "::error::$bundle did not present $frames clean frames on $runtime showing $shows. The last of its log:"
    tail -40 <<<"$log"
    exit 1
  fi
  if grep -qF "no UIScene configuration" <<<"$log"; then
    echo "::error::UIKit could not find the scene configuration the app delegate named:"
    grep -F "no UIScene configuration" <<<"$log"
    exit 1
  fi
  echo "$bundle presented $frames frames on $runtime showing $shows."
}

launch_and_check "" "its first screen, under the scene life cycle"

# A screen that puts the caret in a text field on its first frames: the Wallet's Detail opens a sheet
# whose modal focus lands on its amount field, so the phone's keyboard is configured for a field that
# asks no autofill. Not a screen that merely HAS a field (that waits for a tap): an app that closed
# on the keyboard's first description of one (#2047) passed the screen above and died on this one.
launch_and_check Detail "a text field with the caret in it"

# A link on a scheme the app declared in C# opens it (#777, #2658). The app is closed first, so the process that is
# there afterwards is the one the link started. simctl fails when no app answers the scheme. The first link of a scheme
# would wait on "Open in Wallet?", a question for a person, so the simulator is told the answer the way it keeps one.
for scheme in $schemes; do
  xcrun simctl terminate "$udid" "$bundle" >/dev/null 2>&1 || true
  xcrun simctl spawn "$udid" defaults write com.apple.launchservices.schemeapproval \
    "com.apple.CoreSimulator.CoreSimulatorBridge-->$scheme" -string "$bundle"
  if ! xcrun simctl openurl "$udid" "$scheme://check"; then
    echo "::error::nothing on the simulator answers $scheme://, which $bundle declared"
    exit 1
  fi
  for _ in $(seq 1 30); do if running; then break; fi; sleep 1; done
  if ! running; then
    echo "::error::a link on $scheme:// did not open $bundle"
    exit 1
  fi
  echo "A link on $scheme:// opened $bundle."
done
