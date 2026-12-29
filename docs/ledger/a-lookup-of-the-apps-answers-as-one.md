- **2026-12-29 · A class of the app's held as an `ILookup` answers in the browser**
  ([#3306](https://github.com/eQuantic/equantic-ui/issues/3306)): eqc took every `ILookup` as the array of groups `ToLookup`
  makes, so over a class of the app's `Count` was undefined and `Contains` and the indexer threw. The value is asked what it is
  when the member is read, as a list's face is since #586, and `Lookup<TKey, TElement>`, which only `ToLookup` makes, keeps the
  text it had. Found while the type test of a lookup was proved for #3163.
