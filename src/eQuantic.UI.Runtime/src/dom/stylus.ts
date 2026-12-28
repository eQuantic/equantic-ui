/**
 * What a DOM pointer event says of the pen (#1669), as the C# `StylusReading` the listeners and the recognizers hear.
 *
 * - The lean comes from `tiltX` and `tiltY`, which every browser gives, by the rule Photon's shells use
 *   (`StylusReading.FromAxes`, transpiled).
 * - The browser makes up a half pressure for a mouse's press, so only a pen is read.
 * - It answers 0 for a tilt and a twist the device has none of, and that is what is read: nothing tells the two apart.
 */
import { StylusReading } from '../shared/components/StylusReading';

/** What of an event is read: a test's mouse event typed as a pointer's lacks the rest. */
type PenEvent = Pick<PointerEvent, 'pointerType'> & Partial<Pick<PointerEvent, 'pressure' | 'tiltX' | 'tiltY' | 'twist'>>;

/** A pointer with nothing to say of a pen: a mouse, a finger, a cancel, a scroll. */
export const NO_STYLUS = new StylusReading();

export function stylusOf(event: PenEvent): StylusReading {
  if (event.pointerType !== 'pen') return NO_STYLUS;
  return StylusReading.fromAxes(Math.fround(event.pressure ?? 0), event.tiltX ?? 0, event.tiltY ?? 0, event.twist ?? 0);
}
