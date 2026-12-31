/**
 * GENERATED — do not edit. Every value comes from the C# design-system single source
 * (eQuantic.UI.Primitives). Regenerate: EQ_UPDATE_DESIGN_TS=1 dotnet test eQuantic.UI.Web.Tests
 * (DesignSystemTsGeneratorTests pins this file byte-for-byte against the generator).
 */

import type { CurveValue } from './nodes';
import { MotionSpec } from './primitive-values';

export const Curve = {
  standard: { x1: 0.20000000298023224, y1: 0, x2: 0, y2: 1 },
  decelerate: { x1: 0, y1: 0, x2: 0, y2: 1 },
  accelerate: { x1: 0.30000001192092896, y1: 0, x2: 1, y2: 1 },
  linear: { x1: 0, y1: 0, x2: 1, y2: 1 },
} as const;
export type Curve = CurveValue;

export const Motion = {
  fastMs: 100,
  baseMs: 200,
  slowMs: 300,
  reducedCrossfadeMs: 120,
  press: new MotionSpec(100, Curve.standard),
  state: new MotionSpec(200, Curve.standard),
  enter: new MotionSpec(300, Curve.decelerate),
  exit: new MotionSpec(200, Curve.accelerate),
  flight: new MotionSpec(300, Curve.standard),
  exitFor: (enterMs: number): number => (Math.imul(enterMs, 2) / 3) | 0,
} as const;
