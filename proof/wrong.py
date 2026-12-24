"""wrong.py: each wrong version a reader would write first, over the change, built and run against the same tests."""
import os, pathlib, re, subprocess, sys
OUT = pathlib.Path(os.environ["RUNNER_TEMP"]) / "out"
TESTS = "(FullyQualifiedName~OffersPastTheEdge|FullyQualifiedName~CodeOffersOutOfSight|FullyQualifiedName~SheetFormulaEditing|FullyQualifiedName~AnchoredPanelPress)&FullyQualifiedName!~RendersThePhoton"
C, P, N, K = "src/eQuantic.UI.Components/", "src/eQuantic.UI.Primitives/", "src/eQuantic.UI.Native.Components/", "src/eQuantic.UI.Code/"
WRONG = [
    ("unchanged", []),
    ("placed against the editor's own view", [(C + "CodeEditor.cs", "_offers.Room ?? new SurfaceRoom(view, view)", "new SurfaceRoom(view, view)")]),
    ("a panel nobody sees keeps its arrows", [(K + "Editing/CodeEditorController.cs", "SignatureHelp.TakesKeys && SignatureHelp.Move(", "SignatureHelp.Move(")]),
    ("a list nobody sees keeps its arrows", [(K + "Editing/CodeEditorController.cs", "Completion.TakesKeys && Completion.Move(", "Completion.IsOpen && Completion.Move(")]),
    ("cut for the pointer as the surface is", [(N + "EmitVisitor.Offers.cs", "var input = s.Input.Unclipped();", "var input = s.Input;")]),
    ("no record as a panel", [(N + "EmitVisitor.Offers.cs", "input.Add(new PanelLayer(offered.Bounds, PositionOf(offered), input.HitCount, from, surface));", "")]),
    ("the clip around the surface kept in the picture", [(N + "EmitVisitor.Offers.cs", "s.Builder.PushPlace(offers.Place);", "s.Builder.PushPlace(offers.Place); s.Builder.PushClip(new RRect(s.Node.Bounds));"), (N + "EmitVisitor.Offers.cs", "s.Builder.Pop();", "s.Builder.Pop(); s.Builder.Pop();")]),
    ("the room in the window's coordinates under a scale", [(N + "InputSink.cs", "Transform is not { } m ? rect : m.Invert() is { } back ? back.TransformBounds(rect) : null;", "rect;")]),
    ("the window told to its very edge", [(N + "EmitVisitor.Offers.cs", "s.Motion.InSight.Inflate(-Anchored.ViewportInset)", "s.Motion.InSight")]),
    ("the keyboard's lift left out", [(N + "PhotonRealizer.cs", "InSight = new Rect(0, lift, viewportWidth, viewportHeight)", "InSight = new Rect(0, 0, viewportWidth, viewportHeight)")]),
    ("its focus stops left at the end", [(N + "EmitVisitor.Offers.cs", "return input.ReturnToDocument(offers.Document, since);", "return default;")]),
    ("drawn though its line is out of sight", [(C + "CodeOffers.cs", "room.Shown.Height > 0 && line.Bottom > room.Shown.Top && line.Top < room.Shown.Bottom;", "true;")]),
]
S = open(OUT / "summary.txt", "a")
def say(line):
    print(line, flush=True); S.write(line + "\n"); S.flush()
shard, shards = int(sys.argv[1]), int(sys.argv[2])
for at, (name, edits) in enumerate(WRONG):
    if at and at % shards != shard: continue
    kept = {}
    for path, old, new in edits:
        text = pathlib.Path(path).read_text(); kept.setdefault(path, text)
        assert old in text, (name, path)
        pathlib.Path(path).write_text(text.replace(old, new))
    log = OUT / f"wrong-{at}.log"
    with open(log, "w") as out:
        code = subprocess.run(["dotnet", "test", "tests/eQuantic.UI.Native.Engine.Tests", "--configuration", "Release", "--filter", TESTS,
                               "--logger", "console;verbosity=normal"], stdout=out, stderr=subprocess.STDOUT).returncode
    text = log.read_text(errors="replace")
    counts = " ".join(re.sub(r"\s+", " ", m).strip() for m in re.findall(r"^ *(?:Total tests|Passed|Failed):.*$", text, re.M))
    say(f"[{at}] {name}: exit {code}, {counts}")
    for line in sorted(set(re.findall(r"error (?:CS|MSB)\d+:.*", text)))[:5]: say("    " + line[:200])
    for line in re.findall(r"^  Failed .*$", text, re.M): say("    " + line.strip()[:180])
    for path, text in kept.items(): pathlib.Path(path).write_text(text)
