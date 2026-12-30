/**
 * A value that stands while something runs, and is put back once that has run or thrown: the lowering in flight, or the
 * slot what is being lowered stands in. What runs may write `value` too, for what runs after it in there.
 */
export class Scoped<T> {
  constructor(public value: T) {}

  /** Runs `run` with `value` standing. */
  during<R>(value: T, run: () => R): R {
    const outer = this.value;
    this.value = value;
    try {
      return run();
    } finally {
      this.value = outer;
    }
  }
}
