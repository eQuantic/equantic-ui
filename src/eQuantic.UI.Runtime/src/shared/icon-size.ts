/**
 * Refuses what is no size (#2571): zero, a negative number, NaN and infinity. The one rule of an icon, a spinner and a
 * box's icon size, in the words the C# side refuses it with (`IconSize.Require`).
 */
export function requireIconSize(size: number): void {
  if (!Number.isFinite(size) || size <= 0) {
    throw new RangeError(`An icon's size is a finite number of dp above zero; got ${size}.`);
  }
}
