- **2026-12-27 · A component holds the service it is passed**: two Bugs under #2901
  ([#2868](https://github.com/eQuantic/equantic-ui/issues/2868) and
  [#3041](https://github.com/eQuantic/equantic-ui/issues/3041)). The twin of a component that takes a service asked the
  browser's container for it whatever its caller wrote, so `new Row(new Five(), "a")` drew with `Five` on the server and
  with the registered one, or none, in the browser, and `new Row(null, "a")` drew there with a service the server left
  out. The twin takes the service in its C# place now, as an `HtmlElement`'s has since #1837, and asks the container only
  where it is handed `undefined`: the router's page and the generated factory's component. A construction passes what C#
  passes, the `null` of a service left out included, and so does the call of a base, written or not. A layout whose widest
  constructor takes a service says how the browser hands it the page. #2868 asked for a
  refusal at the construction site; it was built first and dropped, because it had to trace where every value came from
  to say no to code .NET runs (`app-services`).
