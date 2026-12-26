## MODIFIED Requirements

### Requirement: A value crosses under the name the browser reads it by

Every value a component carries to the browser SHALL cross under the name its browser-side code reads
it by, whether the C# declares it as a field, an auto-property or a captured primary-constructor
parameter, for a server render and a client navigation alike. So SHALL each member of a value it carries, at any depth, in a
page's state, in what a Server Action answers and in a topic's payload: the name is the twin's, whatever capitals the C# name
starts with, and whatever name `[JsonPropertyName]` gives the member in JSON of the app's own, which SHALL keep it. A member
and the one it overrides or hides SHALL cross as one, the value's own, or not at all where `[JsonIgnore]` keeps the value's own
off the wire, and two only a case apart SHALL cross as two, in an action's argument too, which is otherwise read in whatever
case a client writes a name. What `[JsonExtensionData]` marks SHALL
cross under its member's name like any other dictionary.

#### Scenario: An auto-property a prefetch fills

- **WHEN** a page declares `public long Downloads { get; private set; }`, its `PrefetchAsync` sets it to
  `42`, and its `Build` writes `Downloads`
- **THEN** the served HTML shows `42`, and the browser's first build after hydration shows `42` too,
  where it showed the property's default before

#### Scenario: A captured primary-constructor parameter a prefetch rewrites

- **WHEN** a component `Quote(string symbol)` is built with `"acme"`, its `PrefetchAsync` sets
  `symbol = "ACME"`, and its `Build` writes `symbol`
- **THEN** the browser's first build writes `ACME`, as the server did

#### Scenario: The same names on a client navigation

- **WHEN** the browser navigates, without a reload, to the page with the auto-property above
- **THEN** the state the router receives carries `42` under the name the page reads, and the page draws
  `42`

#### Scenario: A member that starts with two capitals

- **WHEN** a page's prefetch, or a Server Action, answers `record Product(long ID, string SKU, decimal URLPrice)`
- **THEN** the browser's `ID`, `SKU` and `URLPrice` answer what the server's did, the `long` past 2^53 and the `decimal` exact

#### Scenario: A member named for the app's own JSON

- **WHEN** a class that crosses has `[JsonPropertyName("sku_code")] public string Sku { get; set; }`
- **THEN** `Sku` answers in the browser what it does on the server, and the app's own `JsonSerializer.Serialize` writes `sku_code`

#### Scenario: A computed member named for the app's own JSON

- **WHEN** a Server Action answers a record with `[JsonPropertyName("sum")] public int Total => Qty * Price`
- **THEN** its response holds neither `sum` nor `total`, and the page's `Total` answers what the server's does

#### Scenario: An override of a member named for the app's own JSON

- **WHEN** a base has `[JsonPropertyName("display_name")] public virtual string Name`, and the value that crosses overrides it
- **THEN** the value crosses with one `name`, and the browser's `Name` answers what the override did on the server

#### Scenario: An argument with two members only a case apart

- **WHEN** an action takes a class with `long ID` and `int Id`, and the browser calls it with `{"iD":"5","id":6}`
- **THEN** the action's `ID` is 5 and its `Id` is 6, where the call was refused

#### Scenario: Extension data with an entry named as another member

- **WHEN** a record with a `Qty` of 2 and a `[JsonExtensionData]` dictionary that holds `qty` and `x` is in a page's state
- **THEN** the browser's `Qty` is 2, and its dictionary holds both entries
