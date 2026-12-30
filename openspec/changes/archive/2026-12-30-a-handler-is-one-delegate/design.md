# Design

## Prior art

**Flutter** asks Dart, whose `==` finds two tear-offs of one method of one object equal, so `removeListener(_onChanged)` finds what
`addListener(_onChanged)` added, and two closures are never equal. It has no combined listener: a notifier keeps the list
(`ObserverList`, `observer_list.dart`).

**.NET** compares by target and method (`Delegate.EqualsCore`, `Delegate.CoreCLR.cs`): a closed delegate by its target's reference, then by
the method, and a combined one by its handlers, one by one, in order. `Combine` joins the two lists of handlers, `Remove` looks for the last
place where the whole list on the right stands (`invocationList.LastIndexOf(otherInvocations)`, `Delegate.cs`), and answers the source
itself where there is none. A struct is boxed where the delegate is made, so two delegates over one struct have two targets.

**Blazor** runs that .NET in the browser and compares an `EventCallback` by its receiver's reference and its delegate's `Equals`, and
**.NET MAUI** runs it on the device.

What is taken: .NET's rule whole, since it is .NET's code the browser runs.

## Identity, and not a comparison

`==`, `Equals`, a set, a dictionary's key, `IndexOf` and the reconciler all compare functions by identity, which JavaScript gives and
nothing can override. #959 settled it by making equal delegates ONE function, and this change keeps to that for the shapes it missed:
a comparison the compiler writes at `==` would answer there alone, and a `HashSet<Action>`, a memoized node and a `Dictionary` would each
need another. What it gives away stays `object.ReferenceEquals`, true here for two equal delegates and false in .NET.

- **Handlers combined.** Every handler has a number, a list of them has the number theirs make, and a table by that number holds each
  delegate of several handlers weakly. A list is told by its handlers, one by one, and its number only says where to look. The table
  could not hold them itself, even weak in their handlers: an event that gains and loses a thousand handlers makes a list at each step,
  and a map from one handler to the next kept 82 MB of them for as long as the handlers lived, where this keeps none. It costs the walk
  of a list at each `+` and `-`: a thousand handlers added one by one and taken away again are 13 ms, where they were 3.
- **A method no twin carries.** There is no function that stands for `List<T>.Clear`, only the code its call is written as, a new arrow
  wherever the group is. The method's own .NET signature tells it: its answer, its name, its type arguments and its parameters. Two
  overloads are two signatures, and `ICollection<int>.Contains` over a list is `List<int>.Contains`, which .NET looks up on the
  instance. Its types are the closed ones, since one object may be `IEquatable<int>` and `IEquatable<string>`, two methods. A static
  method's and an extension's hold their class. A member of `object`'s holds the type the receiver is known by, because the browser writes
  its code by that type: `ToString` over a list known as `object` is written otherwise than over a `List<int>`, and one delegate for both
  would write the text of whichever was made first.
  A record's own `Deconstruct` holds the record it is declared in: it is not virtual, so a base's and a derived one's are two methods
  over one object.
- **A static method** has no receiver, and no static of a twin reads `this` but a generic class's, whose `this` is its closed type (#1855).
  So the group is the class's function, as the bare name wrote it, and nothing is bound.
- **A value** is boxed each time, so each delegate over one is made anew. Generic code knows a receiver by its type parameter, which may
  stand for a struct, so there the runtime asks the struct's twin, which carries its zero (`$zero`).

## What is not reached

- In generic code, `Enumerable.Empty<T>` names a type argument the browser does not carry. A name for it would make `Empty<int>` and
  `Empty<string>` one delegate, so its group stays a delegate of its own each time. An instance's method over a `List<T>` is reached: the
  list says its own type. An interface's method that names the type parameter, `IEquatable<T>.Equals`, is not, for the same reason.
- A struct generic code was handed as an interface (`Closes<IDisposable>(gate)`) is one box, whose delegates .NET finds equal. The browser
  cannot tell it from the struct itself, and makes each delegate anew.
- A text is compared by what it says, as everywhere in the browser, so two equal texts made apart have one delegate where .NET may have two.
- A local function, and a lambda that captures nothing, are written where they stand, one function each time their method runs. C#
  compiles the first to a method of its class, so .NET finds its delegates equal from one run to the next. That is another writer than a
  method group's and has its own issue (#3361).
- Two delegate TYPES over one method, `Func<int, int>` and an app's own, are one function, where .NET's `Equals` says they differ. C#
  refuses `==` between them, so only `Equals(object)` sees it.
