/**
 * What two fingers did, written once (#1663): every case of `scale-gesture.fixture.json` runs here against the transpiled
 * `ScaleGestureRecognizer`, and in ScaleGestureFixtureTests against the C# one Photon runs.
 */
import { describe, expect, it } from 'vitest';
import type { GestureArenaEntry } from './components/GestureArenaEntry';
import { GestureRecognizerFactoryWithHandlers } from './components/GestureRecognizerFactoryWithHandlers';
import { GestureRouter } from './components/GestureRouter';
import { PanZoomReading } from './components/PanZoomReading';
import { ScaleGestureRecognizer } from './components/ScaleGestureRecognizer';
import { ScaleReading } from './components/ScaleReading';
import type { PointerKindValue, PointerPhaseValue } from './enums.generated';
import fixture from './scale-gesture.fixture.json';
import { Point, PointerEvent, Rect, Size, Transform2D } from './value-types';
import { StylusReading } from './components/StylusReading';

type Pair = [number, number];

interface Step {
  heard: string[];
  finger?: number;
  kind?: PointerKindValue;
  pan?: Pair;
  scale?: number;
  turn?: number;
  box?: Pair;
  take?: string;
  zoom?: number;
}

const PHASES = {
  down: 'down', move: 'move', up: 'up', cancel: 'cancel',
  padStart: 'panZoomStart', pad: 'panZoomUpdate', padEnd: 'panZoomEnd',
} as const satisfies Record<string, PointerPhaseValue>;

/** To three decimals, and no zero with a sign, as the C# runner writes it. */
const round = (value: number): string => String((Math.sign(value) * Math.round(Math.abs(value) * 1000)) / 1000 + 0);

class Run {
  readonly heard: string[] = [];
  private readonly router = new GestureRouter();
  private readonly scale: ScaleGestureRecognizer;
  private readonly entries = new Map<string, GestureArenaEntry>();

  constructor(private readonly rivals: readonly string[]) {
    const factory = new GestureRecognizerFactoryWithHandlers<ScaleGestureRecognizer>(
      () => new ScaleGestureRecognizer(),
      (scale) => {
        scale.onStart = (reading) => this.say('start', reading);
        scale.onUpdate = (reading) => this.say('update', reading);
        scale.onEnd = (reading) => this.say('end', reading);
      },
    );
    this.scale = [...this.router.recognizers('box', [factory])][0] as ScaleGestureRecognizer;
  }

  step(step: Step): void {
    const pointer = step.finger ?? GestureRouter.trackpad;
    if (step.take !== undefined) return this.entries.get(`${step.take} ${pointer}`)!.resolve('accepted');
    if (step.zoom !== undefined) return this.scale.zoom(step.zoom, new Size(...step.box!));
    const name = (Object.keys(PHASES) as (keyof typeof PHASES)[]).find((key) => key in step)!;
    const at = (step as unknown as Record<string, Pair>)[name];
    const kind = name.startsWith('pad') ? 'trackpad' : step.kind ?? 'touch';
    const did = step.pan
      ? new PanZoomReading(new Point(...step.pan), new Point(0, 0), Math.fround(step.scale!), Math.fround(step.turn!))
      : PanZoomReading.none;
    const event = new PointerEvent(
      PHASES[name], new Point(...at), new Point(0, 0), kind, 1, 0, pointer, new Point(0, 0), 0, new StylusReading(), did,
    );
    if (name === 'down' || name === 'padStart') this.join(event, pointer);
    else this.router.route(event);
  }

  private join(event: PointerEvent, pointer: number): void {
    const rivals = this.rivals.map((name) => ({
      acceptGesture: (id: number) => void this.heard.push(`${name}.accept ${id}`),
      rejectGesture: (id: number) => void this.heard.push(`${name}.reject ${id}`),
    }));
    const entries = [...this.router.down(event, [this.scale, ...rivals])];
    this.rivals.forEach((name, i) => {
      const entry = entries[i + 1];
      if (entry) this.entries.set(`${name} ${pointer}`, entry);
    });
  }

  private say(what: string, { focal, pan, scale, rotation }: ScaleReading): void {
    this.heard.push(
      `${what} at ${round(focal.x)},${round(focal.y)} moved ${round(pan.x)},${round(pan.y)} scale ${round(scale)} turn ${round(rotation)}`,
    );
  }
}

describe('two fingers, as Photon hears them', () => {
  for (const { name, steps, ...rest } of fixture.cases as { name: string; rivals?: string[]; steps: Step[] }[]) {
    it(name, () => {
      const run = new Run(rest.rivals ?? []);
      steps.forEach((step, index) => {
        run.heard.length = 0;
        run.step(step);
        expect(run.heard, `step ${index}`).toEqual(step.heard);
      });
    });
  }
});

describe('a box under the fingers, as Photon carries it', () => {
  type Box = [number, number, number, number];
  type Parts = [number, number, number, number, number, number, number];
  interface Carried {
    name: string; focal: Pair; pan: Pair; scale: number; turn: number; before: Parts; box: Box; after: Parts;
  }

  for (const { name, focal, pan, scale, turn, before, box, after } of fixture.carried as unknown as Carried[]) {
    it(name, () => {
      const reading = new ScaleReading(new Point(...focal), new Point(...pan), Math.fround(scale), Math.fround(turn));

      const now = reading.applyTo(new Transform2D(...before), new Rect(...box));

      const carried = [now.translateX, now.translateY, now.rotationDegrees, now.scaleX, now.scaleY,
        now.translateFractionX, now.translateFractionY];
      carried.forEach((value, index) => expect(value, `part ${index}`).toBeCloseTo(after[index], 3));
    });
  }
});
