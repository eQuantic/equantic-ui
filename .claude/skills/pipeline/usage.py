#!/usr/bin/env python3
"""What a delivery's agents cost, read from Claude Code's transcripts, and whether to resume one (#2423).

    python3 .claude/skills/pipeline/usage.py <sessions>                 # a row per agent, and the total
    python3 .claude/skills/pipeline/usage.py <sessions> --agent <name>  # one agent: resume it, or start fresh
    python3 .claude/skills/pipeline/usage.py --self-test

<sessions> is every session that orchestrated the delivery, joined by commas: the `sessions` of its
state, each added by the session that started or resumed it (`${CLAUDE_SESSION_ID}`), and one named twice
is read once. An agent named
twice (a fresh reviewer of a later round takes its predecessor's name) is the one that answered last.
The transcripts are under `$CLAUDE_CONFIG_DIR/projects` (`~/.claude/projects` by default); the format is
Claude Code's own and may change, so every field is read defensively and nothing is written.

Input-equivalent weighs a cache read 0.1, a five-minute cache write 1.25 and a one-hour write 2, the
multipliers of Anthropic's prompt caching, so two deliveries compare without a price table. A REBUILD is a
cache write above 50k tokens after an agent's first call: its cache expired while it waited, and it paid
its whole context again.

The resume rule is the skill's ("Resume or start fresh"): resume an agent whose context is under 150k and
whose cache is still warm, its idle time under the lifetime its last write bought (one hour or five
minutes); otherwise a fresh agent of the same type, given the paths, costs less.
"""

import datetime
import glob
import json
import os
import shutil
import sys
import tempfile

REBUILD = 50_000
RESUME_BELOW = 150_000
TTL = {"1h": 3600, "5m": 300}


def config_dir():
    return os.environ.get("CLAUDE_CONFIG_DIR") or os.path.expanduser("~/.claude")


def moment(value):
    try:
        return datetime.datetime.fromisoformat(str(value).replace("Z", "+00:00")).timestamp()
    except ValueError:
        return None


def scan(path):
    """One transcript's calls, each counted once (a streamed answer repeats its id on several lines)."""
    calls, seen = [], set()
    try:
        lines = open(path, encoding="utf-8", errors="replace")
    except OSError:
        return summarise([])
    with lines:
        for line in lines:
            try:
                record = json.loads(line)
            except ValueError:
                continue
            message = record.get("message") if isinstance(record, dict) else None
            if record.get("type") != "assistant" or not isinstance(message, dict):
                continue
            usage, key = message.get("usage"), message.get("id")
            if not isinstance(usage, dict) or key in seen:
                continue
            seen.add(key)
            calls.append((usage, message.get("model") or "", moment(record.get("timestamp"))))
    return summarise(calls)


def number(value):
    return value if isinstance(value, int) and value >= 0 else 0


def summarise(calls):
    r = dict(calls=len(calls), read=0, write5=0, write1h=0, out=0, rebuilds=0, context=0, peak=0,
             model="", last=None, ttl="5m")
    for i, (usage, model, when) in enumerate(calls):
        read = number(usage.get("cache_read_input_tokens")) + number(usage.get("input_tokens"))
        write = number(usage.get("cache_creation_input_tokens"))
        split = usage.get("cache_creation") if isinstance(usage.get("cache_creation"), dict) else {}
        hour = min(number(split.get("ephemeral_1h_input_tokens")), write)
        r["read"] += read
        r["write1h"] += hour
        r["write5"] += write - hour
        r["out"] += number(usage.get("output_tokens"))
        r["context"] = read + write
        r["peak"] = max(r["peak"], r["context"])
        r["model"] = model or r["model"]
        if write:
            r["ttl"] = "1h" if hour else "5m"
        if i > 0 and write > REBUILD:
            r["rebuilds"] += 1
        r["last"] = when if when is not None else r["last"]
    r["equiv"] = 0.1 * r["read"] + 1.25 * r["write5"] + 2 * r["write1h"]
    return r


def transcripts(sessions, config):
    """The rows of every session named, joined by commas; None when one of them has no transcript."""
    rows = []
    for session in dict.fromkeys(s for s in sessions.split(",") if s):  # a session that resumed its own is named twice
        found = session_rows(session, config)
        if found is None:
            return None
        rows += found
    return rows or None


def session_rows(session, config):
    main = glob.glob(os.path.join(glob.escape(config), "projects", "*", glob.escape(session) + ".jsonl"))
    if not main:
        return None
    rows = [("orchestrator", "main", "", main[0])]
    for path in sorted(glob.glob(os.path.join(glob.escape(main[0][: -len(".jsonl")]), "subagents", "agent-*.jsonl"))):
        try:
            with open(path[: -len(".jsonl")] + ".meta.json", encoding="utf-8") as f:
                meta = json.load(f)
        except (OSError, ValueError):
            meta = {}
        meta = meta if isinstance(meta, dict) else {}
        ident = os.path.basename(path)[len("agent-"): -len(".jsonl")]
        name = meta.get("name") or meta.get("agentType") or ident
        rows.append((str(name), str(meta.get("agentType") or ""), ident, path))
    return rows


def table(rows):
    lines = [f"{'agent':32} {'type':20} {'model':20} {'calls':>5} {'ctx k':>6} {'peak k':>6} {'ttl':>3} "
             f"{'rebuilds':>8} {'equiv M':>8}"]
    subs, total, out = [], 0.0, 0
    for name, kind, _, path in rows:
        r = scan(path)
        total += r["equiv"]
        out += r["out"]
        if kind != "main":
            subs.append(r)
        lines.append(f"{name[:32]:32} {kind[:20]:20} {r['model'][:20]:20} {r['calls']:5} {r['context'] / 1e3:6.0f} "
                     f"{r['peak'] / 1e3:6.0f} {r['ttl']:>3} {r['rebuilds']:8} {r['equiv'] / 1e6:8.2f}")
    lines.append(f"TOTAL agents={len(subs)} equiv={total / 1e6:.1f}M out={out / 1e6:.2f}M "
                 f"rebuilds={sum(r['rebuilds'] for r in subs)} "
                 f"agents-above-{RESUME_BELOW // 1000}k={sum(1 for r in subs if r['peak'] > RESUME_BELOW)}")
    return "\n".join(lines)


def verdict(r, now):
    """`resume` or `fresh`, and why, for an agent's last call."""
    idle = None if r["last"] is None else max(0.0, now - r["last"])
    ttl = TTL[r["ttl"]]
    if r["context"] >= RESUME_BELOW:
        why, answer = f"context {r['context'] / 1e3:.0f}k is not under {RESUME_BELOW // 1000}k", "fresh"
    elif idle is None or idle >= ttl:
        why, answer = f"its {r['ttl']} cache is cold", "fresh"
    else:
        why, answer = f"{r['ttl']} cache warm for {(ttl - idle) / 60:.0f} more minutes", "resume"
    shown = "unknown" if idle is None else f"{idle / 60:.0f}m"
    return answer, f"context={r['context'] / 1e3:.0f}k idle={shown} ttl={r['ttl']} calls={r['calls']}: {answer} ({why})"


def one(rows, agent, now):
    hits = [(scan(row[3]), row[0]) for row in rows if agent in (row[0], row[2])]
    if not hits:
        return None
    r, name = max(hits, key=lambda hit: hit[0]["last"] or 0.0)  # the agent of that name that answered last
    return f"{name}: " + verdict(r, now)[1]


def self_test():
    failures = []

    def check(case, ok):
        if not ok:
            failures.append(case)

    def usage(read, write, hour=0):
        return {"cache_read_input_tokens": read, "cache_creation_input_tokens": write, "output_tokens": 10,
                "cache_creation": {"ephemeral_1h_input_tokens": hour, "ephemeral_5m_input_tokens": write - hour}}

    r = summarise([(usage(0, 30_000), "m", 0.0), (usage(30_000, 2_000), "m", 60.0), (usage(0, 120_000), "m", 900.0)])
    check("a write above 50k after the first call is a rebuild, the first call's is not", r["rebuilds"] == 1)
    check("the context is the last call's, the peak the largest", r["context"] == 120_000 and r["peak"] == 120_000)
    check("five-minute writes weigh 1.25 and reads 0.1",
          abs(r["equiv"] - (0.1 * 30_000 + 1.25 * 152_000)) < 1e-6 and r["ttl"] == "5m")
    h = summarise([(usage(0, 40_000, 40_000), "m", 0.0)])
    check("one-hour writes weigh 2, and the lifetime is read from them", abs(h["equiv"] - 80_000) < 1e-6 and h["ttl"] == "1h")
    check("a value that is not a count counts nothing",
          summarise([({"cache_read_input_tokens": "x", "output_tokens": -3}, "m", None)])["equiv"] == 0)

    def last(context, at, hour):
        return summarise([(usage(0, context, context if hour else 0), "m", at)])

    check("a small agent idle inside its hour is resumed", verdict(last(90_000, 0.0, True), 1200.0)[0] == "resume")
    check("a small agent idle past its five minutes starts fresh", verdict(last(90_000, 0.0, False), 400.0)[0] == "fresh")
    check("a large agent starts fresh even with a warm cache", verdict(last(160_000, 0.0, True), 60.0)[0] == "fresh")

    scratch = tempfile.mkdtemp(prefix="pipeline-usage-")
    try:
        project = os.path.join(scratch, "projects", "p")
        sub = os.path.join(project, "s1", "subagents")
        os.makedirs(sub)

        def jsonl(path, records):
            with open(path, "w", encoding="utf-8") as f:
                f.write("".join(json.dumps(x) + "\n" for x in records) + "not json\n")

        def answer(key, u, at):
            return {"type": "assistant", "timestamp": at, "message": {"id": key, "model": "claude-test", "usage": u}}

        jsonl(os.path.join(project, "s1.jsonl"), [answer("o1", usage(0, 20_000), "2026-12-15T10:00:00Z")])
        jsonl(os.path.join(sub, "agent-abc.jsonl"), [answer("e1", usage(0, 30_000), "2026-12-15T10:00:00Z"),
                                                     answer("e1", usage(0, 30_000), "2026-12-15T10:00:00Z"),
                                                     answer("e2", usage(30_000, 90_000, 90_000), "2026-12-15T10:12:00Z")])
        with open(os.path.join(sub, "agent-abc.meta.json"), "w", encoding="utf-8") as f:
            json.dump({"agentType": "engineer", "name": "2423-engineer"}, f)
        # an older agent of the same name, whose id sorts after the newer one's
        jsonl(os.path.join(sub, "agent-zzz.jsonl"), [answer("z1", usage(0, 30_000), "2026-12-15T09:00:00Z")])
        with open(os.path.join(sub, "agent-zzz.meta.json"), "w", encoding="utf-8") as f:
            json.dump({"agentType": "engineer", "name": "2423-engineer"}, f)
        sub2 = os.path.join(project, "s2", "subagents")
        os.makedirs(sub2)
        jsonl(os.path.join(project, "s2.jsonl"), [answer("o2", usage(0, 10_000), "2026-12-15T11:00:00Z")])
        jsonl(os.path.join(sub2, "agent-def.jsonl"), [answer("d1", usage(0, 30_000), "2026-12-15T11:00:00Z")])
        with open(os.path.join(sub2, "agent-def.meta.json"), "w", encoding="utf-8") as f:
            json.dump({"agentType": "prover", "name": "2423-prover"}, f)
        both = transcripts("s1,s2", scratch) or []
        check("every session the state names is read",
              [x[0] for x in both] == ["orchestrator", "2423-engineer", "2423-engineer", "orchestrator", "2423-prover"])
        check("a session named twice is read once", transcripts("s1,s2,s1", scratch) == both)
        check("a session with no transcript among them is None", transcripts("s1,nope", scratch) is None)
        newer = one(both, "2423-engineer", moment("2026-12-15T10:20:00Z")) or ""
        check("of two agents of one name, the one that answered last is measured",
              newer.endswith("resume (1h cache warm for 52 more minutes)"))
        os.remove(os.path.join(sub, "agent-zzz.jsonl"))
        rows = transcripts("s1", scratch)
        check("the orchestrator and its agents are found by the session", rows and [x[0] for x in rows] == ["orchestrator", "2423-engineer"])
        text = table(rows) if rows else ""
        check("an answer streamed on two lines is one call", "2423-engineer" in text and " 2 " in text.splitlines()[2])
        check("the total names the agents and their rebuilds", "TOTAL agents=1" in text and "rebuilds=1" in text)
        at = moment("2026-12-15T10:20:00Z")
        check("an agent is found by its name or its id",
              (one(rows, "2423-engineer", at) or "").endswith("resume (1h cache warm for 52 more minutes)")
              and one(rows, "abc", at) == one(rows, "2423-engineer", at) and one(rows, "nobody", at) is None)
        check("an unknown session is None", transcripts("nope", scratch) is None)
    finally:
        shutil.rmtree(scratch, ignore_errors=True)
    for case in failures:
        print(f"FAIL {case}")
    print(f"{'failed' if failures else 'passed'}: {len(failures)} case(s) failed")
    return 1 if failures else 0


def main(argv):
    if argv == ["--self-test"]:
        return self_test()
    if len(argv) not in (1, 3) or (len(argv) == 3 and argv[1] != "--agent"):
        print(__doc__, file=sys.stderr)
        return 2
    rows = transcripts(argv[0], config_dir())
    if rows is None:
        print(f"no transcript of session {argv[0]} under {config_dir()}/projects", file=sys.stderr)
        return 1
    if len(argv) == 1:
        print(table(rows))
        return 0
    line = one(rows, argv[2], datetime.datetime.now(datetime.timezone.utc).timestamp())
    if line is None:
        print(f"no agent named {argv[2]} in session {argv[0]}", file=sys.stderr)
        return 1
    print(line)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
