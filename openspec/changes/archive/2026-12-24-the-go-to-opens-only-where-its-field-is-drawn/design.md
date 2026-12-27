## Prior art

**VS Code.** The chord and what it draws arrive together: Monaco registers `GotoLineAction` beside the quick input it
opens (`StandaloneGotoLineQuickAccessProvider`), and the workbench does the same with its own. For several places,
`SymbolNavigationAction` opens a peek view only when the editor is not an `EmbeddedCodeEditorWidget`, one inside another
view, such as a peek's own. There it goes to `firstReference()`, since a second view has nowhere to open. That is the
answer taken here for a host with no field.

**Flutter.** A field takes text only as a widget in the tree with a `FocusNode`: there is no way to open one that is not
built, so the defect cannot be written. This controller keeps the state apart from who draws it, which lets a test drive
it with no screen, so it has to be told.

**Blazor and .NET MAUI.** Neither ships a code editor, nor a command that opens what another component draws.

## Decisions

**The host says it, as it does for the find bar.** `HasField` is false until a host that draws the field sets it. The
alternative, a property a diff and a sheet set to turn the field off, leaves the defect in the next host that forgets.

**`GoTo.Open(mode)` still opens it.** The method is called by someone who means it, `CodeFind.Open` is the same, and an
app may open the field before it says it draws one. Only the commands, which a key reaches on its own, ask first.

**Several answers go to the first, rather than doing nothing.** F12 in a review is asked to show where a name is
defined, and an answer came. The order is the document's, as the list's is, and F4 walks from there. The first the caret
does not stand in, where VS Code takes the first whatever it is: F12 on a declaration finds its references, whose first is
the declaration itself, and a key that moves nothing reads as a dead one.

**The message follows the same property.** It is drawn beside the field by the same host. A second property would be one
more thing to forget, and no host draws one and not the other.

**The sheet's list of commands a cell has no use for is left alone.** It gives back chords that would do something to the
entry (indent, move lines). The go-to's now do nothing by themselves, in the name box too, which that list never covered.
