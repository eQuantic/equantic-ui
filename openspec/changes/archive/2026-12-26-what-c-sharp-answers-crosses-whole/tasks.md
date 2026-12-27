# Tasks

## 1. Partial methods (#2969)

- [x] 1.1 No emitter writes the defining half of a partial method or constructor, whichever half stands first.
- [x] 1.2 A call of a partial method nobody implements is dropped with its arguments.
- [x] 1.3 Conformance rows for a component, an `HtmlElement`, a class, a static class, a record and a struct.

## 2. Sum (#2959)

- [x] 2.1 A selector that declares a variable is a function of its own, for each numeric type.
- [x] 2.2 Conformance rows for the issue's table.

## 3. What writes a struct (#2963)

- [x] 3.1 A value a pattern reaches is one copy of the operation's where a pattern of it runs a member that writes the type.
- [x] 3.2 A local or a parameter a test names is given its copy and written.
- [x] 3.3 A value handed to a body generic over its type and constrained to an interface is a copy, a nullable one and an
      extension block's receiver among them.
- [x] 3.4 `this`, a primary constructor's parameter, an extension block's receiver and a value matched as an interface follow
      what the C# compiler does with each, measured in Debug and in Release.
- [x] 3.5 Conformance rows, in TypeScript and in plain JavaScript.

## 4. A variable by its name (#2962)

- [x] 4.1 A member written, a whole value given, a compound, a step, a deconstruction, an out, a ref and a guarded write ask
      whether the place is `this`, a local function the member only calls among them.
- [x] 4.2 Conformance rows for a static, a field, an element and a value one of them holds.
- [x] 4.3 What an assignment by the name answers is copied before a conversion of the type's own, and what code outside the
      member reads of the variable and keeps is a copy, in an initializer, a pattern, an operand and a generic body's answer
      too, and of no variable a member does not name.

## 5. Proof

- [x] 5.1 Each wrong version of the rules fails a row.
- [x] 5.2 The committed twins and baselines are written again and read.
