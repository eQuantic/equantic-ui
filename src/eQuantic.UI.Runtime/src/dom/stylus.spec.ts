/**
 * What the browser says of a pen, as C# hears it (#1669): the cases of `StylusReadingTests`, over the transpiled rule.
 */
import { describe, expect, it } from 'vitest';
import { NO_STYLUS, stylusOf } from './stylus';

const degree = Math.PI / 180;

describe('what a pen reads of itself in the browser', () => {
  for (const [across, down, tilt, azimuth] of [
    [0, 0, 0, 0],
    [30, 0, 30, 0],
    [0, 45, 45, 90],
    [-20, 0, 20, 180],
    [0, -60, 60, 270],
    [30, 30, 39.2315, 45],
    [30, -30, 39.2315, 315],
    [90, 0, 90, 0],
    [-90, 0, 90, 180],
    [0, 90, 90, 90],
  ]) {
    it(`leaning ${across} across and ${down} down is ${tilt} degrees toward ${azimuth}`, () => {
      const reading = stylusOf({ pointerType: 'pen', pressure: 0.3, tiltX: across, tiltY: down, twist: 270 });

      expect(reading.pressure).toBe(Math.fround(0.3));
      expect(reading.tilt).toBeCloseTo(tilt * degree, 4);
      expect(reading.azimuth).toBeCloseTo(azimuth * degree, 4);
      expect(reading.twist).toBeCloseTo(270 * degree, 4);
      for (const value of [reading.tilt, reading.azimuth, reading.twist]) expect(value).toBe(Math.fround(value as number));
    });
  }

  it("reads nothing of a mouse and a finger, whose pressure the browser makes up", () => {
    for (const pointerType of ['mouse', 'touch']) {
      const reading = stylusOf({ pointerType, pressure: 0.5, tiltX: 0, tiltY: 0, twist: 0 });
      expect(reading).toBe(NO_STYLUS);
      expect([reading.pressure, reading.tilt, reading.azimuth, reading.twist]).toEqual([null, null, null, null]);
    }
  });
});
