"""Takes one part of #1561's Photon half out at a time, on a runner, and says which cases fail. usage: native.py <lane> <lanes>"""
import re, subprocess, sys
from pathlib import Path
C="src/eQuantic.UI.Native.Components/"; K,S,D,A,B=C+"HeroClock.cs",C+"HeroShow.cs",C+"HeroDrawing.cs",C+"HeroAnswer.cs",C+"HeroBuilt.cs"
R,H,E,T=C+"PhotonRealizer.cs",C+"PhotonHost.cs","src/eQuantic.UI.Native.Engine/DisplayList.cs","src/eQuantic.UI.Native.Components/HeroState.cs"
PC="src/eQuantic.UI.Native.Framework/NodeState/PresenceClock.cs"
FL0="src/eQuantic.UI.Primitives/Motion/HeroFlight.cs"
COMMIT="        heroes?.Commit(builder, context, motion, timeMs);\n"
M={
 "destination-once":(S,"_flight.BoxAt(To.Box, nowMs)","_flight.BoxAt(_flight.To.Box, nowMs)"),
 "per-axis":(D,"Matrix2D.Scale(scale, scale)","Matrix2D.Scale(box.Width / Bounds.Width, box.Height / Bounds.Height)"),
 "contained":(D,"MathF.Max(box.Width","MathF.Min(box.Width"),
 "not-cut":(D,"builder.PushClip(new RRect(box));","builder.PushClip(new RRect(new Rect(-9999, -9999, 99999, 99999)));"),
 "under-the-layer":(K,"foreach (var show in Drawn()) show.DrawShuttle(frame, layout.Apart(), nowMs);","foreach (var show in Drawn()) frame.DrawAgain(show.To.Place, show.To.Place.Index, b => show.DrawShuttle(b, layout.Apart(), nowMs));"),
 "arriving-drawn":(S,"        frame.DrawAgain(To.Place, To.End, _placeholder is null ? null : builder =>","        if (_placeholder is null) return;\n        frame.DrawAgain(To.Place, To.End, builder =>"),
 "theme-role":(K,"hero.Drawn.Faces.MotionRoles.Flight","Motion.Flight"),
 "theme-of-the-host":(K,"hero.Drawn.Faces.MotionRoles.Flight","hero.Drawn.Theme.MotionRoles.Flight"),
 "own-motion":(K,"hero.Node.Motion ?? ",""),
 "shuttle-once":(S,"_built is null || _asked != asked","_built is null"),
 "shuttle-always":(S,"_built is null || _asked != asked","true"),
 "answer-rebuilt":(A,"rebuildAll: false","rebuildAll: true"),
 "fade-keeps-builders":(S,"            Dispose();\n            var child","            var child"),
 "fade-moves":(S,"        if (_flight.Fades) return;\n        var box","        var box"),
 "commit-early":(R,"        builds.EndFrame();\n",COMMIT+"        builds.EndFrame();\n"),
 "first-to-last":(K,"OrderByDescending(show","OrderBy(show"),
 "kept-picture":(D,"!Shows || ",""),
 "theme-of-answer":(A,"ReferenceEquals(stands.Faces, stands.Theme) ? built : new Theme(stands.Faces, built)","built"),
 "look-of-answer":(A,"stands.Content, StretchKind.Flex","null, StretchKind.Flex"),
 "answer-hugs":(A,"            stands.Content, StretchKind.Flex);","            stands.Content);"),
 "threw-unseen":(A,"        if (built.Threw) return false;\n",""),
 "answer-stays":(S,"        _shuttle?.Dispose();\n        _placeholder?.Dispose();\n",""),
 "path-uncaught":(FL0,"                _straight = true;\n                _pathFailed?.Invoke(error);\n","                _straight = true;\n                _pathFailed?.Invoke(error);\n                throw;\n"),
 "path-asked-again":(FL0,"                _straight = true;\n","                _straight = false;\n"),
 "path-unsaid":(K,"        _boundary = boundary;\n        _flights = new HeroFlights(PathFailed)","        _boundary = boundary;\n        _flights = new HeroFlights()"),
 "exit-keeps":(K,"        if (flown.Count > 0) motion.Presences?.LeaveOut(flown);\n",""),
 "exit-of-a-fade":(K,"if (!flight.Fades) flown","flown"),
 "exit-origin":(PC,"exit.PaintedIn.From + at >= range.From && exit.PaintedIn.From + at < range.End","at >= range.From && at < range.End"),
 "exit-to-the-end":(PC," && exit.PaintedIn.From + at < range.End",""),
 "unmount-in-flight":(K,"        _flights = new HeroFlights(PathFailed);\n        _left","        _left"),
 "answer-window-build":(A,"layout.Components, layout.WindowWidth,","layout.Components, box.Width,"),
 "answer-window-layout":("src/eQuantic.UI.Native.Framework/Layout/LayoutEngine.cs","        if (_apart) return;\n","        if (_apart && width < 0) return;\n"),
 "host-keeps":(H,"        _heroes.Clear();\n",""),
 "over-at-landing":(K,"        if (AnyActive) End(_flights.Advance(reduced, nowMs));\n",""),
 "no-frames":(R,"heroes is { AnyActive: true } || ",""),
 "around":(K,"above.Configuration is Hero)","above.Configuration is Text)"),
 "clip-translated":(E,"        if (offset is { M11: 1, M12: 0, M21: 0, M22: 1 })\n","        if (offset.M11 < 99)\n"),
 "clip-corners":(E,"new CornerRadii(radii.TopLeft * scale, radii.TopRight * scale,\n            radii.BottomRight * scale, radii.BottomLeft * scale)","radii"),
 "clip-around":(E,"Within(Moved(baked, offset, scale))","Moved(baked, offset, scale)"),
 "clip-of-uncut":(E,"Within(Moved(baked, offset, scale)) : _clip;","Within(Moved(baked, offset, scale)) : (RRect?)null;"),
 "blur":(E,"DrawCommandKind.BackdropBlur ? command.StrokeWidth * scale","DrawCommandKind.BackdropBlur ? command.StrokeWidth"),
 "place-clip":(E,"(_current, _placed, _clip) = (place.Transform, place.Placed, place.Clip);","(_current, _placed) = (place.Transform, place.Placed);"),
 "place-transform":(E,"(_current, _placed, _clip) = (place.Transform, place.Placed, place.Clip);","(_placed, _clip) = (place.Placed, place.Clip);"),
}
P="src/eQuantic.UI.Primitives/Motion/"; FS,FL,AR=P+"HeroFlights.cs",P+"HeroFlight.cs",P+"ArcFlight.cs"; TH="src/eQuantic.UI.Primitives/Theme/"
RULES={
 "turned-from-the-box":(FS,"turned is null ? from.Box : turned.BoxAt(from.Box, nowMs)","from.Box"),
 "turned-from-a-fade":(FS," && !flight.Fades",""),
 "empty-destination":(FS,"to.Box.IsEmpty || ",""),
 "empty-sides":(FS," && !side.Box.IsEmpty",""),
 "twice":(FS,"left.Count > 1 || arrived.Count > 1","left.Count > 9"),
 "twice-told":(FS,"if (ReferenceEquals(arrived[0], to)) Tell","Tell"),
 "nested-too":(FS,"            if (to.Within.Any(IsDestination)) continue;\n",""),
 "inner-first":(FS,"arrivals.OrderBy(side => side.Within.Count)","arrivals.OrderByDescending(side => side.Within.Count)"),
 "no-duration":(FS,"            if (next.IsDone(nowMs)) continue;\n",""),
 "ended-stays":(FS,"        foreach (var flight in ended) _live.Remove(flight);\n",""),
 "not-reduced-later":(FS,"        if (reduced)\n            foreach (var flight in _live) flight.Reduce(nowMs);\n",""),
 "from-shuttle-first":(FL,"To.Node.Shuttle ?? From.Node.Shuttle","From.Node.Shuttle ?? To.Node.Shuttle"),
 "to-shuttle-only":(FL,"To.Node.Shuttle ?? From.Node.Shuttle","To.Node.Shuttle"),
 "raw-time":(FL,"public double ProgressAt(double nowMs) => _run.X(Seconds(_startMs, nowMs));","public double ProgressAt(double nowMs) => Math.Min(1, Seconds(_startMs, nowMs) * 1000 / To.Motion.DurationMs);"),
 "departed-path":(FL,"if (To.Node.Path is { } path","if (From.Node.Path is { } path"),
 "fade-restarts":(FL,"_fadeStartMs ??= nowMs","_fadeStartMs = nowMs"),
 "arc-other-diagonal":(AR,"across * down >= 0","across * down < 0"),
 "arc-off-axis":(AR,"OnAxis = 2","OnAxis = 0"),
 "arc-steep":(AR,"across < down;","across > down;"),
 "theme-forward":(TH+"OverriddenTheme.cs","motion ?? inner.MotionRoles","motion ?? MotionRoles.Default"),
 "theme-own":(TH+"OverriddenTheme.cs","motion ?? inner.MotionRoles","motion is null ? inner.MotionRoles : inner.MotionRoles"),
 "token-moves":(TH+"Tokens.cs","MotionSpec Flight = new(SlowMs, Curve.Standard)","MotionSpec Flight = new(BaseMs, Curve.Standard)"),
 "handoff-moves":("docs/design/tokens.json",'"flight": { "ms": 300','"flight": { "ms": 350'),
 "handoff-forgets":("docs/design/tokens.json",'"flight": {','"fly": {'),
 "material-moves":("src/eQuantic.UI.Material/MaterialTheme.cs","new MotionSpec(500, Curve.Standard)","new MotionSpec(300, Curve.Standard)"),
 "bridge-drops":("src/eQuantic.UI.Web/ThemeBridge.cs","if (theme.MotionRoles != MotionRoles.Default)","if (theme.MotionRoles.Flight.DurationMs < 0)"),
}
FN="FullyQualifiedName~HeroPhotonTests|FullyQualifiedName~APictureKeepsItsClip"
FR="FullyQualifiedName~Hero|FullyQualifiedName~FlightPath|FullyQualifiedName~Handoff|FullyQualifiedName~MotionRoles|FullyQualifiedName~ThemeSlots"
group=sys.argv[3] if len(sys.argv)>3 else "native"
PROJECTS=[("Native.Engine",FN)] if group=="native" else [("Native.Engine",FR),("Web",FR)]
if group!="native": M=RULES
if len(sys.argv)>4: M={n:M[n] for n in sys.argv[4].split(",")}
lane,lanes=int(sys.argv[1]),int(sys.argv[2])
for name in list(M)[lane::lanes]:
    f,old,new=M[name]; p=Path(f); src=p.read_text(encoding="utf-8")
    if src.count(old)!=1: print(f"{name}: NOT APPLIED ({src.count(old)})",flush=True); continue
    text=src.replace(old,new)
    if name=="commit-early": text=text.replace("builds.EndFrame();\n\n        // The commit is whole","builds.EndFrame();\n\n        // was").replace("(#1561).\n"+COMMIT,"(#1561).\n")
    p.write_text(text,encoding="utf-8")
    failed,broke=set(),""
    for project,only in PROJECTS:
        d=f"tests/eQuantic.UI.{project}.Tests"
        b=subprocess.run(["dotnet","build",d,"-v","q","--nologo"],capture_output=True,text=True)
        if b.returncode: broke=" ".join(sorted(set(re.findall(r"error \w+: [^\[]+",b.stdout)))[:2]); break
        r=subprocess.run(["dotnet","test",d,"--no-build","--nologo","--filter",only],capture_output=True,text=True)
        failed|=set(re.findall(r"^\s+Failed \S+\.(\w+)",r.stdout,re.M))
    if broke: print(f"{name}: DID NOT BUILD {broke}",flush=True)
    else:
        failed=sorted(failed)
        print(f"{name}: {'KILLED' if failed else 'SURVIVED'} ({len(failed)}) {', '.join(failed)[:400]}",flush=True)
    p.write_text(src,encoding="utf-8")
