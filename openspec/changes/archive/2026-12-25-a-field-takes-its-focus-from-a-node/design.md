## Prior art

**Flutter** (`material/text_field.dart`, `widgets/editable_text.dart`, `widgets/focus_manager.dart`). `TextField` takes
`focusNode`, `autofocus` and `canRequestFocus` and no focus callback: given no node its state keeps one, and it writes
`canRequestFocus` onto it at every build, false while the field is disabled. `EditableText` builds a `Focus` around itself
and hears its node. On taking the focus it selects all of a single-line text on the web and the desktop
(`selectAllOnFocus`), and puts the caret at the end when it has no selection yet. An `autofocus` is applied only while its
scope has no focused child, which a press does not change: an `InkWell` pressed takes no focus. When the app leaves the
foreground on the web or the desktop, `FocusManager._appLifecycleChange` moves the primary focus to the root scope,
remembers the node, and gives it back on return unless something else asked. Android and iOS keep it.

**Blazor** (`Web/src/ElementReferenceExtensions.cs`, `Web/src/Forms`). `ElementReference.FocusAsync()` calls the DOM's
`focus()` through JavaScript, `autofocus` is the DOM's attribute, and `@onfocus` and `@onblur` are its events. No object
stands for a field's focus, so two fields of two components are walked by references passed by hand, and nothing says
whether one has the focus.

**.NET MAUI** (`Core/VisualElement/VisualElement.cs`). `Focus()`, `Unfocus()`, `IsFocused` and the `Focused` and
`Unfocused` events are on every element, each platform's handler deciding what they do. No autofocus and no scope.

**What we take and what we do differently.** Flutter's shape whole: the field takes a node, the node is what asks and
tells, and a window that lost the keyboard takes it from the node. Three things differ. The entry takes no node: `Focus`
is the one door to a node for any child, and the ready-made fields open it for the app. An autofocus yields to somebody
typing rather than to any focused child, because here, as in a browser, a pressed button has the focus. And the browser's
single-line field selects its text for a Tab and not for a request, as the browser's own does, where Flutter selects for
both.

## Goals / Non-Goals

**Goals:** a text field, a code surface and a sheet take, give up and tell the keyboard through a `FocusNode`, and every
decision about it is the `FocusManager`'s. The second systems of both targets are gone.

**Non-Goals:** what a field does once it has the keyboard (its caret, its input method, its undo). The mobile keyboard's
own keys. Selecting a field's text for a Tab on Photon.

## Decisions

### `Focus` is the one door, and the ready-made fields open it

`TextEntry` loses `Autofocus` and `OnFocusChanged` and gains nothing. `TextInput` builds a `Focus` around its entry with
the app's node, or with the one the realizer keeps at the position, and hears it there for its own focused border.
`canRequestFocus` is written at every build, false while the field is disabled, as Flutter's is. The fields that settle or
complain when they are left wrap the `TextInput` they build in a `Focus` of their own.

An app that listened with `onFocusChanged` writes a `Focus` around the field now, and it says nothing of the field being
disabled. A `Focus` around no control is a stop of its own (#1897), and by what the lowering saw a disabled field was no
control, so the wrapper of a field disabled while a form is saved would have been a Tab stop in the field's place. A
disabled control counts as one, on both targets: the wrapper is no stop while what it holds is disabled. In Flutter a
`Focus` is a stop whatever it holds, and an app that only listens writes `canRequestFocus: false` and
`skipTraversal: true` by hand.
Alternative: the app hands `canRequestFocus: !disabled` to the wrapper. Rejected: it is a rule each app would have to know,
for a case only a person with a keyboard meets.
Alternative: `focusNode` on `TextEntry`, as `EditableText` takes one. Rejected: it is a second way to say what `Focus` says
around every other control, and the realizers would read a node from two places.

### A surface's model holds its node

`ICodeSurfaceModel.FocusNode` and `ISheetSurfaceModel.FocusNode` take the place of a counter and a method. The realizer
attaches the node at the surface, on Photon as a link of the stop's chain and on the web by marking the textarea the
surface takes the keyboard through as a `Focus` marks its host, so no element is added and a control drawn over the text,
in a note or a card, is not the text's focus. The controller hears `Changed`. The formula bar, the name box
and the grid are three surfaces and three nodes: Enter in the bar is `sheet.FocusNode.RequestFocus()`.
A cell's entry is an editor that no surface draws: the sheet that owns the keyboard tells it when the keyboard left, with
`CodeEditorController.KeyboardLeft()`, which is what the controller itself runs when its own node loses the focus.
Alternative: the app passes the node to `CodeEditor`. Rejected: the editor's controller already is what the app holds, and
its own commands (closing the go-to field, a fold opened) ask for the focus.

### An autofocus yields to somebody typing

An autofocus asks once, when its position first appears, and is passed over while a stop that takes text holds the focus
inside its nearest scope. Flutter's rule, any focused child, would leave a field that a button shows without the keyboard:
here the press focused the button. Today's rule, always, takes it from somebody in the middle of a word. `TraversalStop`
says whether the stop takes text, which each realizer knows.
A field that opens over an editor on a key of that editor asks for itself: the find field and the go-to field hold a node
and ⌘F and ⌃G call `RequestFocus()` on it, which also brings the keyboard back to a bar that is open already.

### A window that loses the keyboard suspends the manager

`FocusManager.Suspend()` tells every node that has the focus that it lost it, and `Resume()` tells the nodes of whatever
stop has it then. Between the two the manager keeps deciding from the stop that has the focus: a layer that opens records
it, a request moves it, and an `Unfocus()` gives it up. Flutter moves the focus to the root and back, so what a layer
records meanwhile is the root.
The browser suspends on the window's `blur` unless the document still has the focus, which is a frame of the page taking
it. The macOS and Windows shells suspend when their lifecycle leaves `Resumed`, the relay they already have. Android and
iOS do not, as in Flutter: their keyboard goes with the field.

### Where the caret stands when the focus lands on a field in the browser

Measured in Chromium 145 and Firefox 146: the browser's own Tab selects all of a single-line input's text, first visit or
not, and leaves a textarea at its caret, and a script's `focus()` puts the caret at 0 the first time and restores the last
selection later. So a landing by a walk selects a single-line field's text, and a landing by a request puts the caret at
the end of a field the person has not been in. `SelectOnFocus` wins over both. A field the server's page autofocused before
the runtime arrived gets its caret at the end as the first pass finds it.

### The autofocus the server writes

A server's page focuses its first field as it is parsed, before any script. `Focus(autofocus: true)` writes the attribute
on the first text field its child lowered to, in both lowerings, and on nothing else.

### On Photon, a surface the walk reached

Tab arrives at an editor and does not enter it, so that the next Tab goes on: an editor takes Tab. That stays. Now that
arriving gives the node the focus, a name box that has it would show its text selected and refuse what is typed. So a
surface that has the focus and was not entered takes any key its model claims, but Tab and Escape, and any text, and is
entered by it. A request enters it at once, as the controller's `RequestFocus()` did.

The text comes to the host by two roads, and both lead in. A shell hands a character over once no key claimed it, so Space,
which activates a control, is left to be text there, and a character written with Option or AltGr is not a chord's. And a
shell gives the platform's input method the keyboard while what is typed is text, which `HasTextFocus` answered from the
entered field alone: `PhotonHost.TakesText` answers for a reached surface too, or a dead key pressed first there would be
lost.

### A field inside a composite

A composite is one stop, and what it holds registers none. A text field inside it still takes the keyboard by a press,
by a request or by appearing, so it is handed to the manager as a stop that a walk goes past
(`TraversalStop.SkipTraversal`), as a node that skips traversal is.

### A focus host takes the size its child was drawn at

`NumberInput`, `MoneyInput` and `FormInput` hear the keyboard leave through a `Focus` around the field they draw, where they
handed `TextInput` a callback before. On the web that host asked the child, as it was written, whether it fills, and a component
answers that it does not: only what it builds says so. In a row the field would have shrunk to its content, where Photon measures
the wrapper by its child and keeps the width.

`SafeArea` had the same question and reads the answer off what its child lowered to. The two focus hosts now read it there too,
through one function a side (`TakeAllItAsksFor`, `takeAllItAsksFor`). A bare field is read there as well: its shell is as tall as
its container by its class, to centre the field in a row, so the host hands it that height. It is not a fill, which would
stretch a field positioned in a corner of a stack down to the bottom of it. An internal callback on `TextInput` was the alternative: it
would have kept the three fields' markup, and left an app that writes `Focus(NumberInput(…))` with a field that shrinks. The
other wrappers around a component are #2637's.

### The driver keeps what it read of the page

The manager is told of the page's stops after every write, and the browser's driver read them all from the document each
time. A page with no focus node was spared, and with a node under every field no page with a form is. Measured in Chromium
with a key typed in one field while the others stand still, that reading added 0.6 ms of script to a key on a page of 78
stops, 1.9 on one of 278 and 3.9 on one of 578, and three to five times as much on a CPU four times slower.

A key moves no stop, so the driver keeps its reading and a `MutationObserver` says when it may no longer hold: an element
that came or went, or one of the attributes a stop is read from, whoever wrote it. What the window opens and closes writes
nothing, so the gates are asked again each time, each once. The same key adds 0.1, 0.3 and 0.7 ms now. What is left is the
question to each host for its node, which a build may change with nothing written, so it is asked every time.

Having the runtime's own writes say what they moved was the alternative. It misses what an escape hatch or an app's script
writes, which Tab has always seen, and puts the question in every place that writes an element. A test reads which attributes
the driver asks for and fails when one of them is not watched.

### A pressable and a table viewport stay as they are

`Pressable.CanRequestFocus` and `TableViewport.CanRequestFocus` say whether the control is a stop, and the walk decides
over stops. Flutter's `InkWell` builds a `Focus` because there only a `FocusNode` can be focused. Here a stop needs no
node, and `Focus` around a control gives it one when somebody holds it. A node and a host element for every button of a
page would be paid by every page for a node nobody reads.

## Risks / Trade-offs

- **A page with a text field downloads the walk.** Most did not. It is preloaded with the graph, so it costs bytes and no
  round trip. The proof reports the bytes. The core does not carry it.
- **`Focus` around every field adds an element per field in the browser.** The document sizes are measured. Marking the
  entry's own element would save it and give the entry a node of its own, the second door refused above.
- **An autofocus now takes the focus from a button in a scope that had it**, for any control and not only for a field.
  Said in Upgrading.
- **A window that loses the keyboard makes a form field complain on the desktop**, as it already does in the browser.

## Migration Plan

One release, with the four lines an app may meet in Upgrading: `TextEntry(…, autofocus: true)`,
`TextEntry(…, onFocusChanged: F)`, `TextInput(…, onFocusChanged: F)` and `controller.RequestFocus()`.
