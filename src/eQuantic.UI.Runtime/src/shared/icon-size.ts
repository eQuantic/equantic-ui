import { refusedSingle } from '../utils/guards';

/**
 * Refuses what is no size (#2571): zero, a negative number, NaN and infinity. The one rule of an icon, a spinner and a
 * box's icon size, with the exception the C# side refuses it with (`IconSize.Require`).
 */
export function requireIconSize(size: number, paramName: string): void {
  if (!Number.isFinite(size) || size <= 0) {
    throw refusedSingle(paramName, size, "An icon's size is a finite number of dp above zero.");
  }
}
