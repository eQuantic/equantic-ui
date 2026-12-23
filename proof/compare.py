"""Two sets of the same packages: which entries only one has, which texts differ, and how far the assemblies are in size."""
import sys, zipfile, os, hashlib, collections
a, b = sys.argv[1:]
names = lambda d: {n for n in os.listdir(d) if n.endswith(".nupkg")}
print("only the Mac has:", sorted(names(a) - names(b))); print("only this system has:", sorted(names(b) - names(a)))
noise = lambda e: e.startswith(("_rels/", "package/")) or e == "[Content_Types].xml"
lone, texts, bins, same = [], [], collections.Counter(), 0
for n in sorted(names(a) & names(b)):
    x, y = zipfile.ZipFile(f"{a}/{n}"), zipfile.ZipFile(f"{b}/{n}")
    ex, ey = ({e for e in z.namelist() if not noise(e) and not e.endswith("/")} for z in (x, y))
    lone += [f"{n}: only the Mac's has {e}" for e in sorted(ex - ey)] + [f"{n}: only this one has {e}" for e in sorted(ey - ex)]
    for e in sorted(ex & ey):
        p, q = x.read(e), y.read(e)
        if p == q: same += 1; continue
        ext = os.path.splitext(e)[1]
        if ext in (".dll", ".pdb", ".exe"): bins[(ext, "same size" if len(p) == len(q) else "other size")] += 1
        else:
            kind = "line endings only" if p.replace(b"\r\n", b"\n") == q.replace(b"\r\n", b"\n") else f"{len(p)} and {len(q)} bytes"
            texts.append(f"{n}: {e} differs ({kind})")
print("entries the same byte for byte:", same); print("assemblies that differ:", dict(bins))
for title, rows in (("ENTRIES ONLY ONE HAS", lone), ("OTHER FILES THAT DIFFER", texts)):
    print(f"{title}: {len(rows)}")
    for r in rows[:40]: print("  ", r)
