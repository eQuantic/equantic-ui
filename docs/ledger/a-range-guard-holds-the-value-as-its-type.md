- **2026-12-27 · A range guard holds the value it refuses as the object .NET boxes**: `ThrowIfNegative(-0.1f)` told its
  `ActualValue` as `-0.10000000149011612`, and a type test for `float` over it answered false, because .NET boxes the value
  inside the guard and no conversion of the C# told eqc to ([#3051](https://github.com/eQuantic/equantic-ui/issues/3051)). eqc
  hands each of the nine guards what a value of the type is as an `object`, where that is another value, by the boxing every
  conversion to `object` goes through, so an enum's member has its name and a list is compared by reference there too
  (`openspec/specs/transpiler-exceptions`).
