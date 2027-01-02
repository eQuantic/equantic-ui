import sys, pathlib
R = pathlib.Path('src/eQuantic.UI.Runtime/src')
H, L, C = R/'dom/held-places.ts', R/'shared/layout-builders.ts', R/'shared/custom-layouts.ts'
start = "  const holds = scrolledAround(boxes).map(holdOf);\n"
M = {
 'nothing-held': (H, start, "  if (boxes.length >= 0) return measure();\n" + start),
 'given-back': (H, start, "  const at = scrolledAround(boxes).map((s) => [s, s.scrollLeft, s.scrollTop] as const);\n  if (boxes.length >= 0) { measure(); for (const [s, left, top] of at) if (s.scrollLeft !== left || s.scrollTop !== top) s.scrollTo({ left, top, behavior: 'instant' }); return; }\n" + start),
 'the-nearest-alone': (H, "scrolledAround(boxes).map(holdOf)", "scrolledAround(boxes).slice(0, 1).map(holdOf)"),
 'placed-by-another-box': (H, "const positions = scroller", "const positions = false && scroller"),
 'not-the-page': (H, "if (at.scrollTop !== 0", "if (at !== document.documentElement) if (at.scrollTop !== 0"),
 'no-area': (H, "width:1px;height:1px", "width:0;height:0"),
 'always-from-the-left': (H, "left < 0 ? 'right' : 'left'", "'left'"),
 'not-a-custom-layout': (C, "  holdingPlaces(layouts.map((layout) => layout.view), () => {", "  (((_: unknown, run: () => void) => run()) as typeof holdingPlaces)([], () => {"),
 'not-as-it-is-resized': (L, "new ResizeObserver(() => remeasure([this]))", "new ResizeObserver(() => this.read())"),
}
if len(sys.argv) < 2: print('\n'.join(M)); sys.exit()
path, old, new = M[sys.argv[1]]
text = path.read_text(); assert text.count(old) == 1, (sys.argv[1], text.count(old))
path.write_text(text.replace(old, new))
