/**
 * The node class of scalable, and the owner of its lowering, as every node of a module of its own is
 * (`raw-gesture-detector-node.ts` says why).
 */
import { GestureRecognizerFactoryWithHandlers } from './components/GestureRecognizerFactoryWithHandlers';
import { ScaleGestureRecognizer } from './components/ScaleGestureRecognizer';
import type { ScaleReading } from './components/ScaleReading';
import type { ZoomActions } from './components/ZoomActions';
import { RawGestureDetector } from './raw-gesture-detector-node';
import { type EqConfig, type VisualChild, VisualNode } from './vocabulary';
import './lowering/scalable';

/**
 * Mirror of the C# `Scalable` (#1663): two or more fingers carry, scale and turn any child, on a screen or on a trackpad,
 * and the app draws its content where each reading puts it. It is a detector of a `ScaleGestureRecognizer` with a stop of
 * the keyboard's around it.
 */
export class Scalable extends VisualNode {
  readonly nodeKind = 'scalable';
  /** The gesture's own detector around the app's child. */
  child: RawGestureDetector;

  constructor(
    child: VisualChild,
    readonly onUpdate: ((scaleReading: ScaleReading) => void) | null = null,
    readonly onStart: ((scaleReading: ScaleReading) => void) | null = null,
    readonly onEnd: ((scaleReading: ScaleReading) => void) | null = null,
    readonly label: string = '',
    readonly actions: ZoomActions | null = null,
    config?: EqConfig,
  ) {
    super();
    const scale = new GestureRecognizerFactoryWithHandlers<ScaleGestureRecognizer>(
      () => new ScaleGestureRecognizer(),
      (recognizer) => {
        recognizer.onStart = onStart;
        recognizer.onUpdate = onUpdate;
        recognizer.onEnd = onEnd;
      },
    );
    this.child = new RawGestureDetector(child, [scale], { behavior: 'translucent' });
    if (config) Object.assign(this, config);
  }
}
