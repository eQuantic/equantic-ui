- **2026-12-22 · A value the browser refuses for .NET is answered by `ActualValue`**: a Bug under #2498
  ([#2676](https://github.com/eQuantic/equantic-ui/issues/2676)), left over from #1273, which fixed the negative count of
  a queue, a stack and a linked list. Twelve more places of the runtime wrote `Actual value was -1.` into the message by
  hand, so a page read the value in the text and null in the member: a sorted set's `CopyTo`, a `TrimExcess`, the range
  checks of `StringBuilder`, `string.Join`, `string.Split`, `string.Compare` and `Convert`, and the twins of
  `UploadPolicy`, `UploadedFile` and `BoxConstraints`. The value was JavaScript's text too, where .NET writes it in the
  current culture. The guards' `refusedValue` builds the exception from the value itself, every one of the twelve takes
  it, and a test refuses the words anywhere else in the runtime's source
  (`openspec/specs/transpiler-exceptions`).
