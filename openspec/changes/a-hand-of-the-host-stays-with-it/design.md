# Design

## Prior art

- **Flutter** has no such crossing: a widget's state never leaves the process that built it. What it says of the objects
  themselves is what decides here: a `TextEditingController`, a `FocusNode` and a `NavigatorState` belong to the state
  that made them, which disposes of them, and what is restored between two runs is named one by one, as data
  (`RestorationMixin`, `RestorableProperty`), never a controller. `RestorableTextEditingController` stores the text and
  makes a new controller from it.
- **Blazor** names what crosses as well: `[PersistentState]` on a property, or `PersistentComponentState.PersistAsJson`.
  `NavigationManager` and `ElementReference` are injected or captured on each side, and an instance kept in a field is
  simply not carried.
- **.NET MAUI** carries nothing between processes. Its handlers rebuild every platform object from the data of the view.

All three carry data by name and make the objects again. Here what a component holds crosses with nothing to write, which
is the better default and stays: the build is what tells data from the rest.

## Decisions

### D1. The build decides, in the manifest

The manifest is the one description of what crosses, written once and read by the server, which writes the payload, and
by eqc, which writes how the twin adopts it. Leaving a member out there leaves it out of both. Making the runtime's
navigator a class, so that the crossing did not throw, would have replaced the browser's navigator with a copy that goes
nowhere.

### D2. What a type declares says what it is

The alternatives were a list of the types that stay, and an attribute on each. A class the SDK gains tomorrow is in
neither until someone remembers, and what happens then is what happened here: nothing says so. The declaration already
tells the two apart. Data can be made again from what it answers: it is filled in through its public properties, or built
from parameters it answers again under their names, and its methods only read it. An object that works with something it
keeps in private has methods that take something or answer nothing, an event, or no public way to be made.

What makes one a hand is its private state, and a compilation reads none of a referenced assembly's. So the rule reads
what is public, and a test reads the private state by reflection, for every class of every assembly an app compiles
against: one that keeps something in private never crosses. A new class that breaks the rule fails that test.

The rule errs on one side. A class with no private state and a method that takes something (`UploadPolicy.Accepts`) stays,
though a copy of it would have worked: the browser has the one its field's initializer made, and a page that fills one in
on the server is told by EQ2117.

### D3. A class of the app's own is data, unless it always holds a hand

An app's class or record crosses by its public properties, as it always did. One with a member the wire writes that is
never null and is a hand brings the hand with it every time: a copy of `record Entry(string Title, VisualNode Icon)`
would have a title and no icon, and the page would throw where it draws it. So it stays, as a whole, and a prefetch that
fills a list of them is told to keep what it loaded instead. The same is asked of the SDK's own records, an
`AccordionItem` with its title and its content.

A member that may be null says nothing of the value, which is whole without it: a `CodeCompletionItem` whose `Snippet`
is null crosses today and draws, and refusing it would break a page that works. Which members the wire writes is one
answer for eqc and for the manifest (`WireMember`): the twin of a type and the crossing of its values read the same.

An app's class that derives from a class of the SDK's is the SDK's in what matters: a component, a focus node.

A service the container hands a page is not a hand, whatever its class: it is the server's to use, and what the browser
reads of it crosses as its projection, or is EQ2114.

### D4. What the server fills in is an error

A member that stays and is written by server-only code is drawn by the server and gone in the browser. That is the
failure EQ2114 exists to refuse for a service, so it is refused here too, where the code writes it: an assignment, a
method called on it or on a hand it answers, one of its members written, or handing it to a method. A read is not one: a
prefetch may ask the navigator where the page stands.

It is a code of its own. EQ2114 says that the build cannot follow a use, and its remedy is to decide on the server. Here
the build follows it well, and the remedy is the opposite: keep the data, and give it to the object in the browser.
