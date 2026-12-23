"""Takes one part of #1561's Photon half out at a time, on a runner, and says which cases fail. usage: native.py <lane> <lanes>"""
import re, subprocess, sys
from pathlib import Path
C="src/eQuantic.UI.Native.Components/"; K,S,D,A,B=C+"HeroClock.cs",C+"HeroShow.cs",C+"HeroDrawing.cs",C+"HeroAnswer.cs",C+"HeroBuilt.cs"
R,H,E,T=C+"PhotonRealizer.cs",C+"PhotonHost.cs","src/eQuantic.UI.Native.Engine/DisplayList.cs","src/eQuantic.UI.Native.Components/HeroState.cs"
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
 "host-keeps":(H,"        _heroes.Clear();\n",""),
 "over-at-landing":(K,"        if (AnyActive) End(_flights.Advance(reduced, nowMs));\n",""),
 "no-frames":(R,"heroes is { AnyActive: true } || ",""),
 "around":(K,"            if (above.Configuration is Hero) heroes.Add(above);\n",""),
 "clip-translated":(E,"        if (offset is { M11: 1, M12: 0, M21: 0, M22: 1 })\n","        if (offset.M11 < 99)\n"),
 "clip-corners":(E,"new CornerRadii(radii.TopLeft * scale, radii.TopRight * scale,\n            radii.BottomRight * scale, radii.BottomLeft * scale)","radii"),
 "clip-around":(E,"Within(Moved(baked, offset, scale))","Moved(baked, offset, scale)"),
 "clip-of-uncut":(E,"Within(Moved(baked, offset, scale)) : _clip;","Within(Moved(baked, offset, scale)) : null;"),
 "blur":(E,"DrawCommandKind.BackdropBlur ? command.StrokeWidth * scale","DrawCommandKind.BackdropBlur ? command.StrokeWidth"),
 "place-clip":(E,"(_current, _placed, _clip) = (place.Transform, place.Placed, place.Clip);","(_current, _placed) = (place.Transform, place.Placed);"),
 "place-transform":(E,"(_current, _placed, _clip) = (place.Transform, place.Placed, place.Clip);","(_placed, _clip) = (place.Placed, place.Clip);"),
}
lane,lanes=int(sys.argv[1]),int(sys.argv[2])
for name in list(M)[lane::lanes]:
    f,old,new=M[name]; p=Path(f); src=p.read_text(encoding="utf-8")
    if src.count(old)!=1: print(f"{name}: NOT APPLIED ({src.count(old)})",flush=True); continue
    text=src.replace(old,new)
    if name=="commit-early": text=text.replace("builds.EndFrame();\n\n        // The commit is whole","builds.EndFrame();\n\n        // was").replace("(#1561).\n"+COMMIT,"(#1561).\n")
    p.write_text(text,encoding="utf-8")
    b=subprocess.run(["dotnet","build","tests/eQuantic.UI.Native.Engine.Tests","-v","q","--nologo"],capture_output=True,text=True)
    if b.returncode: print(f"{name}: DID NOT BUILD "+" ".join(sorted(set(re.findall(r"error \w+: [^\[]+",b.stdout)))[:2]),flush=True)
    else:
        r=subprocess.run(["dotnet","test","tests/eQuantic.UI.Native.Engine.Tests","--no-build","--nologo","--filter","FullyQualifiedName~HeroPhotonTests|FullyQualifiedName~APictureKeepsItsClip"],capture_output=True,text=True)
        failed=sorted(set(re.findall(r"^\s+Failed \S+\.(\w+)",r.stdout,re.M)))
        print(f"{name}: {'KILLED' if failed else 'SURVIVED'} ({len(failed)}) {', '.join(failed)[:400]}",flush=True)
    p.write_text(src,encoding="utf-8")
