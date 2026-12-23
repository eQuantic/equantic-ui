"""Each wrong change alone, and the tests that notice it. Usage: hero-mutants.py <group>"""
import re, subprocess, sys
from pathlib import Path
P = "src/eQuantic.UI.Primitives/"
FLIGHTS, FLIGHT, ARC, GEO = P + "Motion/HeroFlights.cs", P + "Motion/HeroFlight.cs", P + "Motion/ArcFlight.cs", P + "Geometry/Geometry.cs"
LERP = [(GEO, f"a.{m} + (b.{m} - a.{m}) * t", f"(float)(a.{m} + ((double)b.{m} - a.{m}) * t)") for m in ("X", "Y", "Width", "Height")]
NATIVE = ("tests/eQuantic.UI.Native.Engine.Tests", "FlightPathTests|HeroFlightsTests|HandoffTokenPinTests|HandoffSdkCoverageTests")
WEB = ("tests/eQuantic.UI.Web.Tests", "ThemeMotionRolesTests|ThemeSlotsTests")
CONF = ("tests/eQuantic.UI.Conformance.Tests", "HeroFlightConformanceTests|MotionRolesConformanceTests")
GROUPS = {
    "native-1": (NATIVE, {
        "none": [],
        "the arc always takes the first diagonal": [(ARC, "var falls = across * down >= 0;", "var falls = true;")],
        "an empty box counts": [(FLIGHTS, " && !side.Box.IsEmpty)", ")"), (FLIGHTS, "to.Box.IsEmpty || left.Count == 0", "left.Count == 0")],
        "a turned flight starts at the box it left": [(FLIGHTS, "turned.BoxAt(from.Box, nowMs)", "from.Box")],
        "the departed Hero's shuttle comes first": [(FLIGHT, "To.Node.Shuttle ?? From.Node.Shuttle", "From.Node.Shuttle ?? To.Node.Shuttle")]}),
    "native-2": (NATIVE, {
        "a Hero inside a flying one flies too": [(FLIGHTS, "if (to.Within.Any(IsDestination)) continue;", "")],
        "the token moves alone": [(P + "Theme/Tokens.cs", "Flight = new(SlowMs, Curve.Standard)", "Flight = new(250, Curve.Standard)")],
        "the lerp runs in double": LERP}),
    "web": (WEB, {
        "none": [],
        "an override forgets the theme's roles": [(P + "Theme/OverriddenTheme.cs", "motion ?? inner.MotionRoles", "motion ?? MotionRoles.Default")],
        "the bridge writes no roles": [("src/eQuantic.UI.Web/ThemeBridge.cs", "if (theme.MotionRoles != MotionRoles.Default)", "if (theme.MotionRoles != MotionRoles.Default && theme.MotionRoles.Flight.DurationMs < 0)")]}),
    "conformance": (CONF, {
        "none": [],
        "the lerp runs in double": LERP,
        "the browser's lerp rounds once": [("src/eQuantic.UI.Runtime/src/shared/value-types.ts", "f(from + f(f(to - from) * s))", "f(from + (to - from) * s)")]}),
}
(project, names), mutants = GROUPS[sys.argv[1]]
wrong = 0
for name, edits in mutants.items():
    kept = {f: Path(f).read_text() for f, _, _ in edits}
    for f, old, new in edits:
        text = Path(f).read_text()
        assert text.count(old) == 1, (name, f, old, text.count(old))
        Path(f).write_text(text.replace(old, new))
    run = subprocess.run(["dotnet", "test", project, "--filter", "|".join("FullyQualifiedName~" + n for n in names.split("|"))], capture_output=True, text=True)
    for f, text in kept.items(): Path(f).write_text(text)
    out = run.stdout + run.stderr
    failed = sorted({m.split(".")[-2] + "." + m.split(".")[-1] if "(" not in m else m[-150:] for m in re.findall(r"^\s+Failed (.+?) \[", out, re.M)})
    total = re.findall(r"(?:Passed|Failed)!.*", out)
    print(f"## {name}: {total[-1][:110] if total else 'DID NOT BUILD'}")
    for f in failed[:12]: print("   ", f)
    if not total: print("\n".join(sorted(set(re.findall(r".*error .*", out)))[:6]))
    wrong += not total or (bool(failed) != bool(edits))
sys.exit(1 if wrong else 0)
