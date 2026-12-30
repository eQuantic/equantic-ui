#!/bin/bash
# Declares the change's public API on a host with no iOS workload: public-api.sh reads every project the change touches in one
# build, and one that cannot be restored here takes the others with it. The two shells are put back to where main has them while
# it reads the rest, and come back after.  api.sh <log>
o=$1; base=$(git merge-base HEAD origin/main)
for s in iOS Android; do p=src/eQuantic.UI.Native.Shell.$s; rm -rf "$p"; git checkout -q "$base" -- "$p"; done
./scripts/public-api.sh update > "$o" 2>&1; e=$?
for s in iOS Android; do p=src/eQuantic.UI.Native.Shell.$s; rm -rf "$p"; git checkout -q HEAD -- "$p"; done
git status --short | grep -v '^??' | head -20; git status --short -- src | head -20
exit $e
