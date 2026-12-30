- **2026-12-30 · A handler an app takes away stops being called, whichever way it is named**: .NET finds two delegates equal by
  their target and their method, the browser compares functions by identity, and #959 made one function for a target and a method.
  Five shapes of ordinary C# were written past that rule. A delegate of two handlers taken away from three took none
  ([#2984](https://github.com/eQuantic/equantic-ui/issues/2984)), and two combined of the same handlers were unequal
  ([#3323](https://github.com/eQuantic/equantic-ui/issues/3323)): a list of handlers has one function now, kept in a table reached
  through every one of them, which holds nothing they do not. A handler made of one of .NET's own methods was another function each
  time ([#3329](https://github.com/eQuantic/equantic-ui/issues/3329)), since no twin carries `list.Clear`: its .NET signature tells
  it. A static method by its class's name was not the one by its bare name
  ([#2920](https://github.com/eQuantic/equantic-ui/issues/2920)). A handler in an object initializer was bound a second time, so its
  node looked changed at every build, and threw where a call answered null
  ([#3327](https://github.com/eQuantic/equantic-ui/issues/3327)).
