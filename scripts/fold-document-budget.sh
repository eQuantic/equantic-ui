#!/usr/bin/env bash
# The release's fold of the documents' budget (#2878): every change's delta, in
# tests/eQuantic.UI.Server.Tests/Budgets/documents/changes/<change>.json, is added to the record of each
# route the dashboard sample declares, in Budgets/documents/<route>.json, and the delta files go. Run
# beside fold-runtime-budget.sh, fold-ledger.sh and `public-api.sh ship`, in the release commit.
#
#   ./scripts/fold-document-budget.sh [root]
#
# A delta's `deltaBytes` is what every route moved by, and its `routes` names the ones that moved by
# something else. The fold prints each delta with what it bought, for the release notes. A route a delta
# names and no record holds is a page that is gone, and is dropped. A page added since the last release was
# recorded with some of the deltas in its size, and its record's `holds` names them: those are not added to
# it, and the name goes with them. A file that is not a delta stops the fold before it writes anything.
set -euo pipefail

scripts="$(cd "$(dirname "$0")" && pwd)"
root="${1:-$(dirname "$scripts")}"

PYTHONPATH="$scripts" PYTHONDONTWRITEBYTECODE=1 python3 - "$root/tests/eQuantic.UI.Server.Tests/Budgets/documents" <<'PY'
import json
import os
import sys

import budget_deltas

records = sys.argv[1]
folder = os.path.join(records, "changes")
deltas = budget_deltas.read(folder)
if not deltas:
    print("No delta to fold: every document's record stays as it is.")
    sys.exit(0)

for change, delta in deltas:
    routes = delta.get("routes", {})
    others = f", and {len(routes)} route(s) by their own" if routes else ""
    print(f"  {delta['deltaBytes']:+,} bytes a document{others}  {change}: {delta['bought']}")

folded = []
for name in sorted(name for name in os.listdir(records) if name.endswith(".json")):
    path = os.path.join(records, name)
    with open(path, encoding="utf-8") as handle:
        record = json.load(handle)
    holds = record.get("holds", [])
    moved = sum(delta.get("routes", {}).get(record["route"], delta["deltaBytes"]) for change, delta in deltas if change not in holds)
    folded.append((path, {"route": record["route"], "bytes": record["bytes"] + moved}, moved or holds))

for path, record, moved in folded:
    if moved:
        with open(path, "w", encoding="utf-8") as handle:
            handle.write(json.dumps(record, indent=2) + "\n")
budget_deltas.remove(folder, deltas)
print(f"Folded {len(deltas)} delta(s) into the records of {sum(1 for _, _, moved in folded if moved)} of {len(folded)} document(s).")
PY
