#!/usr/bin/env python3
"""Run one command while holding this host's build lock, so parallel deliveries never build at once.

Several pipeline deliveries can run on one machine, each in a worktree of its own (#1526). Reading
and writing in parallel is cheap; a build or a test suite is what loads the machine, so every build
and suite of every delivery goes through this one lock, whichever worktree it runs in:

    python3 scripts/one-build-at-a-time.py -- dotnet test tests/eQuantic.UI.Web.Tests

It waits for the lock, saying so on stderr every minute it waits, runs the command and exits with
its exit code (128 + N when a signal N ended it). Waiters take the lock IN THE ORDER THEY ARRIVED
(#1990): each one leaves a ticket in a queue beside the lock (`<lock>.queue/`, named by its arrival)
and holds a lock on its own ticket while it waits, and only the oldest live ticket tries the build
lock. A ticket whose wrapper is gone is unlocked, since the system lets go of a dead process's locks,
and it is skipped and removed, so a killed waiter never blocks the queue. A non-blocking `flock`
retried every second used to hand the lock to whichever waiter tried next, and the first to arrive
waited 2h21m while later ones took their turns. A holder between the wrapper and the command keeps
the locked file for exactly the command's run, so the lock stays held while the command runs even if
the wrapper is killed, and ends with the command: the command and what it starts never get the file,
so a compiler server or a reusable MSBuild node a build leaves running holds no lock (#1570).
SIGTERM and SIGHUP to the wrapper are passed on to the command; SIGINT is not, since a terminal
already sends it to the whole group.
The lock is a file under the user's cache (`EQ_BUILD_LOCK` names another, as an absolute path),
held with `flock`. A command with shell syntax is one argument to a shell:

    python3 scripts/one-build-at-a-time.py -- sh -c 'EQ_UPDATE_TRANSPILED=1 dotnet test tests/X'

The wait counts against the caller's own timeout: run a wrapped suite in the background, or with
the longest timeout the caller allows. Where `fcntl` does not exist (Windows), it runs the command unlocked
and says so: it serialises, it never stops a build.

Every run leaves a line in a record beside the lock (`<lock>.runs`, #2616): the command, the folder it ran in,
when it was asked for, when it had the lock, when it ended, its exit code and how many waited before it. The
summary reads the record and says how long the lock was waited for, and by what, over everything it holds or
over the last hours:

    python3 scripts/one-build-at-a-time.py --summary 24

    python3 scripts/one-build-at-a-time.py --self-test
"""
import bisect
import json
import os
import re
import signal
import subprocess
import sys
import tempfile
import time

try:
    import fcntl
except ImportError:  # Windows
    fcntl = None


def lock_path():
    named = os.environ.get("EQ_BUILD_LOCK")
    if named:
        if not os.path.isabs(named):
            # Resolved per cwd, two worktrees would lock two files and build at once.
            raise SystemExit(f"one-build-at-a-time: EQ_BUILD_LOCK must be absolute, not {named!r}")
        return named
    cache = os.environ.get("XDG_CACHE_HOME") or os.path.join(os.path.expanduser("~"), ".cache")
    return os.path.join(cache, "equantic-ui", "one-build-at-a-time.lock")


# How often a waiter looks at the queue and tries the lock.
POLL_SECONDS = 0.25

# What the wrapper knows of a run, handed to its holder, which writes the record. An environment variable and not
# an argument: a waiter waits for a long time, and the script it then starts as the holder may be another version
# of this file, whose arguments would not be these.
RUN_VARIABLE = "EQ_BUILD_LOCK_RUN"

# The record's size, past which it starts again and keeps the one before it (`<lock>.runs.1`).
LARGEST_RECORD = 4 * 1024 * 1024

# How much of a command is kept: enough to tell one from another, and not a script passed whole.
LONGEST_COMMAND = 400


def queue_dir(path):
    return path + ".queue"


def tickets(queue):
    """The queue's tickets, oldest first. A name that starts with a dot is a ticket still being made."""
    try:
        return sorted(name for name in os.listdir(queue) if not name.startswith("."))
    except FileNotFoundError:
        return []


def take_ticket(queue):
    """This waiter's ticket, named by its arrival and locked for as long as it waits. It is locked under a
    hidden name and then renamed, so no waiter ever finds it unlocked and removes it as a dead one's."""
    os.makedirs(queue, exist_ok=True)
    name = f"{time.time_ns():020d}-{os.getpid()}"
    making = os.path.join(queue, "." + name)
    ticket = open(making, "a+")
    fcntl.flock(ticket, fcntl.LOCK_EX)
    os.replace(making, os.path.join(queue, name))
    return name, ticket


def is_live(queue, name):
    """Whether the ticket's waiter still holds it: a lock it cannot take is a waiter still there."""
    try:
        # Read-only, so a ticket removed since the queue was listed is not made again by the probe.
        with open(os.path.join(queue, name), "rb") as probe:
            try:
                fcntl.flock(probe, fcntl.LOCK_SH | fcntl.LOCK_NB)
            except BlockingIOError:
                return True
            fcntl.flock(probe, fcntl.LOCK_UN)
            return False
    except FileNotFoundError:
        return False


def first_live(queue, mine):
    """The oldest ticket whose waiter is still there, removing the dead ones older than this waiter's."""
    for name in tickets(queue):
        if name == mine:
            return name
        if is_live(queue, name):
            return name
        try:
            os.remove(os.path.join(queue, name))
        except FileNotFoundError:
            pass
    return mine


def record_path(path):
    return path + ".runs"


def write_run(run):
    """Appends one run to the record. A record that cannot be written says so and costs the run nothing."""
    path = record_path(lock_path())
    try:
        if os.path.exists(path) and os.path.getsize(path) > LARGEST_RECORD:
            os.replace(path, path + ".1")
        # The commands of a person's own machine: read by them alone.
        descriptor = os.open(path, os.O_WRONLY | os.O_APPEND | os.O_CREAT, 0o600)
        with open(descriptor, "a", encoding="utf-8") as record:
            record.write(json.dumps(run) + "\n")
    except OSError as error:
        print(f"one-build-at-a-time: the run was not recorded: {error}", file=sys.stderr)


def read_runs(path):
    """Every run of the record, the one before it included, in the order they had the lock. A line cut short by a
    machine that stopped is passed over."""
    runs = []
    for part in (path + ".1", path):
        try:
            with open(part, encoding="utf-8") as record:
                lines = record.readlines()
        except FileNotFoundError:
            continue
        for line in lines:
            try:
                run = json.loads(line)
                if run["asked"] <= run["started"] <= run["ended"]:
                    runs.append(run)
            except (ValueError, KeyError, TypeError):
                continue
    return sorted(runs, key=lambda run: run["started"])


def kind_of(command):
    """What a command does, so that the runs that do the same are counted together: a `dotnet` verb and its
    project, a script by its name, and otherwise the program."""
    dotnet = re.search(r"\bdotnet (build|test|pack|publish|run|msbuild|restore)\b(.*)", command)
    script = re.search(r"([\w.-]+\.(?:sh|py|cs))\b", command)
    if dotnet and not (script and script.start() < dotnet.start()):
        project = re.search(r"(?:^|[\s/'\"])((?:eQuantic\.\w[\w.]*|samples/\w+))", dotnet.group(2))
        name = re.sub(r"\.(csproj|slnx?)$", "", project.group(1)) if project else "the solution"
        filtered = " (filtered)" if "--filter" in command else ""
        return f"dotnet {dotnet.group(1)} {name}{filtered}"
    if script:
        return script.group(1)
    return os.path.basename(command.split()[0]) if command.split() else "nothing"


def lasting(seconds):
    seconds = int(round(seconds))
    if seconds < 60:
        return f"{seconds}s"
    if seconds < 3600:
        return f"{seconds // 60}m{seconds % 60:02d}s"
    return f"{seconds // 3600}h{seconds % 3600 // 60:02d}m"


def counted(number, one="run"):
    return f"{number} {one}{'' if number == 1 else 's'}"


def at_share(values, share):
    ordered = sorted(values)
    return ordered[min(len(ordered) - 1, int(share * len(ordered)))]


def summary(record, since=0.0, top=12):
    """What the record says of the runs that ended after `since`: how long the lock was held and waited for, and what
    the waits were spent behind. A run waited behind another for the time the two overlap, one waiting and the other
    holding, so nothing is estimated; what is left was behind a run the record does not hold, one of a worktree whose
    copy of this script is older."""
    runs = [run for run in record if run["ended"] >= since]
    if not runs:
        return "one-build-at-a-time: the record holds no run"
    waits = [run["started"] - run["asked"] for run in runs]
    spans = [run["ended"] - run["started"] for run in runs]
    first, last = min(run["asked"] for run in runs), max(run["ended"] for run in runs)
    # One run holds the lock at a time, so the record in order of start is in order of end too.
    ends = [run["ended"] for run in record]
    behind, holders = {}, {id(run): run for run in runs}
    for waiter in runs:
        for holder in record[bisect.bisect_right(ends, waiter["asked"]):]:
            if holder["started"] >= waiter["started"]:
                break
            shared = min(waiter["started"], holder["ended"]) - max(waiter["asked"], holder["started"])
            if shared > 0:
                kind = kind_of(holder["command"])
                behind[kind] = behind.get(kind, 0.0) + shared
                holders[id(holder)] = holder
    held = {}
    for holder in holders.values():
        kind = kind_of(holder["command"])
        count, seconds = held.get(kind, (0, 0.0))
        held[kind] = (count + 1, seconds + holder["ended"] - holder["started"])
    unknown = sum(waits) - sum(behind.values())
    long = [span for span in spans if span >= 180]
    lines = [
        f"one-build-at-a-time: {counted(len(runs))} in {lasting(last - first)}, from "
        f"{time.strftime('%Y-%m-%d %H:%M', time.localtime(first))}",
        f"  held    {lasting(sum(spans))}, a run {lasting(at_share(spans, 0.5))} at the median",
        f"  waited  {lasting(sum(waits))} in all, a run {lasting(at_share(waits, 0.5))} at the median, "
        f"{lasting(at_share(waits, 0.9))} for one in ten, {lasting(max(waits))} at the most",
        f"  {counted(len(long))} of three minutes or more held it for {lasting(sum(long))}",
        f"  {counted(sum(1 for run in runs if run.get('exit')))} failed",
        "  waited behind, and how often and how long each held the lock:",
    ]
    for kind, seconds in sorted(behind.items(), key=lambda item: -item[1])[:top]:
        count, span = held[kind]
        lines.append(f"    {lasting(seconds):>8}  {kind}  ({counted(count)}, {lasting(span)})")
    if unknown >= 1:
        lines.append(f"    {lasting(unknown):>8}  a run that is not in the record")
    return "\n".join(lines)


def forwarded(argv, **popen):
    """Runs argv and answers its exit code (128 + N when a signal N ended it). SIGTERM and SIGHUP are passed
    on to it; SIGINT is not, since a terminal already sends it to the whole group, and argv takes it again."""
    child = None
    pending = []

    def forward(number, _):
        if child is None:
            pending.append(number)
        else:
            child.send_signal(number)

    for number in (signal.SIGTERM, signal.SIGHUP):
        signal.signal(number, forward)
    signal.signal(signal.SIGINT, signal.SIG_IGN)
    child = subprocess.Popen(argv, preexec_fn=lambda: signal.signal(signal.SIGINT, signal.SIG_DFL), **popen)
    for number in pending:
        child.send_signal(number)
    code = child.wait()
    return 128 - code if code < 0 else code


def guarded(command, handle, asked):
    """The command's exit code. Between this wrapper and the command runs a holder, this script with --hold,
    which keeps the locked file for exactly the command's run: a wrapper killed outright leaves the holder
    holding it until the command ends, and the command and every process it starts never get it. A build
    leaves its compiler server and its reusable MSBuild nodes running, and when the command inherited the
    locked file they kept the lock after the build had ended, until someone killed them (#1570)."""
    return forwarded([sys.executable, os.path.abspath(__file__), "--hold", str(handle.fileno()), "--", *command],
                     pass_fds=(handle.fileno(),), env=dict(os.environ, **{RUN_VARIABLE: json.dumps(asked)}))


def hold(descriptor, command):
    """The holder: it keeps the locked file it was handed open while the command runs, and starts the command
    with every other descriptor closed, so the lock ends with the command and not with what it leaves. It writes
    the run's record, since it is the one that is there when the command ends whatever became of the wrapper."""
    try:
        os.fstat(descriptor)
    except OSError:
        raise SystemExit(f"one-build-at-a-time: the holder was handed no open lock (descriptor {descriptor})")
    # Taken out of the environment, so the command is started with the caller's own.
    asked = os.environ.pop(RUN_VARIABLE, None)
    started = time.time()
    code = forwarded(command, close_fds=True)
    if asked is not None:
        write_run(dict(json.loads(asked), started=round(started, 2), ended=round(time.time(), 2), exit=code))
    return code


def run(command):
    if fcntl is None:
        print("one-build-at-a-time: no flock on this system, running unlocked", file=sys.stderr)
        return subprocess.call(command)
    path = lock_path()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    queue = queue_dir(path)
    with open(path, "a+") as handle:
        asked = {"asked": round(time.time(), 2), "ahead": len(tickets(queue)), "folder": os.getcwd(),
                 "command": " ".join(command)[:LONGEST_COMMAND]}
        name, ticket = take_ticket(queue)
        started = time.monotonic()
        said = -60
        try:
            while True:
                # Only the oldest waiter still there tries the lock: the others wait their turn.
                if first_live(queue, name) == name:
                    try:
                        fcntl.flock(handle, fcntl.LOCK_EX | fcntl.LOCK_NB)
                        break
                    except BlockingIOError:
                        pass
                waited = int(time.monotonic() - started)
                if waited - said >= 60:
                    said = waited
                    waiting = tickets(queue)
                    ahead = waiting.index(name) if name in waiting else 0
                    print(f"one-build-at-a-time: another build holds {path}, waiting ({waited}s, "
                          f"{ahead} ahead)", file=sys.stderr, flush=True)
                try:
                    time.sleep(POLL_SECONDS)
                except KeyboardInterrupt:
                    return 128 + signal.SIGINT
        finally:
            # Taken or given up, the ticket goes: the next waiter is the oldest one left.
            try:
                os.remove(os.path.join(queue, name))
            except FileNotFoundError:
                pass
            ticket.close()
        return guarded(command, handle, asked)


def has_ticket(queue, pid):
    """Whether the waiter of this pid has left its ticket in the queue."""
    return any(name.endswith(f"-{pid}") for name in tickets(queue))


def wait_for(condition, seconds=10):
    deadline = time.monotonic() + seconds
    while time.monotonic() < deadline:
        if condition():
            return True
        time.sleep(0.05)
    return False


def self_test():
    if fcntl is None:
        print("one-build-at-a-time self-test: no flock here, nothing to test")
        return 0
    failures = []
    with tempfile.TemporaryDirectory() as scratch:
        env = dict(os.environ, EQ_BUILD_LOCK=os.path.join(scratch, "lock"))
        log = os.path.join(scratch, "log")
        # Each holder writes its start and end; held one at a time, no start falls inside another's span.
        step = f"echo start >> {log}; sleep 0.5; echo end >> {log}"
        me = os.path.abspath(__file__)
        started = time.monotonic()
        holders = [subprocess.Popen([sys.executable, me, "--", "sh", "-c", step], env=env,
                                    stderr=subprocess.DEVNULL) for _ in range(3)]
        codes = [h.wait() for h in holders]
        took = time.monotonic() - started
        lines = open(log).read().split()
        if codes != [0, 0, 0]:
            failures.append(f"exit codes {codes}")
        if lines != ["start", "end"] * 3:
            failures.append(f"the holders overlapped: {lines}")
        if took < 1.4:
            failures.append(f"three half-second holders took {took:.2f}s, so they ran together")
        code = subprocess.call([sys.executable, me, "--", "sh", "-c", "exit 7"], env=env)
        if code != 7:
            failures.append(f"the command's exit code 7 came back as {code}")
        code = subprocess.call([sys.executable, me, "--", "sh", "-c", "kill -TERM $$"], env=env)
        if code != 128 + signal.SIGTERM:
            failures.append(f"a command ended by SIGTERM came back as {code}, not {128 + signal.SIGTERM}")
        # A signal to the wrapper reaches the command: the command's trap writes, then it exits.
        trapped, ready = os.path.join(scratch, "trapped"), os.path.join(scratch, "ready")
        wrapper = subprocess.Popen([sys.executable, me, "--", "sh", "-c",
                                    f"trap 'echo got > {trapped}; exit 0' TERM; touch {ready}; "
                                    "sleep 5 & wait"], env=env)
        if not wait_for(lambda: os.path.exists(ready)):
            failures.append("the command never started")
        wrapper.send_signal(signal.SIGTERM)
        if not wait_for(lambda: wrapper.poll() is not None) or not os.path.exists(trapped):
            failures.append("a SIGTERM to the wrapper did not reach the command it runs")
        if wrapper.poll() is None:
            wrapper.kill()
        # A wrapper killed outright leaves its command holding the lock: the next one waits for it.
        os.remove(ready)
        held = subprocess.Popen([sys.executable, me, "--", "sh", "-c", f"touch {ready}; sleep 1.5"],
                                env=env)
        wait_for(lambda: os.path.exists(ready))
        held.kill()
        started = time.monotonic()
        subprocess.call([sys.executable, me, "--", "true"], env=env, stderr=subprocess.DEVNULL)
        if time.monotonic() - started < 0.8:
            failures.append("with its wrapper killed, the command no longer held the lock")
        # What a command leaves running holds no lock once the command ends (#1570): a build leaves its
        # compiler server and its reusable MSBuild nodes, which outlive it under launchd or init, and while
        # they held the locked file every later build waited for someone to kill them. The command here
        # leaves a sleep behind, detached from its output, and exits at once.
        left = os.path.join(scratch, "left-behind")
        code = subprocess.call([sys.executable, me, "--", "sh", "-c",
                                'sleep 30 </dev/null >/dev/null 2>&1 & echo $! > "$1"', "sh", left], env=env)
        try:
            with open(env["EQ_BUILD_LOCK"], "a+") as probe:
                try:
                    fcntl.flock(probe, fcntl.LOCK_EX | fcntl.LOCK_NB)
                    fcntl.flock(probe, fcntl.LOCK_UN)
                except BlockingIOError:
                    failures.append("a process the command left running still held the lock after the command ended")
            if code != 0:
                failures.append(f"the command that left a process running came back as {code}")
        finally:
            if os.path.exists(left):
                try:
                    os.kill(int(open(left).read()), signal.SIGKILL)
                except (ProcessLookupError, ValueError):
                    pass
        # Waiters take the lock in the order they arrived (#1990). Five arrive 0.8s apart while the lock is
        # held. A loop that tries the lock every second hands it to whichever tries next, and these arrivals
        # try at phases 0, 0.8, 0.6, 0.4 and 0.2 of a second, so after any release it serves them in a
        # rotation of A E D C B: never in the order they came.
        # The holder holds until the test lets it go, so a slow host cannot end the hold before the last one
        # arrives, and a wrapper slow to start cannot be overtaken by the next: where the queue exists, the
        # next one starts only once this one's ticket is in it. Without a queue the cadence is the spacing.
        queue = queue_dir(env["EQ_BUILD_LOCK"])
        order = os.path.join(scratch, "order")
        ready = os.path.join(scratch, "ready-order")
        release = os.path.join(scratch, "release-order")
        spacing = 0.8
        holder = subprocess.Popen([sys.executable, me, "--", "sh", "-c",
                                   f"touch {ready}; while [ ! -e {release} ]; do sleep 0.05; done"], env=env)
        wait_for(lambda: os.path.exists(ready))
        waiters = []
        for name in "ABCDE":
            arrived = time.monotonic()
            waiters.append(subprocess.Popen([sys.executable, me, "--", "sh", "-c", f"echo {name} >> {order}"],
                                            env=env, stderr=subprocess.DEVNULL))
            wait_for(lambda: has_ticket(queue, waiters[-1].pid)
                     or (not os.path.isdir(queue) and time.monotonic() - arrived >= spacing))
            time.sleep(max(0.0, spacing - (time.monotonic() - arrived)))
        open(release, "w").close()
        codes = [w.wait() for w in waiters] + [holder.wait()]
        served = open(order).read().split() if os.path.exists(order) else []
        if served != list("ABCDE"):
            failures.append(f"waiters that arrived as A B C D E were served as {' '.join(served)}")
        if codes != [0] * 6:
            failures.append(f"the ordered waiters' exit codes were {codes}")
        # A waiter killed while it waits, and a ticket left from a wrapper long gone, block nobody.
        # The holder holds until both waiters are in the queue, so neither can find the lock free first.
        ready = os.path.join(scratch, "ready-dead")
        release = os.path.join(scratch, "release-dead")
        after = os.path.join(scratch, "after-dead")
        holder = subprocess.Popen([sys.executable, me, "--", "sh", "-c",
                                   f"touch {ready}; while [ ! -e {release} ]; do sleep 0.05; done"], env=env)
        wait_for(lambda: os.path.exists(ready))
        dying = subprocess.Popen([sys.executable, me, "--", "sh", "-c", f"echo dead >> {after}"], env=env,
                                 stderr=subprocess.DEVNULL)
        wait_for(lambda: has_ticket(queue, dying.pid))
        dying.kill()
        dying.wait()
        os.makedirs(queue, exist_ok=True)
        open(os.path.join(queue, f"{1:020d}-1"), "w").close()
        nextone = subprocess.Popen([sys.executable, me, "--", "sh", "-c", f"echo next >> {after}"], env=env,
                                   stderr=subprocess.DEVNULL)
        wait_for(lambda: has_ticket(queue, nextone.pid))
        open(release, "w").close()
        holder.wait()
        if not wait_for(lambda: nextone.poll() is not None, seconds=5):
            nextone.kill()
            failures.append("a dead waiter's ticket kept the next one waiting after the lock was free")
        ran = open(after).read().split() if os.path.exists(after) else []
        if ran != ["next"]:
            failures.append(f"after a dead waiter, the commands that ran were {ran}, where only the next one should")
        # A ticket is never in the queue under its name before it is locked: a newer waiter would take it
        # for a dead one's and remove it, and its waiter would then wait until the queue was empty.
        made = os.path.join(scratch, "made.queue")
        listed = []
        flock = fcntl.flock

        def watched(handle, operation):
            if operation == fcntl.LOCK_EX:
                listed.append(tickets(made))
            return flock(handle, operation)

        fcntl.flock = watched
        try:
            name, ticket = take_ticket(made)
        finally:
            fcntl.flock = flock
        if any(name in names for names in listed):
            failures.append("a ticket was in the queue under its name before it was locked")
        if not is_live(made, name):
            failures.append("a ticket its waiter holds read as dead")
        ticket.close()
        # A probe of a ticket removed since the queue was listed does not make it again.
        gone = f"{2:020d}-2"
        if is_live(made, gone) or os.path.exists(os.path.join(made, gone)):
            failures.append("probing a ticket that was gone made it again")
        # Every run leaves a line in the record (#2616), whatever becomes of its wrapper, with the wait it had.
        env = dict(os.environ, EQ_BUILD_LOCK=os.path.join(scratch, "recorded"))
        record = record_path(env["EQ_BUILD_LOCK"])
        ready, seen = os.path.join(scratch, "ready-recorded"), os.path.join(scratch, "seen")
        killed = subprocess.Popen([sys.executable, me, "--", "sh", "-c",
                                   f"touch {ready}; env > {seen}; sleep 1.2; exit 3"], env=env, cwd=scratch)
        wait_for(lambda: os.path.exists(ready))
        killed.kill()
        subprocess.call([sys.executable, me, "--", "true"], env=env, stderr=subprocess.DEVNULL)
        runs = read_runs(record)
        if [(run["exit"], run["command"].split()[0]) for run in runs] != [(3, "sh"), (0, "true")]:
            failures.append(f"a killed wrapper's run and the one after it were recorded as {runs}")
        else:
            if os.path.realpath(runs[0]["folder"]) != os.path.realpath(scratch):
                failures.append(f"a run in {scratch} was recorded in {runs[0]['folder']}")
            if not 1.0 <= runs[0]["ended"] - runs[0]["started"] <= 4:
                failures.append("a run of 1.2s was not recorded as one")
            if runs[1]["started"] - runs[1]["asked"] < 0.6 or runs[1]["started"] < runs[0]["ended"]:
                failures.append("the wait behind a run was not recorded")
        if RUN_VARIABLE in open(seen).read():
            failures.append(f"the command was started with {RUN_VARIABLE} in its environment")
        if os.stat(record).st_mode & 0o077:
            failures.append("the record of a person's commands can be read by others")
        # A record that cannot be written costs the run nothing.
        os.remove(record)
        os.mkdir(record)
        unwritten = subprocess.run([sys.executable, me, "--", "sh", "-c", "exit 5"], env=env, text=True,
                                   capture_output=True)
        if unwritten.returncode != 5 or "was not recorded" not in unwritten.stderr:
            failures.append(f"with no record to write, exit 5 came back as {unwritten.returncode}: "
                            f"{unwritten.stderr.strip()[-80:]}")
        # A wrapper of a version before the record hands its holder nothing to write, and its run is as it was.
        with open(env["EQ_BUILD_LOCK"], "a+") as lock:
            older = subprocess.run([sys.executable, me, "--hold", str(lock.fileno()), "--", "sh", "-c", "exit 4"], env=env,
                                   pass_fds=(lock.fileno(),), text=True, capture_output=True)
        if older.returncode != 4 or older.stderr:
            failures.append(f"a holder handed no record came back as {older.returncode}: {older.stderr.strip()[-80:]}")
        # The summary attributes each wait to the runs it was spent behind, and says what it cannot. B waited 260s,
        # 200 of them behind A, and C 210s, 100 behind A and 40 behind B: the other 130 were behind nothing the
        # record holds. A line cut short is passed over.
        written = os.path.join(scratch, "written.runs")
        told = [
            {"asked": 1000, "started": 1000, "ended": 1300, "exit": 0, "ahead": 0, "folder": "/w",
             "command": "dotnet test tests/eQuantic.UI.Web.Tests/eQuantic.UI.Web.Tests.csproj --no-build"},
            {"asked": 1100, "started": 1360, "ended": 1400, "exit": 1, "ahead": 0, "folder": "/w",
             "command": "sh -c dotnet build samples/WalletMobile -v q"},
            {"asked": 1200, "started": 1410, "ended": 1420, "exit": 0, "ahead": 1, "folder": "/w",
             "command": "/bin/sh /drafts/suites.sh dotnet"},
        ]
        with open(written, "w") as handle:
            handle.write("\n".join(json.dumps(run) for run in told) + '\n{"asked": 1500, "star')
        said = summary(read_runs(written))
        for line in ("3 runs in 7m00s", "held    5m50s, a run 40s at the median", "waited  7m50s in all, a run 3m30s",
                     "1 run of three minutes or more held it for 5m00s", "1 run failed",
                     "    5m00s  dotnet test eQuantic.UI.Web.Tests  (1 run, 5m00s)",
                     "      40s  dotnet build samples/WalletMobile  (1 run, 40s)", "2m10s  a run that is not in the record"):
            if line not in said:
                failures.append(f"the summary does not say '{line.strip()}':\n{said}")
        # A window of time leaves out the runs that ended before it and still knows what the others waited behind.
        said = summary(read_runs(written), since=1350)
        if "2 runs in" not in said or "5m00s  dotnet test eQuantic.UI.Web.Tests" not in said:
            failures.append(f"a window left out the run its own waited behind:\n{said}")
        relative = subprocess.run([sys.executable, me, "--", "true"], cwd=scratch, text=True,
                                  env=dict(os.environ, EQ_BUILD_LOCK="relative.lock"),
                                  capture_output=True)
        if relative.returncode == 0 or "must be absolute" not in relative.stderr:
            failures.append(f"a relative EQ_BUILD_LOCK was not refused: {relative.stderr.strip()[-80:]}")
    for failure in failures:
        print(f"FAIL: {failure}")
    print(f"one-build-at-a-time self-test: {len(failures)} failure(s)")
    return 1 if failures else 0


def main(argv):
    if argv[:1] == ["--self-test"]:
        return self_test()
    if argv[:1] == ["--summary"] and (len(argv) == 1 or len(argv) == 2 and re.fullmatch(r"\d+(\.\d+)?", argv[1])):
        since = time.time() - float(argv[1]) * 3600 if len(argv) == 2 else 0
        print(summary(read_runs(record_path(lock_path())), since))
        return 0
    if argv[:1] == ["--hold"] and len(argv) >= 4 and argv[2] == "--" and argv[1].isdigit():
        return hold(int(argv[1]), argv[3:])
    if argv[:1] != ["--"] or len(argv) < 2:
        print(__doc__.strip().splitlines()[0], file=sys.stderr)
        print("usage: one-build-at-a-time.py -- <command> [args...] | --summary [hours] | --self-test", file=sys.stderr)
        return 2
    return run(argv[1:])


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
