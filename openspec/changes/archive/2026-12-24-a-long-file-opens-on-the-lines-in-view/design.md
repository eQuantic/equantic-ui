## Prior art

**Flutter.** A viewport is laid out before its children exist: `RenderSliverMultiBoxAdaptor` asks its element to create a
child while it lays itself out, inside `invokeLayoutCallback`, so the first frame already knows its height. Here a component
builds its tree and layout reads it, on Photon and in a browser alike, and the page a server writes has no layout at all. The
first build has to assume something.

**Blazor.** `Virtualize` draws no item on its first render. Its capacity is 0 until an `IntersectionObserver` in the page says
how much room there is, so the page a server writes holds an empty spacer and the person sees a blank first. That is what
#2808 asks not to do.

**.NET MAUI.** `CollectionView` is the platform's own list, which measures before it asks for a cell.

**VS Code.** Monaco measures its container before it draws a line, and draws nothing on a server.

**This tree.** `ListView` guesses a dozen rows, `CustomScrollView` 800 dp and `TableView` 1,024 by 768 for the same first
frame. A typical window leaves the rest of a taller one blank until the next frame.

## Decisions

**The guess is an upper bound, not a typical window.** A line too many costs a line nobody sees, once. A line too few is a
hole a person sees. 4,320 dp is a screen of 8K at its own size, taller than a 4K one stood on its side, and about 250 lines at
the editor's default size, against the 20,000 of the file that was measured. A window taller than that gets the rest a frame
later.

**What the component states is tighter, so it is used.** An editor of 400 dp or capped at 400 builds 400 dp of lines.

**The bound is a constant, never measured.** The server and the browser build the same first frame, which hydration needs.

**The window starts where the view does.** A reveal asked before the view is known asks nothing
(`CodeEditorController.RevealInCenter`), so an editor just opened stands at its start. One that grew with its code and scrolls it
again keeps the last request it made, and both targets honour that request in a view just mounted, before the view says where it
stands. So the first window is taken from the request.

**`CodeBlock.WindowOf` still answers "all of them" for no viewport.** A snippet has none. The two components that scroll say
which viewport they have or take (`CodeBlock.ViewportOf`), and the block is handed the same number, so the marks and the lines
cannot disagree.
