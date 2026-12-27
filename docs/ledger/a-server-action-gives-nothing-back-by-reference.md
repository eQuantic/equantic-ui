- **2026-12-27 · A Server Action gives nothing back by reference**: a Bug under #2901
  ([#3027](https://github.com/eQuantic/equantic-ui/issues/3027)). An action with a `ref` or an `out` parameter built with
  no word, and the server refused every call of it: an answer carries the action's result alone, so what the action left
  in the parameter had no way back to the page. The build refuses it now with EQ2022, at the parameter, and says to answer
  a value that holds both. A result by reference (`ref int`) is refused with it, and a component declared inside another
  is charged with its own actions alone. An `in` and a `ref readonly` one are only read, so they go as their value. Found while the
  request's cancellation token was made the server's to hand (#3013) (`server-actions`).
