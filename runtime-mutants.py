"""Takes one part of #1561's browser half out at a time, in copies of the runtime, and says which cases fail."""
import os, re, shutil, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
D = Path(os.environ.get("HERO_COPIES", str(Path(__file__).parent)))
W = Path(os.environ.get("HERO_RT", "/Volumes/Data/edgar/projects/equantic/equantic-ui-hero/src/eQuantic.UI.Runtime"))
B = os.environ.get("HERO_BUN", "/Users/admin.edgar.a.mesquita/Library/Caches/eQuantic/bun-darwin/9dfe6164a38defa7d45f098e1af4b808c28dc36ea4e157234ba495af97481dcf/bun-darwin")
H, DR, TA, LH, W2 = "heroes.ts", "hero-drawing.ts", "tree-apart.ts", "lowering/hero.ts", "lowering/walk.ts"
M = {
 "box-after": (H, "  for (const state of again) state.measure(page);\n", "  afterWrite(() => { const now = heroesOnThePage(); for (const state of again) state.measure(now); });\n"),
 "destination-once": (H, "    if (!box.isEmpty) this.destination = box;\n", ""),
 "destination-lost": (H, "    if (!box.isEmpty) this.destination = box;\n", "    this.destination = box;\n"),
 "reads-all": (H, "  const again = [...shown, ...left].filter((state) => brought.has(state.node.tag));\n", "  const again = [...shown, ...left];\n"),
 "own-motion": (H, "(node.motion as MotionSpec | null) ?? ", ""),
 "theme-role": (H, "(context.faces ?? getPhotonTheme()).motionRoles.flight", "getPhotonTheme().motionRoles.flight"),
 "hidden-arm": (H, "  if (width > 0 || height > 0) return", "  if (width >= 0) return"),
 "contents-box": (H, "    ? Array.from(element.children).flatMap(boxed)\n", "    ? []\n"),
 "put-away": (H, "[...left, ...Array.from(shown).filter((state) => state.element(page) === null)]", "[...left]"),
 "navigation-late": (H, "    afterWrite(commit);\n  }\n}\n", "  }\n}\n"),
 "departed-builder-picture": (H, "    if (state.node.shuttle || drawnBy.has(state.node.tag))", "    if (state.node.shuttle)"),
 "departed-own-picture": (H, "    if (state.node.shuttle || drawnBy.has(state.node.tag))", "    if (drawnBy.has(state.node.tag))"),
 "fade-lands": (H, "    if (this.flight.fades) this.land();\n    else if (", "    if ("),
 "no-step-out": (H, "    if (view.stepOut()) afterWrite(stepBack);\n", ""),
 "no-step-back": (H, "    if (view.stepOut()) afterWrite(stepBack);\n", "    view.stepOut();\n"),
 "placeholder-stays": (H, "    this.shuttle = null;\n    this.placeholder?.dispose();\n", "    this.shuttle = null;\n"),
 "held-after": (H, "    this.arriving.release();\n", ""),
 "layer-stays": (H, "  takeLayerDown();\n", ""),
 "frames-go-on": (H, "  subscription?.dispose();\n", ""),
 "per-axis": (DR, "    const scale = Math.max(width / box.width, height / box.height);\n", "    const scale = Math.min(width / box.width, height / box.height);\n"),
 "shuttle-once": (DR, "      this.last?.progress !== progress ||\n      this.last.width !== width ||\n      this.last.height !== height\n", "      this.last === null\n"),
 "shuttle-stale": (DR, "    } else if (!this.answer.isStale) return;\n", "    } else return;\n"),
 "picture-again": (DR, " || this.covers.get(holder)?.element.dataset.picture === picture.id) continue;", ") continue;"),
 "no-fit": (DR, "    holders.forEach((holder, index) => this.covers.get(holder)?.fit(...sizes[index]));\n", ""),
 "not-contained": (DR, "      this.flying = new PictureShuttle(this.to);\n      this.flying.draw(box, progress);\n", ""),
 "placeholder-first": (DR, "      element.after(stands);\n", "      element.before(stands);\n"),
 "placeholder-z": (DR, "      stands.style.zIndex = getComputedStyle(drawn).zIndex;\n", ""),
 "placeholder-stale": (DR, "if (!this.built || this.answer.isStale)", "if (!this.built)"),
 "placeholder-spread": (DR, "    this.x += x - (own?.e ?? 0);\n", ""),
 "tree-forgets": (TA, "    this.drawn = next;\n", ""),
 "tree-stays": (TA, "    this.lowering.owner.unmountAll();\n", ""),
 "apart-hero": (LH, "  if (context.apart) return lowerNode(node.child, context, horizontalAxis, path + '/0');\n", ""),
 "subscribes-late": (H, "  subscription ??= ticker.onFrame(frame);\n  for (const flight of decided.started) views.get(flight)?.draw(now);\n", "  for (const flight of decided.started) views.get(flight)?.draw(now);\n  subscription ??= ticker.onFrame(frame);\n"),
 "placeholder-uncaught": (H, "      failed(error);\n      this.placeholder?.dispose();\n", "      throw error;\n      this.placeholder?.dispose();\n"),
 "path-unsaid": (H, "new HeroFlights(failed)", "new HeroFlights()"),
 "closed-overlay": ("lowering/containers.ts", "node.motion && node.open === false ? { ...context, offstage: true } : context", "context"),
 "offstage-arrives": (H, "    this.offstage = context.offstage === true;\n", ""),
 "layer-twice": (H, "    else if (from.offstage) this.leaving.at(0, boxed(from.element()));\n", ""),
 "leaving-held": (H, "    this.leaving.release();\n", ""),
 "wrapper-held": (H, "this.arriving.at(this.flight.opacityAt(now), boxed(element));", "this.arriving.at(this.flight.opacityAt(now), element ? [element] : []);"),
 "copy-at-screen-size": (DR, "    this.shape = laid.width > 0 && laid.height > 0 ? shapeOnScreen(element) : null;\n", "    this.shape = null;\n"),
 "own-shape-only": ("../dom/laid-out.ts", "own && around ? around.multiply(own) : (own ?? around)", "own"),
 "moved-again": (DR, "    if (this.moved)\n", "    if (this.moved && this.size === null)\n"),
 "placeholder-screen-size": (DR, "new HeroPlaceholder(picture.size, ", "new HeroPlaceholder(new Size(picture.box.width, picture.box.height), "),
 "placeholder-unscaled": (DR, "shapeAround(drawn)?.inverse().transformPoint(away) ?? away", "away"),
 "root-iframe": ("../dom/picture.ts", "} else if (drawn.matches(", "} else if (drawn !== copy && drawn.matches("),
 "looks-lost": ("../dom/picture.ts", "(name.startsWith('data-eq-') && !LOOKS.includes(name))", "name.startsWith('data-eq-')"),
 "look-around": ("../dom/picture.ts", "  return [...styles, ...looks.map((look) => [look, ''] as const)];", "  return looks.length > 9 ? [] : styles;"),
 "one-mark": (LH, "inner === undefined ? mark : `${mark} ${inner}`", "mark"),
}
SPECS = ["src/shared/heroes.spec.ts", "src/dom/picture.spec.ts"]
def copy(n):
    c = D / f"c{n}"
    subprocess.run(["rsync", "-a", "--delete", "--exclude", "node_modules", f"{W}/", f"{c}/"], check=True)
    if not (c / "node_modules").exists(): (c / "node_modules").symlink_to(W / "node_modules")
    return c
def lane(names, n):
    c, out = copy(n), []
    for name in names:
        if name != "none":
            f, old, new = M[name]; p = c / "src/shared" / f; src = p.read_text()
            if src.count(old) != 1: out.append(f"{name}: NOT APPLIED ({src.count(old)})"); continue
            p.write_text(src.replace(old, new))
        r = subprocess.run([B, "x", "vitest", "run", *SPECS, "--testTimeout", "30000"], cwd=c, capture_output=True, text=True)
        if name != "none": p.write_text(src)
        text = re.sub(r"\x1b\[[0-9;]*m", "", r.stdout + r.stderr)
        failed = re.findall(r"× (.+?) \d+ms", text)
        total = re.search(r"Tests .*", text)
        out.append(f"{name}: {total.group(0) if total and 'no tests' not in total.group(0) else text[:900]}\n" + "".join(f"    - {x}\n" for x in failed))
    return out
names = sys.argv[1:] or ["none", *M]
lanes = [names[i::3] for i in range(3)]
with ThreadPoolExecutor(3) as pool:
    for res in pool.map(lane, lanes, range(3)): print("\n".join(res), flush=True)
