- **2026-12-24 · A component's initializers read its parameters, in the order they are written**: a Bug under #2736
  ([#2772](https://github.com/eQuantic/equantic-ui/issues/2772)). `private string _name = person.Name;` in a component
  with a primary constructor drew right on the server and threw in the browser, or read `undefined` where it took the
  parameter itself: the twin wrote each field's initializer on the class, which JavaScript runs before the constructor's
  line that stores the parameter. A component's constructor starts its members itself now, in C#'s order, wherever the
  order can be told: a parameter is read, a field and a property both run code, or the component derives from one of the
  app's own, whose constructor ran first. Everywhere else the class starts them, as before. A parameter is held on the
  instance only where a member reads it, as a plain class's is, so EQ1007 lets go of a component's parameter that only
  an initializer reads beside a member of its name, and `long Count = count` and `Href = href?.Trim()` answer as .NET's.
  A property a derived type can override keeps a store at each level of the chain, `$title` and `$title$Home`, in a
  component as in a class and a record, so what a base's constructor writes to it stands and `base.Title` answers the
  base's.
  A base's constructor that reaches a member a derived type supplies reads the value that type starts it with, as in
  .NET: the derived constructor hands its values over (`$eq.starts`) and the base's takes them before its body runs. A
  parameter a type captures beside a member it inherits of the same name has a slot of its own, `title$Home`. A
  component's constructor that chains with `: this(…)` runs the one it reaches, where the twin guessed what that one did,
  and a record that overrides a stored property equals, once hydrated, the one the browser builds.
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-classes`, `openspec/specs/transpiler-names`).
