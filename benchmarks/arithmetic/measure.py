#!/usr/bin/env python3
"""Measures the kernels in .NET and in each browser, one after another, and writes what they took.

    python3 benchmarks/arithmetic/measure.py [--no-build] [--browsers chrome,firefox,webkit] [--out <file.json>]

It fails before writing a time when two sides disagree on the answer: in one browser the module eqc wrote, the same
module over typed arrays and the JavaScript written by hand must answer the same double, bit for bit, and .NET must
answer it within what the sine and the arctangent of two libraries differ by. A browser that is not installed is
an error, never a column left out in silence.
"""
import argparse, datetime, glob, json, os, platform, shutil, socket, subprocess, sys, tempfile, time

HERE = os.path.dirname(os.path.abspath(__file__))
PLAYWRIGHT = os.path.expanduser("~/Library/Caches/ms-playwright" if sys.platform == "darwin" else "~/.cache/ms-playwright")
BLOCK = 128  # the samples Workload.Voice makes at a time


def found(name, *patterns):
    for pattern in patterns:
        for path in sorted(glob.glob(pattern), reverse=True):
            return path
    sys.exit(f"No {name} here: looked for {', '.join(patterns)}.")


def launch(browser, url, answer, folder, limit):
    if browser == "chrome":
        program = found("Chrome", "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/google-chrome")
        return [program, "--headless=new", "--no-first-run", "--use-mock-keychain", f"--user-data-dir={folder}",
                "--remote-debugging-port=0", url]
    if browser == "firefox":
        program = found("Firefox", f"{PLAYWRIGHT}/firefox-*/firefox/*.app/Contents/MacOS/firefox", f"{PLAYWRIGHT}/firefox-*/firefox/firefox")
        return [program, "-headless", "-no-remote", "-profile", folder, url]
    if browser == "webkit":
        program = os.path.join(folder, "webkit")
        subprocess.run(["swiftc", "-O", os.path.join(HERE, "webkit.swift"), "-o", program], check=True)
        return [program, url, answer, str(limit)]
    sys.exit(f"No browser named {browser}.")


def in_browser(browser, port, results, limit=150):
    answer = os.path.join(results, f"{browser}.json")
    folder = tempfile.mkdtemp(dir=results)
    command = launch(browser, f"http://localhost:{port}/measure.html?engine={browser}", answer, folder, limit)
    with open(os.path.join(results, f"{browser}.log"), "w") as log:
        running = subprocess.Popen(command, stdout=log, stderr=subprocess.STDOUT)
        until = time.time() + limit
        while time.time() < until and not os.path.exists(answer) and running.poll() is None:
            time.sleep(0.3)
        time.sleep(0.3)
        running.terminate()
        running.wait()
    if not os.path.exists(answer):
        sys.exit(f"{browser} answered nothing in {limit} s:\n" + open(os.path.join(results, f"{browser}.log")).read()[:2000])
    measured = json.load(open(answer))
    if measured.get("error"):
        sys.exit(f"{browser}: {measured['error']}")
    return measured


def check(engines, plan):
    """Every side answers the same, or nothing is reported."""
    net = {cell["kernel"]: cell["sum"] for cell in engines["net"]["cells"]}
    wrong = []
    for name, measured in engines.items():
        for kernel in (one["name"] for one in plan["kernels"]):
            cells = [cell for cell in measured["cells"] if cell["kernel"] == kernel]
            expected = 1 if name == "net" else 2 if kernel.endswith("-float") else 3
            if len(cells) != expected:
                wrong.append(f"{name} measured {len(cells)} of the {expected} cells of {kernel}")
            elif len({cell["sum"] for cell in cells}) != 1:
                wrong.append(f"{name}, {kernel}: " + ", ".join(f"{cell['writer']}/{cell['arrays']} {cell['sum']!r}" for cell in cells))
            elif abs(cells[0]["sum"] - net[kernel]) > abs(net[kernel]) * (1e-4 if kernel.endswith("-float") else 1e-6):
                wrong.append(f"{kernel} answers {cells[0]['sum']!r} in {name} and {net[kernel]!r} in .NET")
    if wrong:
        sys.exit("The sides disagree, so no time is reported:\n  " + "\n  ".join(wrong))


def median(times):
    return sorted(times)[len(times) // 2]


def figure(kernel, ms):
    """What a run of a kernel took, in the unit its row is read in, by what the plan runs of it."""
    if kernel["runs"].startswith("voice"):
        return f"{ms / (kernel['count'] * BLOCK / kernel['rate'] * 1000) * 100:.2f}%"
    return f"{ms * 1000 / (kernel['cars'] * kernel['count']):.2f}"


def table(engines, plan):
    browsers = [name for name in engines if name != "net"]
    lines = ["| Kernel | .NET | " + " | ".join(f"{name}: eqc | typed arrays | by hand" for name in browsers) + " |",
             "|---|--:|" + "--:|" * 3 * len(browsers)]
    for kernel in plan["kernels"]:
        def written(engine, writer, arrays):
            for cell in engines[engine]["cells"]:
                if (cell["kernel"], cell["writer"], cell["arrays"]) == (kernel["name"], writer, arrays):
                    return figure(kernel, median(cell["times"]))
            return ""
        row = [written("net", "net", "typed")]
        for name in browsers:
            row += [written(name, "eqc", "array"), written(name, "eqc", "typed"), written(name, "hand", "typed")]
        lines.append(f"| {kernel['name']} | " + " | ".join(row) + " |")
    return "\n".join(lines)


def main():
    asked = argparse.ArgumentParser()
    asked.add_argument("--no-build", action="store_true")
    asked.add_argument("--browsers", default="chrome,firefox,webkit")
    asked.add_argument("--out")
    asked = asked.parse_args()

    if not asked.no_build:
        subprocess.run([sys.executable, os.path.join(HERE, "singles.py")], check=True)
        subprocess.run(["dotnet", "build", HERE, "--configuration", "Release", "--nologo", "--verbosity", "quiet"], check=True)
    app = os.path.join(HERE, "bin", "Release", "net10.0", "GameArithmetic.dll")
    plan_file = os.path.join(HERE, "wwwroot", "plan.json")
    plan = json.load(open(plan_file))
    results = tempfile.mkdtemp(prefix="game-arithmetic-")
    load = [round(one, 1) for one in os.getloadavg()]

    # Read before measuring: what was built differs from the commit where the kernels or the SDK have changes of their own.
    status = subprocess.run(["git", "-C", HERE, "status", "--porcelain", "--", ".", ":/src"], check=True, capture_output=True, text=True).stdout
    changed = [line[3:] for line in status.splitlines()]

    engines = {"net": json.loads(subprocess.run(["dotnet", app, "net", plan_file], check=True, capture_output=True, text=True).stdout)}
    with socket.socket() as free:
        free.bind(("127.0.0.1", 0))
        port = free.getsockname()[1]
    server = subprocess.Popen(["dotnet", app, "--urls", f"http://localhost:{port}", "--contentRoot", HERE, "--Logging:LogLevel:Default=Warning"],
                              env={**os.environ, "ASPNETCORE_ENVIRONMENT": "Production", "EQ_ARITHMETIC_RESULTS": results})
    try:
        for _ in range(100):
            with socket.socket() as probe:
                if probe.connect_ex(("localhost", port)) == 0:
                    break
            time.sleep(0.1)
        else:
            sys.exit("The app never listened on its port: what it said is above.")
        for browser in asked.browsers.split(","):
            engines[browser] = in_browser(browser, port, results)
    finally:
        server.terminate()
        server.wait()
        shutil.rmtree(results, ignore_errors=True)

    check(engines, plan)
    print("Vehicles in microseconds per car and step; the voice as a share of the time its sound lasts. Medians.\n")
    print(table(engines, plan))
    if asked.out:
        machine = platform.processor() or platform.machine()
        if sys.platform == "darwin":
            machine = subprocess.run(["sysctl", "-n", "machdep.cpu.brand_string"], capture_output=True, text=True).stdout.strip()
        commit = subprocess.run(["git", "-C", HERE, "rev-parse", "HEAD"], check=True, capture_output=True, text=True).stdout.strip()
        with open(asked.out, "w") as out:
            json.dump({"date": datetime.date.today().isoformat(), "commit": commit, "changedSince": changed, "machine": machine, "system": platform.platform(),
                       "loadAverageAtStart": load, "plan": plan, "engines": engines}, out, indent=1)
            out.write("\n")
        print(f"\nWritten to {asked.out}")


if __name__ == "__main__":
    main()
