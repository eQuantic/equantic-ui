#!/usr/bin/env python3
"""Measure what each page of a running eQuantic.UI app downloads, on first load and on navigation (#2196).

    python3 scripts/measure-page-downloads.py http://127.0.0.1:5391 [--json out.json] [--from /]

It reads the app as a browser would, without one: for every route of the page's own route table
(`window.__EQ_CONFIG.routes`, the routes a pattern names without a parameter), it fetches the document,
reads its import map and the page and layout the boot imports (`/_equantic/<Page>.js?v=<version>`), and
follows every STATIC import of every module it reaches (`import … from"…"`, `import"…"`,
`export … from"…"`), bare names through the import map and relative ones from the module's own URL, as
the browser resolves them. A dynamic `import("…")` is listed and not followed: the browser fetches it
when the code asks, not when the page loads.

Each module is fetched three times, as the server answers each encoding (`identity`, `gzip`, `br`), so
the sizes are what the browser receives, not an estimate of them. A server that does not compress an
encoding is reported with the size it sent.

For each page it prints:
  - first load: the modules the document's boot reaches (runtime, page, layout, and their static graph);
  - navigation: what the same page adds when the browser arrives from `--from` (the home page by default),
    whose graph it already holds.

The same numbers are taken before and after a change by pointing it at the same sample built from each
tree; `--json` keeps them for the comparison.

It also reads the document's `<link rel="modulepreload">` links (#2196) and compares them with the first
load's modules, URL for URL: a module the page reaches that no link names is fetched one import late, and a
link that names a URL the page never imports is a module fetched for nothing, or fetched twice under two
URLs. With `--check-preloads` a route whose links differ from its first load fails the run.
"""
import argparse
import json
import re
import sys
import urllib.error
import urllib.parse
import urllib.request
from html import unescape

# An import stands where a statement starts: at a line's start, or after the end of the one before it. A text that writes one
# ("… defined it: import './design-system.generated'.") is not a module the page fetches.
STATIC_IMPORT = re.compile(
    r"""(?:^|[;}])\s*(?:import|export)\s*(?:[\w*${}\s,]*?\s*from\s*)?["']([^"']+)["']""",
    re.MULTILINE,
)
DYNAMIC_IMPORT = re.compile(r"""import\(\s*["']([^"']+)["']\s*\)""")
CONFIG = re.compile(r"window\.__EQ_CONFIG\s*=\s*(\{.*?\});\s*\n", re.S)
IMPORT_MAP = re.compile(r'<script type="importmap"[^>]*>(.*?)</script>', re.S)
MODULE_PRELOAD = re.compile(r'<link rel="modulepreload" href="([^"]+)"')


class Server:
    def __init__(self, base):
        self.base = base.rstrip("/")
        self.cache = {}

    def get(self, url, encoding="identity"):
        key = (url, encoding)
        if key not in self.cache:
            request = urllib.request.Request(url, headers={"Accept-Encoding": encoding})
            with urllib.request.urlopen(request) as answer:
                self.cache[key] = answer.read()
        return self.cache[key]

    def text(self, url):
        return self.get(url).decode("utf-8")

    def sizes(self, url):
        return {encoding: len(self.get(url, encoding)) for encoding in ("identity", "gzip", "br")}


def static_imports(source):
    """The specifiers a module imports statically, in order, without a dynamic import's."""
    dynamic = set(DYNAMIC_IMPORT.findall(source))
    found = []
    for specifier in STATIC_IMPORT.findall(source):
        if specifier not in found:
            found.append(specifier)
    return found, sorted(dynamic)


def resolve(specifier, importer, import_map):
    if specifier in import_map:
        return import_map[specifier]
    for prefix, target in import_map.items():
        if prefix.endswith("/") and specifier.startswith(prefix):
            return target + specifier[len(prefix):]
    return urllib.parse.urljoin(importer, specifier)


def closure(server, roots, import_map):
    """Every module the roots reach through static imports, and the dynamic imports met on the way."""
    seen, order, dynamic = set(), [], set()
    stack = list(roots)
    while stack:
        url = stack.pop(0)
        if url in seen:
            continue
        seen.add(url)
        order.append(url)
        imports, dynamics = static_imports(server.text(url))
        dynamic.update(resolve(each, url, import_map) for each in dynamics)
        stack.extend(resolve(each, url, import_map) for each in imports)
    return order, sorted(dynamic - seen)


def describe(server, path):
    url = server.base + path
    html = server.text(url)
    config = json.loads(CONFIG.search(html).group(1))
    import_map = {
        name: urllib.parse.urljoin(url, target)
        for name, target in json.loads(IMPORT_MAP.search(html).group(1))["imports"].items()
    }
    version = config.get("version")
    suffix = f"?v={version}" if version else ""
    roots = [import_map["@equantic/runtime"]]
    for module in (config.get("layout"), config.get("page")):
        if module:
            roots.append(f"{server.base}/_equantic/{module}.js{suffix}")
    modules, dynamic = closure(server, roots, import_map)
    preloads = [urllib.parse.urljoin(url, unescape(href)) for href in MODULE_PRELOAD.findall(html)]
    return {"path": path, "page": config.get("page"), "routes": config.get("routes", []),
            "modules": modules, "dynamic": dynamic, "document": len(server.get(url)), "preloads": preloads}



def total(server, modules):
    sums = {"identity": 0, "gzip": 0, "br": 0}
    for module in modules:
        for encoding, size in server.sizes(module).items():
            sums[encoding] += size
    return sums


def name(url):
    return urllib.parse.urlparse(url).path.rsplit("/", 1)[-1]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("base", help="the running app, e.g. http://127.0.0.1:5391")
    parser.add_argument("--from", dest="home", default="/", help="the page navigation starts from")
    parser.add_argument("--json", help="write every number and module list here")
    parser.add_argument("--modules", action="store_true", help="print each page's module list")
    parser.add_argument("--check-preloads", action="store_true",
                        help="fail when a route's modulepreload links are not exactly its first load's modules")
    args = parser.parse_args()

    server = Server(args.base)
    try:
        home = describe(server, args.home)
    except urllib.error.URLError as error:
        sys.exit(f"measure-page-downloads: {args.base} did not answer: {error}")
    paths = [route["pattern"] for route in home["routes"] if "{" not in route["pattern"]]
    if args.home not in paths:
        paths.insert(0, args.home)

    held = set(home["modules"])
    report = []
    for path in paths:
        page = home if path == args.home else describe(server, path)
        added = [module for module in page["modules"] if module not in held]
        first, navigation = total(server, page["modules"]), total(server, added)
        report.append({
            "path": path, "page": page["page"], "document": page["document"],
            "firstLoad": {"modules": [name(m) for m in page["modules"]], **first},
            "navigation": {"modules": [name(m) for m in added], **navigation},
            "dynamic": [name(m) for m in page["dynamic"]],
            "preloads": {
                "count": len(page["preloads"]),
                "missing": [m for m in page["modules"] if m not in page["preloads"]],
                "extra": [m for m in page["preloads"] if m not in page["modules"]],
                "repeated": sorted({m for m in page["preloads"] if page["preloads"].count(m) > 1}),
            },
        })

    print(f"{'route':<18} {'page':<22} {'first raw':>10} {'gzip':>8} {'br':>8} {'n':>3}   "
          f"{'nav raw':>9} {'gzip':>8} {'br':>8} {'n':>3}")
    for row in report:
        f, n = row["firstLoad"], row["navigation"]
        print(f"{row['path']:<18} {row['page'] or '':<22} {f['identity']:>10,} {f['gzip']:>8,} {f['br']:>8,} "
              f"{len(f['modules']):>3}   {n['identity']:>9,} {n['gzip']:>8,} {n['br']:>8,} {len(n['modules']):>3}")
        if args.modules:
            print(f"    first load: {' '.join(f['modules'])}")
            print(f"    navigation: {' '.join(n['modules']) or '(nothing new)'}")
            if row["dynamic"]:
                print(f"    dynamic, not followed: {' '.join(row['dynamic'])}")
    differing = [row for row in report
                 if row["preloads"]["missing"] or row["preloads"]["extra"] or row["preloads"]["repeated"]]
    print(f"preloads: {len(report) - len(differing)} of {len(report)} routes preload exactly their first load's modules")
    for row in differing:
        p = row["preloads"]
        print(f"    {row['path']}: {p['count']} links, missing {[name(m) for m in p['missing']]}, "
              f"extra {[name(m) for m in p['extra']]}, repeated {[name(m) for m in p['repeated']]}")
    if args.json:
        with open(args.json, "w", encoding="utf-8") as out:
            json.dump({"base": args.base, "from": args.home, "pages": report}, out, indent=2)
            out.write("\n")
    if args.check_preloads and differing:
        sys.exit(1)


if __name__ == "__main__":
    main()
