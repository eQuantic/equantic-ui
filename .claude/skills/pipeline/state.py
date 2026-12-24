#!/usr/bin/env python3
"""A delivery's state.json, read and written in one short command, so the orchestrator never spends its
turns writing or reading JSON by hand (#2423).

    state.py <folder> show                                   # the delivery in a few lines
    state.py <folder> stage <name> <status> [--agent-id ID] [--report PATH]
    state.py <folder> step <stage> <agent name> <tokens> <tool_uses> <duration_ms>
    state.py <folder> set <key.path> <json value | now>
    state.py <folder> add <key.path> <json value | now>       # appends to a list
    state.py --self-test

<folder> is the delivery's `.claude/pipelines/<issue>-<slug>/`. A stage's status is one of
pending, in_progress, completed, failed or not_applicable; `in_progress` stamps the stage's start under
`measures.stages.<name>` the first time, `completed` and `failed` its end. `step` records what an
agent's answer reported (its `<usage>`), the shape the board reads, and a resumed agent's next answer is
kept beside the first as `<agent name> (2)`. `now` is the current UTC moment.
Every write replaces the file whole, so a reader never sees half of one.
"""

import datetime
import json
import os
import shutil
import sys
import tempfile

STATUSES = ("pending", "in_progress", "completed", "failed", "not_applicable")


def now():
    return datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def load(folder):
    with open(os.path.join(folder, "state.json"), encoding="utf-8") as f:
        state = json.load(f)
    if not isinstance(state, dict):
        raise ValueError("state.json is not an object")
    return state


def save(folder, state):
    path = os.path.join(folder, "state.json")
    fd, temp = tempfile.mkstemp(dir=folder, prefix=".state-", suffix=".json")
    with os.fdopen(fd, "w", encoding="utf-8") as f:
        json.dump(state, f, indent=2, ensure_ascii=False)
        f.write("\n")
    os.replace(temp, path)


def node(state, path, create=True):
    """The object that holds the last key of `a.b.c`, a missing one made on the way; a key that holds
    anything but an object is refused, never replaced (`stages` is a list, `pull_request` a number)."""
    keys = path.split(".")
    here = state
    for key in keys[:-1]:
        if key not in here:
            if not create:
                return None, keys[-1]
            here[key] = {}
        elif not isinstance(here[key], dict):
            raise ValueError(f"{key!r} in {path!r} is not an object: write it whole, or `stage` for a stage")
        here = here[key]
    return here, keys[-1]


def value(text):
    """`now`; JSON when it reads as an object, a list, a quoted string, true, false or null; else the text
    as it is. A bare number stays text, so a commit like `1234e56` is never a float: the board counts a
    string of digits as it counts an integer."""
    if text == "now":
        return now()
    if text[:1] in ("{", "[", '"') or text in ("true", "false", "null"):
        try:
            return json.loads(text)
        except ValueError:
            pass
    return text


def stage(state, name, status, agent_id=None, report=None):
    if status not in STATUSES:
        raise ValueError(f"status {status!r} is not one of {', '.join(STATUSES)}")
    entries = state.setdefault("stages", [])
    entry = next((e for e in entries if isinstance(e, dict) and e.get("name") == name), None)
    if entry is None:
        raise ValueError(f"no stage named {name!r}: the stages are copied from the registry at intake")
    entry["status"] = status
    if agent_id:
        entry["agent_id"] = agent_id
    if report:
        entry["report"] = report
    measures = state.setdefault("measures", {}).setdefault("stages", {}).setdefault(name, {})
    if status == "in_progress":
        measures.setdefault("started", now())
        measures.pop("ended", None)  # a stage run again is open until it ends again
    elif status in ("completed", "failed"):
        measures["ended"] = now()


def step(state, stage_name, name, tokens, tool_uses, duration_ms):
    """One agent's answer, under the agent's own name (`2423-engineer-2`). A resumed agent answers again
    under the same name: each answer is kept, the second as `2423-engineer-2 (2)`, so none loses its tokens."""
    measures = state.setdefault("measures", {}).setdefault("stages", {}).setdefault(stage_name, {})
    key, answer = name, 1
    while key in measures:
        answer += 1
        key = f"{name} ({answer})"
    measures[key] = {"tokens": int(tokens), "tool_uses": int(tool_uses), "duration_ms": int(duration_ms)}


def show(state):
    lines = [f"#{state.get('issue')} {state.get('pipeline')}{' (high effort)' if state.get('high_effort') else ''}"
             f" · {state.get('branch')} · {state.get('worktree')}"]
    for e in state.get("stages") or []:
        if isinstance(e, dict):
            agent = f" agent {e['agent_id']}" if e.get("agent_id") else ""
            lines.append(f"  {e.get('status', '?'):14} {e.get('name')}{agent}")
    measures = state.get("measures") if isinstance(state.get("measures"), dict) else {}
    ship = [f"{k} {measures[k]}" for k in ("pr_opened", "queued", "merged") if measures.get(k)]
    extra = [f"pull request #{state['pull_request']}"] if state.get("pull_request") else []
    extra += [f"gate round {state['gate_round']}"] if state.get("gate_round") else []
    lines.append("  " + (" · ".join(extra + ship) or "not shipped"))
    return "\n".join(lines)


def run(argv):
    folder, verb, rest = argv[0], argv[1], argv[2:]
    state = load(folder)
    if verb == "show" and not rest:
        print(show(state))
        return 0
    if verb == "stage" and len(rest) >= 2:
        options = dict(zip(rest[2::2], rest[3::2]))
        if set(options) - {"--agent-id", "--report"} or len(rest) % 2:
            raise ValueError("stage takes --agent-id and --report only")
        stage(state, rest[0], rest[1], options.get("--agent-id"), options.get("--report"))
    elif verb == "step" and len(rest) == 5:
        step(state, *rest)
    elif verb in ("set", "add") and len(rest) == 2:
        holder, key = node(state, rest[0])
        if verb == "set":
            holder[key] = value(rest[1])
        else:
            if not isinstance(holder.get(key), list):
                holder[key] = [] if holder.get(key) in (None, "") else [holder[key]]
            holder[key].append(value(rest[1]))
    else:
        print(__doc__, file=sys.stderr)
        return 2
    save(folder, state)
    return 0


def self_test():
    failures = []

    def check(case, ok):
        if not ok:
            failures.append(case)

    folder = tempfile.mkdtemp(prefix="pipeline-state-")
    try:
        save(folder, {"issue": 7, "pipeline": "bugfix", "branch": "fix/x", "worktree": "/w",
                      "stages": [{"name": "Diagnose", "agent": "debugger", "status": "pending"},
                                 {"name": "Fix", "agent": "engineer", "status": "pending"}]})
        run([folder, "stage", "Diagnose", "in_progress", "--agent-id", "a1"])
        first = "2000-01-01T00:00:00Z"  # a moment no second call can stamp again
        run([folder, "set", "measures.stages.Diagnose.started", f'"{first}"'])
        run([folder, "stage", "Diagnose", "in_progress"])
        state = load(folder)
        check("in_progress stamps the start once, and keeps the agent's id",
              state["measures"]["stages"]["Diagnose"]["started"] == first and state["stages"][0]["agent_id"] == "a1")
        run([folder, "stage", "Diagnose", "completed", "--report", "diagnose.md"])
        run([folder, "stage", "Diagnose", "in_progress"])
        check("a stage run again is open: its old end is gone", "ended" not in load(folder)["measures"]["stages"]["Diagnose"])
        run([folder, "stage", "Diagnose", "completed", "--report", "diagnose.md"])
        run([folder, "step", "Diagnose", "debugger", "84430", "30", "60000"])
        state = load(folder)
        diagnose = state["measures"]["stages"]["Diagnose"]
        check("completed stamps the end and the report",
              "ended" in diagnose and state["stages"][0] == {"name": "Diagnose", "agent": "debugger", "status": "completed",
                                                             "agent_id": "a1", "report": "diagnose.md"})
        check("a step is the shape the board reads as one",
              diagnose["debugger"] == {"tokens": 84430, "tool_uses": 30, "duration_ms": 60000})
        run([folder, "step", "Diagnose", "debugger", "200", "2", "3"])
        run([folder, "step", "Diagnose", "debugger", "300", "3", "4"])
        diagnose = load(folder)["measures"]["stages"]["Diagnose"]
        check("a resumed agent's answers are all kept",
              [diagnose.get(k, {}).get("tokens") for k in ("debugger", "debugger (2)", "debugger (3)")] == [84430, 200, 300])
        run([folder, "set", "measures.pr_opened", "now"])
        run([folder, "set", "pull_request", "12"])
        run([folder, "set", "last_ci.commit", "1234e56"])
        run([folder, "set", "last_ci.ok", "true"])
        run([folder, "add", "measures.queue_exits", '{"job": "samples", "cause": "flake"}'])
        run([folder, "add", "measures.queue_exits", '{"job": "macos"}'])
        state = load(folder)
        check("set takes JSON and now, and add appends",
              state["pull_request"] == "12" and state["measures"]["pr_opened"].endswith("Z")
              and state["last_ci"] == {"commit": "1234e56", "ok": True}
              and [x["job"] for x in state["measures"]["queue_exits"]] == ["samples", "macos"])
        text = show(state)
        check("show names the stages, the agent and the pull request",
              "completed      Diagnose agent a1" in text and "pending        Fix" in text and "pull request #12" in text)
        for bad in (["stage", "Nope", "completed"], ["stage", "Fix", "done"], ["stage", "Fix", "failed", "--who", "x"],
                    ["set", "stages.Fix.status", "completed"], ["set", "pull_request.n", "5"],
                    ["step", "Diagnose", "debugger", "many", "1", "1"]):
            try:
                run([folder] + bad)
                check(f"{bad} is refused", False)
            except ValueError:
                pass
        check("a refused write leaves the state as it was", load(folder) == state)
        check("no temporary file is left beside the state", os.listdir(folder) == ["state.json"])
    except Exception as error:  # a case that raises fails the self-test, named
        failures.append(f"raised {type(error).__name__}: {error}")
    finally:
        shutil.rmtree(folder, ignore_errors=True)
    for case in failures:
        print(f"FAIL {case}")
    print(f"{'failed' if failures else 'passed'}: {len(failures)} case(s) failed")
    return 1 if failures else 0


def main(argv):
    if argv == ["--self-test"]:
        return self_test()
    if len(argv) < 2:
        print(__doc__, file=sys.stderr)
        return 2
    try:
        return run(argv)
    except (OSError, ValueError) as error:
        print(f"state.py: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
