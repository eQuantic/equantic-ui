# Design

## Prior art

- **Flutter**: Dart reifies type arguments, so a generic function reads its own `T`, and `dart2js` passes the types a function
  needs as hidden arguments after its own, only to those whose body needs them, found by a fixed point over the calls.
  Dart has no zero of a type: a `late T` or a `T?` says so. The idea taken is the first: a hidden argument, and only where it is
  asked for. Ours go in front, where a `params` array and an argument left out cannot move them.
- **Blazor**: .NET itself runs in the browser, and shares code between reference types alone. A value type's instantiation
  is compiled apart, which knows the zero. One twin for each closed type would be that, and would write a page a module for
  each argument.
- **.NET MAUI**: .NET runs, so there is nothing to solve.

## Decisions

1. **The caller hands a function that makes the zero, not the zero.** A struct's zero is an object, and each slot of an array
   has its own.
2. **Only what asks takes it.** Who asks is read from the bound tree and carried over the calls to a fixed point, so a page's
   generic helper that asks for nothing is written as it was, and no twin of the SDK changes.
3. **A method that may run in another's place takes every zero it could ask for.** A call names one method and another runs, so
   all of them agree on what they take without knowing each other's bodies.
4. **An instance answers for itself.** A constructor runs its initializers before anything could be written on the instance,
   so the zeros are on the prototype: a class for each closed type, made once, whose instances go on being the twin's.
5. **Refuse what nothing can tell.** A null in silence is the defect, so whoever writes a zero says where it is asked, a
   statement as an expression, and one that did not, or that the analysis did not foresee, is an error of the build.
   EQ2024 is raised where the value is named, so generic code closed over classes alone builds as before.

## Alternatives

- **Every generic function takes its type arguments.** Simpler to write, and it changes the signature of each generic function
  of the SDK that an app calls through an assembly that says nothing of it.
- **The zero on the instance, written after `new`.** The constructor and the initializers have run by then.
- **Refuse every zero of a type parameter that may be a value's.** Honest, and it refuses the ordinary `FirstOr<T>`.
