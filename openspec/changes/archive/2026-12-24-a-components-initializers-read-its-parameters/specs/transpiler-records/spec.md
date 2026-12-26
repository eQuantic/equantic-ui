## MODIFIED Requirements

### Requirement: A hydrated value holds what the wire does not carry

A record that declares a field, that declares a property which is not public, or that overrides a property its base keeps a value of, SHALL be rebuilt from the wire through its constructor, its primary one or the one `System.Text.Json` would call, and a struct from its zero, before the payload's members are adopted, so a hydrated value equals the same value built in the browser and its private state answers. A private field the server changed SHALL NOT cross.

#### Scenario: A record that overrides a stored property

- **WHEN** a page prefetches `new Square()`, a record that overrides `public virtual string Kind { get; init; } = "shape";`
  with `= "square"`
- **THEN** after hydration it equals `new Square()`, as in .NET, where the base's value was missing

#### Scenario: A record with private fields

- **WHEN** a page's state holds `record Product(int Id, string Name) { private int _views; private string _tag = Name + "!"; }`
- **THEN** after hydration it equals `new Product(1, "x")`, its hash is that value's, and its private fields hold what their initializers say
