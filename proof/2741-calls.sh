. "$GITHUB_WORKSPACE/proof/publish.sh"
echo "| kind | calls | not 200 | median ms | p99 ms | slowest ms | past 250 ms |"
time timeout 2400 dotnet "$A/stall/Stall.dll" calls "$A" "$O" 2000
grep -c "ServerActionsEndpoint\[0\]" "$O/calls/equantic-ui.log"
rm -f "$O/calls/equantic-ui.log.full"; tail -c 200000 "$O/calls/equantic-ui.log" > "$O/calls/tail.log"; rm "$O/calls/equantic-ui.log"
