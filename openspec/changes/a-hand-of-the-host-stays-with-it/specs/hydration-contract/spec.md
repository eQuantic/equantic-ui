# hydration-contract Specification Delta

## ADDED Requirements

### Requirement: What is no data stays with the side that made it

A member of a component that holds a hand of the host SHALL NOT cross, and the browser SHALL start with
the one its own code makes. A hand is a class the SDK declares that cannot be made again from what it
answers in public (the navigator, a context, a controller, a focus node, a key, a node of the tree), a
class of the app's that derives from one, a collection, an array or a tuple of them, a type parameter
held to one, and a class or a record with a member the wire writes that is never null, holds what the
value was given and is one. A member computed from the others SHALL say nothing of its type. Any other
record, tuple, struct or class of the app's, and a class of the SDK's that is filled in through its public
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
of the host, calls a method on it that may change it, writes one of its members or elements, subscribes to
one of its events or hands it to a method that may change it. It SHALL follow the hand by the names the
code gives it alone, a pattern's, a loop's, an `out` argument's and a lambda's parameter included, out of
the list, the dictionary or the query's answer that holds it, into an object the hand keeps, and into the
private methods that server-only code alone calls. A name written on several lines SHALL be followed where
each of them gives it a hand. The message SHALL name the component, the member and the place, and say to keep
what was loaded in a field of its own and use it in `Build`. A read of what a hand answers SHALL be accepted:
one given by a query, by a method that takes nothing and whose answer is used, and by a method of the app's
own data whose name's first word is no verb of change. So SHALL a write to a list or a struct of the code's
own that holds the hand, the making of a record or an object of the SDK's that is given it, any use of a
service the container hands a page, and a private method the browser's code calls too, from wherever the
component is written: another method, an interface's member, a constructor, an initializer or a type inside it.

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

#### Scenario: Editors in a dictionary

- **WHEN** a page's `PrefetchAsync` runs `foreach (var pair in _editors) pair.Value.Insert(text)` over a
  `Dictionary<string, CodeEditorController>`
- **THEN** the build fails with EQ2117 naming the page, `_editors` and the call

#### Scenario: A list a hand keeps

- **WHEN** a page's `PrefetchAsync` runs `_editor.KeyBindings.Add(binding)`, or `_chapter.Lines.Add(line)` where
  `_chapter` is an object of the app's that always holds a node
- **THEN** the build fails with EQ2117 naming the page, the member and the call

#### Scenario: One of two editors

- **WHEN** a page's `PrefetchAsync` declares `CodeEditorController editor;`, gives it `_first` in one branch and
  `_second` in the other, and runs `editor.Insert(text)`
- **THEN** the build fails with EQ2117 naming the call

#### Scenario: A list the other way round

- **WHEN** a page's `PrefetchAsync` counts the nodes of `_nodes.Reverse()`, a query of a read-only list
- **THEN** the build succeeds

#### Scenario: A list of the code's own

- **WHEN** a page's `PrefetchAsync` runs `var open = _editors.Where(IsOpen).ToList(); open.Clear();`
- **THEN** the build succeeds

#### Scenario: A method a component inside the page calls

- **WHEN** a page's `PrefetchAsync` calls its private `Fill()`, and so does a button of a component declared
  inside the page
- **THEN** the build succeeds

#### Scenario: A type with no end of types in it

- **WHEN** a page keeps a `Tree<int>`, where `Tree<T>` is a class or a record with a member of type `Tree<List<T>>`
- **THEN** the build ends, and the member crosses

#### Scenario: Many of one generic type side by side

- **WHEN** a page keeps a record of nine cells of data, `Cell<int>` to `Cell<decimal>`, and a `Cell<VisualNode>`
- **THEN** the data it sends holds nothing for it
