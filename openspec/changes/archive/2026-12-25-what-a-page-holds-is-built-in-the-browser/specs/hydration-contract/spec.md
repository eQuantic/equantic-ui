## ADDED Requirements

### Requirement: A prefetch that puts in an app's object what cannot cross is refused

A class of the app's own, in its project or in one it references, SHALL be known by its source to keep state it does not
show: a field that no public property answers with as it is, one shown as a type that says less than the field's does, a
parameter its constructor captured, a delegate, an event, the store a base keeps for a property the class answers alone, and
any of these in a class it derives from, or in one the object may be of below the class it is held as. A prefetch that
leaves such state other than the browser's own object has it, by assigning the member that holds the object, setting one of
the object's members or calling a method that changes it, SHALL fail the build with EQ2021, where it does so, when code the
browser runs reads that state. What the object's construction gives a field in the browser too SHALL NOT count, and of
an object made where the prefetch gives it (`new Counter { Title = "a" }`) nothing else has given it anything, whatever the
class's methods would do. Nor SHALL what a setter works out from the value it takes count, or what it sets to what the field
starts with. What the component's own constructor did to the object the prefetch puts another in place of SHALL count, since
the browser's object has it. Any other value a setter gives beside its own SHALL, a value it gives under a condition among them, since the browser runs a setter where the value that arrived
is not the one the object holds, and the server ran it where the prefetch did. The message SHALL name the member, what the class keeps, the
member that reads it, and where to make the object instead.

The work SHALL be read wherever the prefetch's code goes: through a local, a tuple, a pattern, a loop, a method of the
component, a method, a constructor or a service that takes the object, a method handed over by its name, an extension, a
property or a method of the component that answers with it, a query, and a call of .NET's that hands the object on
(`_carts.ForEach(cart => cart.See())`, `_carts.Where(…)`). A call that only asks the object something SHALL NOT refuse it, nor
SHALL work on a list .NET copied the objects into. What the browser reads SHALL be read through each override and each
implementation a call may reach, and through what .NET asks of an object it is handed: its text, its equality, its order.
Where the component is handed whole to code the build has no source of, EQ2021 SHALL be a warning where the member is
declared, a private one a public method of the component works on among them.

What the wire says nothing of SHALL be refused by the same rule: a value held as an interface or an abstract class the
browser calls, one held as a class others derive from where the browser's code depends on which it is (a test, a cast, a loop
or an `OfType` that names one, `GetType()`, or a member one of them overrides) and the work does not say, and a collection class of the app's own the browser calls what it declares of, which crosses as the list of its items. A
Server Action whose answer the browser cannot make again SHALL be refused where it declares what it answers with. A member
of an interface's type never crosses, and one the prefetch gives a value SHALL be refused where the browser reads the member;
a service the component was handed SHALL NOT be refused for being called. What a prefetch does to a hand of the host SHALL be
EQ2117 alone.

#### Scenario: A cart the browser goes on counting

- **WHEN** a page's `PrefetchAsync` runs `_cart = new Cart(); _cart.See();`, `See` adds to a private `_seen`, and `Build`
  calls `_cart.Said()`, which reads it
- **THEN** the build fails with EQ2021, which names `_cart`, `_seen` and `Said`

#### Scenario: A counter a press changes

- **WHEN** a page's `PrefetchAsync` runs `_counter = new Counter { Title = "t" }`, and only a press calls `Click`, which adds to
  a private `_clicks` that `Said` reads
- **THEN** it builds, and the browser's counter starts at the zero the server's did

#### Scenario: A setter that marks the object

- **WHEN** `Owner`'s setter sets a private `_dirty` to true, `Rename` writes the field `Owner` answers with past it, `Said` reads
  `_dirty` in the browser, and a prefetch calls `Rename`
- **THEN** the build fails with EQ2021, since the browser gives the name through the setter

#### Scenario: A list shown as less than it holds

- **WHEN** an `Order` keeps a `List<Line>`, shows it as `IReadOnlyList<ILine>`, whose `ILine` has no quantity, and sums the
  quantities in a method the browser calls, and a prefetch adds a line
- **THEN** the build fails with EQ2021, since the wire says of each line what `ILine` shows

#### Scenario: An object made from what was loaded

- **WHEN** the prefetch sets `_email` and the page's `Build` runs `_form ??= FormOf(_email)` once `_email` is not null
- **THEN** it builds, and the form holds the email the server loaded in the served page and in the browser

#### Scenario: An object only Build makes

- **WHEN** `Build` runs `_cart ??= CartOf(_lines)` once the prefetch has filled `_lines`, no code of the server's gives `_cart` a
  value, and a `Cart` counts to itself
- **THEN** the page's data says nothing of `_cart`, and the browser makes it from `_lines` as the server did, on a first load
  and on a navigation

#### Scenario: What a class below keeps

- **WHEN** a page holds `Shape _held = new Circle()`, its prefetch runs `if (_held is Circle circle) circle.Grow()`, which adds to a
  private `_round`, and the browser calls `_held.Area()`, which `Circle` answers from it
- **THEN** the build fails with EQ2021, which names `_round`

#### Scenario: What the browser never reads

- **WHEN** a page's prefetch loads an `Order` that keeps a private version number for its repository, and the page draws
  the order's lines
- **THEN** it builds, and the browser draws the lines

#### Scenario: A helper only the prefetch calls

- **WHEN** a private method of the page that only its `PrefetchAsync` calls reads what the class keeps
- **THEN** it builds, since the browser never runs that method

#### Scenario: An interface the browser calls

- **WHEN** a page keeps `private IPrice? _price`, its prefetch assigns one, and its `Build` calls `_price.Text()`
- **THEN** the build fails with EQ2021, since nothing sent says which class it is

#### Scenario: A page handed to a package's code

- **WHEN** a page's prefetch runs `await loader.Fill(this)`, where the loader is a package's, and the page shows a public
  `Cart` whose browser code reads a private `_seen`
- **THEN** the build warns with EQ2021 at `Cart`, and the cart crosses as what it shows

### Requirement: A class's value is an object of its class in the browser

A value of a class of the app's whose code the browser runs SHALL be an object of that class in the browser. The object the
component's own construction put in the member SHALL stay, with what it keeps to itself, and SHALL be given each member that
arrived: the very object, so what the component handed it to still points at it, and a copy only where the server's code puts
another in the member. So SHALL the objects of a list, where the server's code leaves which ones it holds as it was, and one an
object that stays holds in its turn. A list, a set or a dictionary an object that stays holds SHALL be the one it was made with,
holding what arrived, since the class may have made another field over it. An object SHALL NOT be asked its getters before it
was given what arrived. Where the member holds none, one SHALL be made by the class's own constructor, as System.Text.Json makes it, the one
without parameters or the one whose parameters are its members, and given each member too; a class with no such constructor
SHALL be rebuilt on its prototype. A member SHALL be given through its setter, and the field it answers with SHALL be left
holding what arrived, which is what the server's held, and so SHALL a member another's setter marked; one that answers alone over a base that sets it SHALL be given to
nothing. A value of the same class it holds SHALL be one too, at any depth, in a record, a struct and an array as in a list,
and so SHALL what a Server Action answers with. A member an attribute leaves out by its value, a null or a default, SHALL
cross all the same, since one that is not there would leave the object with what its constructor gave it. A class whose code
the browser never runs SHALL cross as the data it shows, and its module SHALL NOT be reached; where the member holds an object of
the component's own making and no code of the server's puts another there, that object SHALL be the one given the data. A class
whose getter reads what is outside the object (a static the app's code sets, the time, the culture) is run where the browser
reads it. A collection class of the app's own, whose code the browser runs, SHALL be left as the object that holds it made it, and
the rest of that object SHALL cross. A plain class of the app's SHALL be described by its members where no component holds it
too, in a record and in a topic's payload, so a value of the vocabulary in one is on its twin.

#### Scenario: A list behind a read-only property

- **WHEN** a prefetch loads a `Basket` that adds to a private list and shows it as `Lines => _lines`, and the browser
  calls `Add("milk")` on it
- **THEN** `Lines` answers what the server loaded and `milk`

#### Scenario: A total that follows what the page writes

- **WHEN** a page keeps an `Order` whose `Total` is `Quantity * Price`, its prefetch sets `Price` to 10, and a press adds 1
  to `Quantity`
- **THEN** the page draws 10 and then 20, as .NET answers

#### Scenario: A constructor that works on what it takes

- **WHEN** `Discount(double percent)` keeps `percent / 100` in `Percent`, and a prefetch assigns `new Discount(20)`
- **THEN** `Percent` answers 0.2 in the browser, as on the server, and not what the constructor makes of 0.2

#### Scenario: A key the constructor draws

- **WHEN** a page keeps `new Ticket()`, whose `Id` starts as `Guid.NewGuid()`
- **THEN** the browser's `Id` is the one the server drew

#### Scenario: An object another was made over

- **WHEN** a page's constructor makes `_shelf = new Shelf(_cart)`, which keeps the cart to itself, and the prefetch sets a member
  of `_cart`
- **THEN** what `_shelf` says of the cart in the browser is what it said on the server

#### Scenario: An object that is data, another was made over

- **WHEN** `Shelf(Cart cart)` says `cart.Owner`, `Cart` has no code but its properties, a page's constructor makes
  `_shelf = new Shelf(_cart)`, and the prefetch sets `_cart.Owner`
- **THEN** `_shelf` says in the browser the owner the server loaded

#### Scenario: A field made over a list the class keeps

- **WHEN** a class keeps `_items` and a `Totals` made over it, shows `Items => _items`, and a prefetch adds to it
- **THEN** what the totals sum in the browser is what they sum on the server

#### Scenario: A rectangle in a class of the app's

- **WHEN** a record holds a `Panel`, a plain class with a `Rect Area`, and a page draws `Panel.Area.Right`
- **THEN** the browser draws what the server drew, as it does of a topic's payload that is a `Panel`

#### Scenario: A null an attribute leaves out

- **WHEN** a member with `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` starts as `"none"` and the prefetch sets
  it to null
- **THEN** it is null in the browser

#### Scenario: A thread of comments

- **WHEN** a `Comment` holds a list of `Comment`, a prefetch loads three levels of them, and `Build` calls `Count()`, which
  each one calls on its replies
- **THEN** it answers in the browser what it answers on the server

#### Scenario: A base's store under an override

- **WHEN** `class Shape { public virtual string Name { get; set; } = "shape"; }` has a `Loud` that answers
  `base.Name.ToUpperInvariant()`, and a page's state holds one
- **THEN** the store the base keeps starts as the constructor leaves it, in a class, a record and a record class alike,
  where it was undefined

### Requirement: A value of the vocabulary sends nothing it works out

`EqJson` SHALL leave out a member of a vocabulary type that it works out from the others: one with no setter and nothing
of its own to keep, on a type that shows all it holds. The member that says which kind of a closed hierarchy a value is
SHALL stay. The twin SHALL answer what is left out from what crossed, under the same name and in the same shape as the
C#.

#### Scenario: A drawing in a component's state

- **WHEN** a page's state, or a Server Action, holds a `VectorDrawing` with a circle, a path and a gradient
- **THEN** each shape comes back on its own twin and equal to the one sent, `IsGradient` answers whether the paint is
  one, and the wire carries neither `isGradient` nor `isNone`
