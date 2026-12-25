import { afterEach, describe, expect, it, vi } from 'vitest';
import { MotionReading, MotionVector } from '../primitive-values';
import { WebMotionSensor } from './motion-sensor';

/** The browser realization of IMotionSensor — frames, units, and the honest availability guess. */
describe('WebMotionSensor', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('is unavailable where there is no touch — a desktop browser has the event and no sensor', () => {
    vi.stubGlobal('navigator', { maxTouchPoints: 0 });
    expect(new WebMotionSensor().isAvailable).toBe(false);
  });

  it('normalizes units to the C# contract: g for acceleration, radians for rotation', () => {
    const sensor = new WebMotionSensor();
    const seen: unknown[] = [];
    sensor.subscribe((reading) => seen.push(reading));

    // One g straight down, turning 180°/s about z — in the browser's own units.
    const event = new Event('devicemotion') as DeviceMotionEvent & Record<string, unknown>;
    Object.assign(event, {
      acceleration: { x: 0, y: 0, z: 0 },
      accelerationIncludingGravity: { x: 0, y: 0, z: -9.80665 },
      rotationRate: { alpha: 180, beta: 0, gamma: 0 },
    });
    window.dispatchEvent(event);

    expect(seen).toEqual([
      new MotionReading(new MotionVector(0, 0, 0), new MotionVector(0, 0, -1), new MotionVector(0, 0, Math.fround(Math.PI))),
    ]);
  });

  it("hands over the record's twin, whose axes are singles, as C#'s floats are", () => {
    const seen: MotionReading[] = [];
    const subscription = new WebMotionSensor().subscribe((reading) => seen.push(reading));
    const event = new Event('devicemotion') as DeviceMotionEvent & Record<string, unknown>;
    Object.assign(event, {
      acceleration: { x: 0.980665, y: null, z: 0 },
      accelerationIncludingGravity: { x: 0.980665, y: 9.80665, z: 0 },
      rotationRate: { alpha: 0, beta: 90, gamma: 0 },
    });
    window.dispatchEvent(event);
    subscription.dispose();

    expect(seen[0].acceleration.x).toBe(Math.fround(0.980665 / 9.80665));
    expect(`${seen[0]}`).toBe(
      'MotionReading { Acceleration = MotionVector { X = 0.1, Y = 0, Z = 0 }, Gravity = MotionVector { X = 0, Y = 1, Z = 0 }, '
        + 'RotationRate = MotionVector { X = 1.5707964, Y = 0, Z = 0 } }',
    );
  });

  it('the last dispose stops the hardware-side listener', () => {
    const sensor = new WebMotionSensor();
    const seen: unknown[] = [];
    const subscription = sensor.subscribe((reading) => seen.push(reading));
    subscription.dispose();
    subscription.dispose();

    window.dispatchEvent(new Event('devicemotion'));
    expect(seen).toEqual([]);
  });
});
