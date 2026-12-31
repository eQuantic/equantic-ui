- **2026-12-30 · A text is proved by what makes it** ([#2894](https://github.com/eQuantic/equantic-ui/issues/2894)): `N += "a"` over a
  `string N = null!` wrote `nulla`, and so did an array's element handed on by a property, a lambda's parameter and a state a method replaced after
  the code asked it. .NET adds nothing for a null. The build guarded the places where C#'s flow analysis was known to be wrong, a list each review
  made longer, since C# warns of none of them. It asks the other question now: a `string` is added as it is where what makes it proves a text (a
  constant, a concatenation, .NET's own answer, a method whose every `return` is one), and is read as itself or as nothing everywhere else. An
  object is asked the same, since a `new Shape[1]` hands on a null too.
