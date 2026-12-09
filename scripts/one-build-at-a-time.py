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

    python3 scripts/one-build-at-a-time.py --self-test
"""
import os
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


def guarded(command, handle):
    """The command's exit code. Between this wrapper and the command runs a holder, this script with --hold,
    which keeps the locked file for exactly the command's run: a wrapper killed outright leaves the holder
    holding it until the command ends, and the command and every process it starts never get it. A build
    leaves its compiler server and its reusable MSBuild nodes running, and when the command inherited the
    locked file they kept the lock after the build had ended, until someone killed them (#1570)."""
    return forwarded([sys.executable, os.path.abspath(__file__), "--hold", str(handle.fileno()), "--", *command],
                     pass_fds=(handle.fileno(),))


def hold(descriptor, command):
    """The holder: it keeps the locked file it was handed open while the command runs, and starts the command
    with every other descriptor closed, so the lock ends with the command and not with what it leaves."""
    try:
        os.fstat(descriptor)
    except OSError:
        raise SystemExit(f"one-build-at-a-time: the holder was handed no open lock (descriptor {descriptor})")
    return forwarded(command, close_fds=True)


def run(command):
    if fcntl is None:
        print("one-build-at-a-time: no flock on this system, running unlocked", file=sys.stderr)
        return subprocess.call(command)
    path = lock_path()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    queue = queue_dir(path)
    with open(path, "a+") as handle:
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
        return guarded(command, handle)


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
    if argv[:1] == ["--hold"] and len(argv) >= 4 and argv[2] == "--" and argv[1].isdigit():
        return hold(int(argv[1]), argv[3:])
    if argv[:1] != ["--"] or len(argv) < 2:
        print(__doc__.strip().splitlines()[0], file=sys.stderr)
        print("usage: one-build-at-a-time.py -- <command> [args...] | --self-test", file=sys.stderr)
        return 2
    return run(argv[1:])


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
