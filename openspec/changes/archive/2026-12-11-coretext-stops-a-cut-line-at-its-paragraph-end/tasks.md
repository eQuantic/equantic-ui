## 1. The fix

- [x] 1.1 `LineAt` returns the frame's line when it ends at a hard break, and rebuilds a cut line to its paragraph's end
- [x] 1.2 `ALineThatEndsItsParagraph_IsNotCut_OnCoreText`, the Mac twin of the DirectWrite case: fails before the fix (the line was marked as cut), passes after
- [x] 1.3 `ACutLine_StopsAtItsParagraphEnd_OnCoreText`: a line cut inside its paragraph keeps its mark and draws the same glyphs with or without a paragraph after it; it fails with the wrong fix of leaving every line with a hard break after it unmarked
