#!/bin/bash
# mac.sh: opens the probe's window, drives it with the system's own events and keeps a picture of each step.
D=$(cd "$(dirname "$0")" && pwd); O=${RUNNER_TEMP:-$D}/out; mkdir -p "$O"; cd "$D"; bad=0
swiftc drive.swift -o drive 2>"$O/swiftc.log" || { cat "$O/swiftc.log"; exit 2; }
dotnet build NotesProbe.csproj -v q -nologo > "$O/build.log" 2>&1 || { grep -E "error" "$O/build.log" | sort -u | head; exit 2; }
echo "trusted $(./drive trusted)"; system_profiler SPDisplaysDataType | grep -E "Resolution|Metal"
dotnet bin/Debug/net10.0/NotesProbe.dll > "$O/app.log" 2>&1 & pid=$!
for i in $(seq 40); do w=$(./drive window $pid | grep "layer=0" | head -1); [ -n "$w" ] && break; sleep 0.5; done
echo "window $w"; [ -n "$w" ] || { cat "$O/app.log"; exit 3; }
get() { echo "$w" | sed -E "s/.*(^| )$1=([0-9.-]+).*/\2/"; }
id=$(get id); X=$(get x | cut -d. -f1); H=$(get h | cut -d. -f1); Y=$(( $(get y | cut -d. -f1) + H - 480 ))
at() { ./drive "$1" $((X + $2)) $((Y + $3)); }
shot() { sleep "${2:-0.6}"; screencapture -x -o -l "$id" "$O/$1.png"; }
key() { for k in "$@"; do ./drive key "$k"; done; }
said() { grep -qE "$1" "$O/app.log" && echo "ok   $2" || { echo "FAIL $2"; bad=1; }; }
./drive activate $pid; sleep 1; shot 00-page
at click 100 60; sleep 0.4; at click 100 60; sleep 0.4
key 34 17 14 46; for i in 1 2 3 4 5; do screencapture -x -o -l "$id" "$O/01-typing-$i.png"; done   # i t e m
shot 02-list; said "top: item" "the letters reach the editor"
key 125 125 125; shot 03-three-down
at move 500 400; ./drive scroll 20; shot 04-scrolled-20; ./drive scroll 60; shot 05-line-out; ./drive scroll -80; shot 06-line-back
# Rows start under the line: the seventh is over the field and the button under the editor.
at click 60 190; shot 07-row-pressed; said "top: Item" "a row past the editor's edge takes its press"
grep -qE "^[0-9]+ (button|field)" "$O/app.log" && { echo "FAIL the field or the button under the list heard the press"; bad=1; } || echo "ok   nothing under the list heard the press"
at move 40 60; shot 08-card 1.2; at move 60 85; shot 09-card-kept 0.8; at move 600 470; shot 10-card-gone 1
./drive scroll 330; shot 11-foot
at click 100 "${FOOT:-400}"; sleep 0.3; at click 100 "${FOOT:-400}"; key 34 17; shot 12-list-above; key 53; shot 13-escape
kill -0 $pid 2>/dev/null && echo "ok   the window still stands" || { echo "FAIL the window closed"; bad=1; }
kill $pid 2>/dev/null; echo "-- app"; tail -30 "$O/app.log"; exit $bad
