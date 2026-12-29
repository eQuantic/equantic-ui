- **2026-12-24 · A null handed to a params parameter is null**: a Bug under #2736
  ([#2852](https://github.com/eQuantic/equantic-ui/issues/2852)). A page that called `ThemeValues.Of(null)` threw
  JavaScript's `TypeError` before the method ran: the SDK's own `params` parameters were still rest parameters in the
  twins written by hand, and JavaScript refuses to spread null. An app's own had been the array it is in C# since
  #1159 and #1192. The SDK's are too now, in `ThemeValues`, `TypeScaling`, `TypeStyle`, `FontFamily`, `FileFilter`,
  the class builder, `Brush` and `ThemeBrush`, and in the call to `SortWords.Fill`, whose twin took the array already, so an array handed whole
  is the page's own and no longer a copy, and a call that lists nothing hands an empty one. A list class of the app's own is
  walked where the SDK's take a list, and a font family over one equals the family over an array of the same files.
  A component's was handed nothing there, so `new Tags()` read the length of undefined, and so was a base's, where the type over it says
  nothing, one whose constructor is private to the types nested in it included. An `HtmlElement` still hands its base
  nothing ([#2875](https://github.com/eQuantic/equantic-ui/issues/2875)). .NET's own had the same hole in two methods:
  `string.Concat` and `string.Format` refuse a null array by the parameter's name now, as `string.Join` did, and
  `string.Concat` of one value follows the overload C# binds, where a null, a number and a bool each failed or read in
  JavaScript's words. The class builder's twin has the nine methods it lacked, which threw where a page called one,
  and a prefix goes to each class of a string that holds several. `AParamsParameterOfATwinIsAnArrayTests` reads the
  classes and the exported functions of the modules that hold twins and fails on one that takes a rest parameter. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-bcl`).
