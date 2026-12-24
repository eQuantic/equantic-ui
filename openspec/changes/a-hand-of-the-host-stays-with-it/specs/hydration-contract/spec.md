# hydration-contract Specification Delta

## ADDED Requirements

### Requirement: What is no data stays with the side that made it

A member of a component that holds a hand of the host SHALL NOT cross, and the browser SHALL start with
the one its own code makes. A hand is a class the SDK declares that cannot be made again from what it
answers in public (the navigator, a context, a controller, a focus node, a key, a node of the tree), a
class of the app's that derives from one, a collection, an array or a tuple of them, a type parameter
held to one, and a class or a record with a member the wire writes that is never null, holds what the
value was given and is one. A member computed from the others SHALL say nothing of its type. Any other
record, struct or class of the app's, and a class of the SDK's that is filled in through its public
properties or built from what it answers, and whose methods in the browser only read it, are data and
SHALL cross. A service the container hands a page SHALL be read as the boundary's rule for a server's
value says, whatever its class.

#### Scenario: A navigator in a field

- **WHEN** a page that prefetches sets `_navigator = Navigator.Of(context)` in `Build` and calls
  `_navigator.Go("/")` from a button
- **THEN** the page starts in the browser, the data it sends holds nothing for `_navigator`, and the
  button navigates

#### Scenario: A controller made by the field

- **WHEN** a page that prefetches declares `CodeEditorController _editor = new("one\ntwo")` and its
  `Build` writes `_editor.Document.LineCount`
- **THEN** the browser's first build writes `2`, as the server did

#### Scenario: A record that holds a node

- **WHEN** a page that prefetches declares `List<Entry> _entries` where `Entry` is
  `record Entry(string Title, VisualNode Icon)`
- **THEN** the data it sends holds nothing for `_entries`, and one whose icon is `VisualNode?` crosses

#### Scenario: A record that computes a node

- **WHEN** a page that prefetches declares `Product? _product` where `Product` is `record Product(string Name)`
  with `public VisualNode Badge => new Text(Name);`
- **THEN** the product crosses, and the browser draws the badge it computes from the name

#### Scenario: Parsed data

- **WHEN** a page's `PrefetchAsync` fills a `List<MarkdownBlock>`
- **THEN** the list crosses, and the browser's first build draws it

### Requirement: Filling in a hand on the server fails the build

The build SHALL refuse with EQ2117, an error, a component whose server-only code, its `PrefetchAsync`
(one that overrides a base's included) or a `[ServerOnly]` member, writes to a member that holds a hand
of the host, calls a method on it that may change it, writes one of its members or elements or hands it
to a method that may change it. It SHALL follow the hand by the locals that name it, a pattern's and a
loop's included, and into the private methods that server-only code alone calls. The message SHALL name
the component, the member and the place, and say to keep what was loaded in a field of its own and use it
in `Build`. A read of what a hand answers SHALL be accepted, one given by a query or by a method that
takes nothing and whose answer is used included, and so SHALL any use of a service the container hands a
page, and a private method the browser's code calls too.

#### Scenario: An editor filled by the prefetch

- **WHEN** a page's `PrefetchAsync` runs `_editor = new CodeEditorController(await LoadAsync())`
- **THEN** the build fails with EQ2117 naming the page, `_editor` and the assignment

#### Scenario: Where the page stands

- **WHEN** a page's `PrefetchAsync` reads `_navigator?.Location`
- **THEN** the build succeeds

#### Scenario: An editor filled under another name

- **WHEN** a page's `PrefetchAsync` runs `if (_editor is { } editor) editor.Insert(text)`, or calls a private
  method of the page that runs `_editor.Insert(text)` and that nothing else calls
- **THEN** the build fails with EQ2117 naming the page, `_editor` and the call
