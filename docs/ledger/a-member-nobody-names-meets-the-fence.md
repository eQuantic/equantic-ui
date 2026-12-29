- **2026-12-29 · A `[ServerOnly]` member C# calls without naming it is refused where the code calls it**: a Bug under #3142
  ([#3278](https://github.com/eQuantic/equantic-ui/issues/3278)). No module holds a marked member, and the build refused the code
  that names one. `==` over two records runs `Equals`, an `await` runs `GetAwaiter`, a range runs `Slice`, and .NET's own code runs
  `GetEnumerator`, `CompareTo` and `IFormattable.ToString` on what it is handed: none of them is a name in the file, and the browser
  threw, or compared and ordered without the member. Each construct known before had a fence of its own, which is how these were
  missed. `UnnamedCalls` asks C#'s bound tree at every expression, whichever strategy writes it. One table, `MembersNobodyNames`,
  holds the cases twice: refused with the mark, and run without it in the browser's JavaScript and in .NET (`client-boundary`).
  A comparison is asked of the type compared, and the parts of a record in a pull request of their own (#3328).
