## Why

Closes #2808, found while the editor's alarms were made to count (#2797).

A `CodeEditor` that scrolls its code builds only the lines in view, except on its first frame, where it builds the file. How
tall the view is comes from layout, which runs after the first build, and with no height the window was "all of them". A
Photon host of 800 by 600 laid out 20,000 lines and allocated 738 MB for the first frame of a file that long, and the second
frame laid out 51. The page a server writes is a first frame too, so its HTML held every line. A `CodeDiff` has the same
window and the same first frame.

## What Changes

- Until layout has measured the view, a `CodeEditor` and a `CodeDiff` that scroll their code take it for as tall as it can
  turn out to be: the fixed `Height` or the `MaxHeight` they state, and never over 4,320 dp. The first frame, and the page a
  server writes, build that many dp of lines however long the file is.
- A `ScrollView` on the web says where it stands as it comes on screen, as Photon's does on every frame, so an editor or a diff
  an app moves within its page draws the lines its new view shows.
- An editor or a diff as tall as its code (a Hug with no `MaxHeight`) builds all of it, as before: all of it is on screen.

Nothing changes for an app to write, and no public member is added or leaves. A file shorter than the window builds what it
built. Of docs/PRINCIPLES.md it follows the rule that a cost does not grow with what nobody sees.
