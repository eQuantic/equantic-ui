# Design

## Prior art

- **Flutter.** Dart's constructors are named (`EdgeInsets.all`), and its JavaScript compilers write each as a function of its own the call names. The
  call says which one runs, and no count or type of the arguments decides. This follows it: the call hands a name.
- **Blazor and .NET MAUI** run the .NET runtime in the browser or on the device, so a `new` runs the constructor its IL names. There is nothing to copy.
- To verify before the pull request: what Bridge.NET/H5 write for an overloaded constructor (`$ctor1`), read in their source.

## Decisions

- **The name is a symbol of the constructor's signature, `Symbol.for('Card(string)')`, handed before the arguments.** A plain class picks by how many
  arguments arrive and what they are (`TwinConstructor`). A component's twin takes a configuration object after its arguments, so the count says nothing.
  A symbol is no value C# holds, so no argument is taken for one, and `Symbol.for` answers the same one in every module and every project.
- **One constructor needs no name: the widest an app may call.** The browser's router builds a page with it and the generated factory mirrors it, so
  neither changes, and a component with one constructor is written byte for byte as before.
- **The twin has a branch for each constructor**, with everything it runs in it, since C# runs the members' initializers in each one that does not chain.
  The alternative, one start shared by all, cannot say that a chained constructor starts nothing itself.
- **The slot of a captured parameter always names its type.** Naming it only where a base declares the name (#2772) cannot see a type derived from it in
  another project. One rule in `TwinName.HeldSlot` is linked into eqc and the server, and asks nothing of the bases.
- **Two types of one twin name never share a slot**: EQ1005 refuses them in one app, and a nested type's twin name holds its owner's.
- **An element keeps its parameter's name.** Its twin starts no field (#1541), and a member an initializer gives the parameter to is read as what that
  name holds. So `class Panel(string title) : Framed(title + "?")` still writes its own title over its base's. That goes with #1541.

## Risks

- `#3046` rewrites the emitter's imports later, so the constructor's code lives in files of its own (`ComponentConstructors.cs`).
- A twin written by hand in the runtime takes no name. None of them has a second constructor an app calls: to be proved by reflection.
