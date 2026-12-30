# Design

## Every half into one module

`DividedTypeExtensions` answers the declarations of a type (`Halves`), and what is asked of the type as a whole: its members, its attributes,
its bases, whether it is `static` or `abstract`. The module is written from one of them, the one that holds the primary constructor's
parameters, or the first. The parser skips the others, so a type is one definition however many files hold it.

The passes that write or judge a type read it through that class. A test holds them to it: a read of `Members` or `BaseList` straight off
one declaration is listed with its reason or fails.

## Each node is bound by its own file

A semantic model answers for one file. The converter swaps to the model of a node's file where a node of another one is converted, as it
already did for an interface's default member written into the class that takes it.

## Where a diagnostic is told

A diagnostic carried a line and a column, and took the module's file. It carries its own file now.

## What was left

- *Merging the declarations into one syntax tree before the compile.* The merged tree has no model of the app's compilation and no line of
  the app's files, and two files' usings can mean two things by one name.
- *Keeping the warning and writing the halves C# would reach.* A type that lacks half its members fails in the browser alone.

## .NET's generators

The regex generator completes the app's own type in a file of its own, over a matcher no browser has. The attribute on the half the app wrote
says so, whether that file is there or not, so the member is left out by it. Any other generator's half is code like the rest.
