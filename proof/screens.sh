#!/bin/bash
# screens.sh: the design tests on this runner, over the branch and the fix beside this file.
set -o pipefail
git apply --ignore-whitespace "$GITHUB_WORKSPACE/proof/fix.patch" || exit 1
git diff --stat
dotnet build tests/eQuantic.UI.Design.Tests -c Release -nologo -v q 2>&1 | tail -5 || exit 1
dotnet test tests/eQuantic.UI.Design.Tests -c Release --no-build --nologo 2>&1 | tee "$GITHUB_WORKSPACE/out/test.txt" | grep -E "^ +Failed |^(Passed|Failed)!|Error Message" -A3 | cut -c1-900 | head -80
