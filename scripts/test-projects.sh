#!/usr/bin/env bash
# The test projects under a tree, as CI finds them: every .csproj outside a build's output, sorted, but for
# the apps that build for a phone alone, which no test job can run (#3429). Sourced by
# scripts/test-groups.sh (the Linux and Windows test jobs) and scripts/macos-tests.sh (the macOS one), so
# both job families agree on which projects exist. A `find` that fails fails the caller, rather than
# handing it the part of the tree it reached.
test_projects() {
  local root=${1:-tests} found project
  found=$(find "$root" -name '*.csproj' -not -path '*/bin/*' -not -path '*/obj/*') || return 1
  if [ -z "$found" ]; then return 0; fi
  while IFS= read -r project; do
    if ! builds_for_a_phone_alone "$project"; then printf '%s\n' "$project"; fi
  done <<< "$found" | sort
}

# Whether every framework the project states is a phone's. One that states none is a test project like any
# other, and so is one that targets .NET beside the phone.
builds_for_a_phone_alone() {
  local frameworks
  frameworks=$(sed -nE 's#.*<TargetFrameworks?>([^<]*)</TargetFrameworks?>.*#\1#p' "$1" | tr ';' '\n' | grep '[^[:space:]]') || return 1
  ! grep -qvE -- '-(android|ios)' <<< "$frameworks"
}
