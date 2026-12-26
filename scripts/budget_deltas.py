"""What the release's folds of the two recorded budgets share (#1489, #2878): reading every change's delta, whole or
not at all, saying what each bought, and removing them once they are folded. fold-runtime-budget.sh and
fold-document-budget.sh put this folder on PYTHONPATH and import it.
"""
import json
import os
import sys


def is_bytes(value):
    """Whether a JSON value is a count of bytes: an integer, which JSON's true is not."""
    return isinstance(value, int) and not isinstance(value, bool)


def read(folder):
    """Every delta in `folder`, as (change, delta), by the change's name. One file that is not a delta ends the fold
    before it has written anything."""
    deltas = []
    for name in sorted(os.listdir(folder)) if os.path.isdir(folder) else []:
        if not name.endswith(".json"):
            continue
        with open(os.path.join(folder, name), encoding="utf-8") as handle:
            delta = json.load(handle)
        if not is_bytes(delta.get("deltaBytes")) or not str(delta.get("bought", "")).strip():
            sys.exit(f"{name} is not a delta: it needs an integer deltaBytes and a bought that says what they bought")
        routes = delta.get("routes", {})
        if not isinstance(routes, dict) or not all(is_bytes(bytes) for bytes in routes.values()):
            sys.exit(f"{name} is not a delta: its routes are each an integer, the bytes the route moved by")
        deltas.append((name[:-len(".json")], delta))
    return deltas


def remove(folder, deltas):
    """Removes the files the fold has written into the base."""
    for change, _ in deltas:
        os.remove(os.path.join(folder, change + ".json"))
