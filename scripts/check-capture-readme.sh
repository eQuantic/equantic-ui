#!/usr/bin/env bash
# Runs the phone targets of scripts/capture-readme.sh against stubs of the programs they start, and
# asserts that a picture which cannot be taken stops the target at once, saying why (#1198):
#
#   a python3 with no Pillow      said before anything is built
#   a screenshot that fails       the simulator's or the emulator's own words, after one try
#   a check that refuses          its own reason, after one try
#   a picture of nothing          waited out, the one refusal another picture cures
#   the simulator's screenshot    written where the simulator may write, then moved into the raw folder
#   the simulator staged          its status bar, and the keyboard's introduction marked as seen
#   the emulator staged           its status bar commanded once it allows its demo mode, never before (#2654)
#   a bar that never allows it    said by name, with no picture taken and the settings put back
#   a splash screen               waited out, and said by name when it never goes
#   an Android that cannot say    refused before anything is built, naming the one it needs
#   a flag the emulator refuses   the emulator's own words, with no picture taken
#
# Both causes were found on a Mac with the repository on an external volume, where the simulator could
# not write under /Volumes and the python3 had no Pillow. Each was sent to /dev/null, so the target ended
# after a minute of retries with "no capture there", or with no line at all. A real simulator is slow and
# none runs in CI, so the stubs stand in for xcrun, python3, dotnet, uname and sleep, and each case reads
# what a stub wrote to show it ran. CI's publish-packages job runs it beside the other script checks.
#
#   ./scripts/check-capture-readme.sh
set -uo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
failures=0

failed() {
  echo "FAIL: $*" >&2
  failures=$((failures + 1))
}

# A folder of stubs for CASE, first on PATH, and a raw folder of its own. Each stub appends a line to
# calls/<its name> when it runs, so a case counts what ran.
fixture() {
  case_dir="$work/$1"
  stubs="$case_dir/stub"
  raw="$case_dir/raw"
  mkdir -p "$stubs" "$raw" "$case_dir/calls" "$case_dir/tmp"
  # The answers the stub check gives, one a line, read in turn; the last one holds after.
  : > "$case_dir/checks"

  cat > "$stubs/python3" <<EOF
#!/usr/bin/env bash
echo "\$*" >> "$case_dir/calls/python3"
case "\$2" in
  ready)
    if [ -f "$case_dir/no-pillow" ]; then
      echo "readme-captures.py needs Pillow: python3 -m pip install pillow" >&2
      exit 1
    fi
    exit 0 ;;
  check)
    asked=\$(grep -c '' "$case_dir/calls/python3")
    answer=\$(sed -n "\${asked}p" "$case_dir/checks")
    [ -n "\$answer" ] || answer=\$(tail -1 "$case_dir/checks")
    case "\$answer" in
      0) exit 0 ;;
      3) echo "\$3: a picture of nothing (2 colours under its status bar). Take it again" >&2; exit 3 ;;
      *) echo "\$3: cannot identify image file" >&2; exit 1 ;;
    esac ;;
esac
exit 0
EOF

  # xcrun: a screenshot written to the path it is handed, or refused with the simulator's words.
  cat > "$stubs/xcrun" <<EOF
#!/usr/bin/env bash
echo "\$*" >> "$case_dir/calls/xcrun"
if [ "\$1 \$2 \$4" = "simctl io screenshot" ]; then
  target="\${@: -1}"
  echo "\$target" >> "$case_dir/written-to"
  if [ -f "$case_dir/screenshot-refused" ]; then
    echo "An error was encountered processing the command (domain=NSCocoaErrorDomain, code=513): You don't have permission to save the file." >&2
    exit 1
  fi
  printf 'PNG of the Wallet' > "\$target"
fi
exit 0
EOF

  printf '#!/usr/bin/env bash\necho "$*" >> "%s/calls/dotnet"\nexit 0\n' "$case_dir" > "$stubs/dotnet"
  printf '#!/usr/bin/env bash\n[ "${1:-}" = -m ] && echo arm64 || echo Darwin\n' > "$stubs/uname"
  printf '#!/usr/bin/env bash\necho "$*" >> "%s/calls/sleep"\n' "$case_dir" > "$stubs/sleep"
  chmod +x "$stubs"/*
}

# Runs COMMAND... with the stubs first on PATH and capture-readme.sh's functions sourced, in a shell of
# its own, and keeps its exit and what it said.
captured() {
  (
    export PATH="$stubs:$PATH" EQ_README_RAW="$raw" TMPDIR="$case_dir/tmp"
    # shellcheck source=capture-readme.sh
    source "$root/scripts/capture-readme.sh"
    "$@"
  ) > "$case_dir/out" 2>&1
  status=$?
}

calls() { [ -f "$case_dir/calls/$1" ] && grep -c '' "$case_dir/calls/$1" || echo 0; }
said() { grep -qF -- "$1" "$case_dir/out"; }

# 1. No Pillow: the target stops before it builds anything, and says Pillow. The script is RUN here, not
#    sourced, since the question is asked where the targets are taken.
fixture no-pillow
touch "$case_dir/no-pillow"
(
  export PATH="$stubs:$PATH" EQ_README_RAW="$raw" TMPDIR="$case_dir/tmp"
  "$root/scripts/capture-readme.sh" ios
) > "$case_dir/out" 2>&1
status=$?
[ "$status" -ne 0 ] || failed "no Pillow: the ios target passed"
said "needs Pillow" || failed "no Pillow: the target did not say Pillow: $(cat "$case_dir/out")"
[ "$(calls dotnet)" -eq 0 ] || failed "no Pillow: the Wallet was built before Pillow was asked for"

# 2. The simulator refuses the screenshot: the target stops after one try, with the simulator's words.
fixture screenshot-refused
touch "$case_dir/screenshot-refused"
captured when_drawn "$raw/ios-dark-home.png" ios_photograph probe-udid
[ "$status" -ne 0 ] || failed "a refused screenshot: the capture passed"
said "You don't have permission to save the file" || failed "a refused screenshot: the simulator's words were not said: $(cat "$case_dir/out")"
[ "$(calls xcrun)" -eq 1 ] || failed "a refused screenshot: it was tried $(calls xcrun) times, where one try says why"

# 2b. The emulator refuses its screenshot: the same, with adb's words.
fixture emulator-refused
printf '#!/usr/bin/env bash\necho "$*" >> "%s/calls/adb"\n[ "$1" = exec-out ] || exit 0\necho "error: closed" >&2\nexit 1\n' "$case_dir" > "$stubs/adb"
chmod +x "$stubs/adb"
captured when_drawn "$raw/android-dark-cards.png" android_photograph
[ "$status" -ne 0 ] || failed "a refused emulator screenshot: the capture passed"
said "error: closed" || failed "a refused emulator screenshot: adb's words were not said: $(cat "$case_dir/out")"
[ "$(grep -c '^exec-out' "$case_dir/calls/adb")" -eq 1 ] \
  || failed "a refused emulator screenshot: it was tried $(grep -c '^exec-out' "$case_dir/calls/adb") times, where one try says why"

# 3. The screenshot is written where the simulator may write, and moved into the raw folder.
fixture written-then-moved
echo 0 > "$case_dir/checks"
captured when_drawn "$raw/ios-dark-home.png" ios_photograph probe-udid
[ "$status" -eq 0 ] || failed "a screenshot: the capture failed: $(cat "$case_dir/out")"
[ "$(cat "$raw/ios-dark-home.png" 2> /dev/null)" = "PNG of the Wallet" ] || failed "a screenshot: the raw folder holds no picture"
case "$(head -1 "$case_dir/written-to")" in
  "$case_dir/tmp/"*) ;;
  *) failed "a screenshot: the simulator wrote to $(head -1 "$case_dir/written-to"), not to the temporary directory" ;;
esac
[ -z "$(ls -A "$case_dir/tmp")" ] || failed "a screenshot: the temporary folder was left behind: $(ls -A "$case_dir/tmp")"

# 4. A check that refuses for a reason another picture would not cure: one try, and its reason.
fixture check-refused
echo 1 > "$case_dir/checks"
captured when_drawn "$raw/ios-dark-home.png" ios_photograph probe-udid
[ "$status" -ne 0 ] || failed "a refusing check: the capture passed"
said "cannot identify image file" || failed "a refusing check: its reason was not said: $(cat "$case_dir/out")"
[ "$(calls xcrun)" -eq 1 ] || failed "a refusing check: it was tried $(calls xcrun) times, where one try says why"

# 5. A picture of nothing is an app that has not drawn yet: it is waited out, and the capture passes.
fixture nothing-drawn
printf '3\n3\n0\n' > "$case_dir/checks"
captured when_drawn "$raw/ios-dark-home.png" ios_photograph probe-udid
[ "$status" -eq 0 ] || failed "a picture of nothing: the capture was not waited out: $(cat "$case_dir/out")"
[ "$(calls xcrun)" -eq 4 ] || failed "a picture of nothing: $(calls xcrun) screenshots, where three tries and the settled one are four"

# 5b. The simulator is staged before the Wallet launches: its status bar, and the keyboard's swipe-to-type
#     introduction marked as seen, which a phone just made shows over the Detail screen's keyboard.
fixture staged
captured ios_stage probe-udid
[ "$status" -eq 0 ] || failed "staging the simulator failed: $(cat "$case_dir/out")"
grep -qxF "simctl status_bar probe-udid override --time 9:41 --batteryState charged --batteryLevel 100 --cellularBars 4 --wifiBars 3" \
  "$case_dir/calls/xcrun" || failed "staging: the status bar was not set: $(cat "$case_dir/calls/xcrun")"
grep -qxF "simctl spawn probe-udid defaults write com.apple.keyboard.preferences DidShowContinuousPathIntroduction -bool true" \
  "$case_dir/calls/xcrun" || failed "staging: the keyboard's introduction was not marked as seen: $(cat "$case_dir/calls/xcrun")"

# An emulator with the Wallet on it, for CASE. Its status bar notices the setting that allows its demo
# mode NOTICES calls after it is written, and drops every command before that, as Android's does; any
# command it takes puts it in demo mode. The Wallet's splash screen is up for the first SPLASH questions
# about its windows after each start. A screenshot says what the screen would show.
emulator() {
  local notices="$1" splash="$2"
  : > "$case_dir/put"
  echo 36 > "$case_dir/sdk"
  echo 16 > "$case_dir/release"
  echo 0 > "$case_dir/checks"
  cat > "$stubs/adb" <<EOF
#!/usr/bin/env bash
echo "\$*" >> "$case_dir/calls/adb"
now=\$(grep -c '' "$case_dir/calls/adb")
put=\$(cat "$case_dir/put")
allowed=false
[ -n "\$put" ] && [ \$((now - put)) -gt $notices ] && allowed=true
in_demo=false
[ -f "$case_dir/in-demo" ] && in_demo=true
asked=\$(cat "$case_dir/asked" 2> /dev/null || echo 0)
case "\$*" in
  get-state) echo device ;;
  "shell getprop ro.build.version.sdk") cat "$case_dir/sdk" ;;
  "shell getprop ro.build.version.release") cat "$case_dir/release" ;;
  "shell cmd statusbar send-disable-flag notification-icons")
    [ ! -f "$case_dir/flag-refused" ] || { echo "Unknown command: send-disable-flag"; exit 255; } ;;
  "shell pm path "*) echo "package:/data/app/base.apk" ;;
  "shell settings get global sysui_demo_allowed") echo null ;;
  "shell cmd uimode night") echo "Night mode: no" ;;
  "shell cmd package resolve-activity "*) echo "tech.equantic.wallet/crc64.MainActivity" ;;
  "shell settings put global sysui_demo_allowed 1") echo "\$now" > "$case_dir/put" ;;
  *"SystemUIService DemoModeController") printf '      isInDemoMode=%s\n      isDemoModeAllowed=%s\n' "\$in_demo" "\$allowed" ;;
  "shell am broadcast "*)
    [ "\$allowed" = true ] || exit 0
    touch "$case_dir/in-demo"
    case "\$*" in *"command clock -e hhmm 0941") touch "$case_dir/clock" ;; esac ;;
  "shell am start "*) echo 0 > "$case_dir/asked" ;;
  "shell dumpsys window windows")
    echo \$((asked + 1)) > "$case_dir/asked"
    [ "\$asked" -ge $splash ] || echo "  Window #4 Window{4ce1 u0 Splash Screen tech.equantic.wallet}:"
    echo "  Window #5 Window{9a0b u0 tech.equantic.wallet/crc64.MainActivity}:" ;;
  "exec-out screencap -p")
    [ -f "$case_dir/clock" ] && printf '9:41 ' || printf 'the real clock '
    [ "\$asked" -gt $splash ] && printf 'the Wallet' || printf 'the splash screen' ;;
esac
exit 0
EOF
  chmod +x "$stubs/adb"
}

# 5c. The bar notices late: its clock is commanded once it allows its demo mode, and the splash screen is
#     waited out, on both screens.
fixture bar-notices-late
emulator 3 4
EQ_README_ANDROID_INSTALLED=1 captured android
[ "$status" -eq 0 ] || failed "a bar that notices late: the capture failed: $(cat "$case_dir/out")"
for name in transactions cards; do
  shown="$(cat "$raw/android-dark-$name.png" 2> /dev/null)"
  [ "$shown" = "9:41 the Wallet" ] || failed "a bar that notices late: the $name picture shows '$shown', not '9:41 the Wallet'"
done
hidden="$(grep -n 'send-disable-flag notification-icons' "$case_dir/calls/adb" | head -1 | cut -d: -f1)"
first="$(grep -n '^exec-out' "$case_dir/calls/adb" | head -1 | cut -d: -f1)"
[ -n "$hidden" ] && [ "$hidden" -lt "${first:-0}" ] || failed "the notifications' icons were not hidden before the first picture"
grep -qxF 'shell cmd statusbar send-disable-flag none' "$case_dir/calls/adb" || failed "the notifications' icons were not put back"

# 5d. The bar never allows it: the target says so, takes no picture, and puts back what it changed.
fixture bar-never-allows
emulator 100000 0
EQ_README_ANDROID_INSTALLED=1 captured android
[ "$status" -ne 0 ] || failed "a bar that never allows its demo mode: the capture passed"
said "did not allow its demo mode" || failed "a bar that never allows its demo mode: it was not said: $(cat "$case_dir/out")"
grep -q '^exec-out' "$case_dir/calls/adb" && failed "a bar that never allows its demo mode: a picture was taken"
grep -qxF 'shell settings delete global sysui_demo_allowed' "$case_dir/calls/adb" || failed "a bar that never allows its demo mode: the setting was not put back"
grep -qF "shell cmd uimode night 'no'" "$case_dir/calls/adb" || failed "a bar that never allows its demo mode: the night mode was not put back"

# 5e. A splash screen that never goes: said by name, with no picture of it taken.
fixture splash-stays
emulator 0 100000
EQ_README_ANDROID_INSTALLED=1 captured android
[ "$status" -ne 0 ] || failed "a splash screen that stays: the capture passed"
said "did not take its splash screen away" || failed "a splash screen that stays: it was not said: $(cat "$case_dir/out")"
grep -q '^exec-out' "$case_dir/calls/adb" && failed "a splash screen that stays: a picture was taken"

# 5f. An Android whose status bar cannot say whether it is staged: refused at once, naming the one it
#     needs, with nothing built and nothing changed on the emulator.
fixture android-9
emulator 0 0
echo 28 > "$case_dir/sdk"
echo 9 > "$case_dir/release"
EQ_README_ANDROID_INSTALLED=1 captured android
[ "$status" -ne 0 ] || failed "Android 9: the capture passed"
said "runs Android 9" && said "Android 12 or later" || failed "Android 9: the version it needs was not said: $(cat "$case_dir/out")"
[ "$(calls dotnet)" -eq 0 ] && [ "$(calls sleep)" -eq 0 ] || failed "Android 9: it was built or waited for before it was refused"
grep -qE '^(exec-out|shell (settings put|cmd uimode night yes))' "$case_dir/calls/adb" && failed "Android 9: the emulator was changed or photographed"

# 5g. A status bar that refuses the flag: the emulator's own words, not a script that ends in silence.
fixture flag-refused
emulator 0 0
touch "$case_dir/flag-refused"
EQ_README_ANDROID_INSTALLED=1 captured android
[ "$status" -ne 0 ] || failed "a refused flag: the capture passed"
said "Unknown command: send-disable-flag" || failed "a refused flag: the emulator's words were not said: $(cat "$case_dir/out")"
grep -q '^exec-out' "$case_dir/calls/adb" && failed "a refused flag: a picture was taken"

# 6. The exit the check gives a picture of nothing is one number in both files.
in_shell="$(sed -n 's/^NOTHING_DRAWN=\([0-9]*\)$/\1/p' "$root/scripts/capture-readme.sh")"
in_python="$(sed -n 's/^NOTHING_DRAWN = \([0-9]*\)$/\1/p' "$root/scripts/readme-captures.py")"
[ -n "$in_shell" ] && [ "$in_shell" = "$in_python" ] \
  || failed "NOTHING_DRAWN is '${in_shell}' in capture-readme.sh and '${in_python}' in readme-captures.py"

if [ "$failures" -ne 0 ]; then
  echo "$failures case(s) failed" >&2
  exit 1
fi
echo "capture-readme: every case holds"
