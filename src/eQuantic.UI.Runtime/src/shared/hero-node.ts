/**
 * The node classes of hero and heroPicture, and the owner of their lowering: importing this module loads the lowering that registers under
 * the kind, so a page whose code never builds a Hero never loads it, and one that does has it registered before the
 * node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 */
import type { FlightPath } from './components/FlightPath';
import type { HeroPlaceholder } from './components/HeroPlaceholder';
import type { HeroShuttle } from './components/HeroShuttle';
import type { MotionSpec } from './primitive-values';
import { type EqConfig, VisualNode } from './vocabulary';
import './lowering/hero';

/**
 * Mirror of the C# `Hero` (#1561): a child that flies to the Hero of the same tag on the screen that takes this one's
 * place. The node draws its child alone, and what a flight does is `HeroFlights`, the transpiled C# both targets follow.
 */
export class Hero extends VisualNode {
  readonly nodeKind = 'hero';

  constructor(
    readonly tag: string,
    public child: VisualNode,
    readonly motion: MotionSpec | null = null,
    readonly path: FlightPath | null = null,
    readonly shuttle: ((shuttle: HeroShuttle) => VisualNode) | null = null,
    readonly placeholder: ((placeholder: HeroPlaceholder) => VisualNode) | null = null,
    config?: EqConfig,
  ) {
    super();
    // C# twin: ArgumentException.ThrowIfNullOrEmpty and ThrowIfNull.
    if (!tag)
      throw new TypeError('A Hero needs a tag: it is what it shares with the one it flies to.');
    if (!child) throw new TypeError('A Hero needs a child.');
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `HeroPicture` (#1561): what one of the two Heroes of a flight looked like, covering the room it is laid
 * out in. A flight makes it for the app's builders, and an app has none to make.
 */
export class HeroPicture extends VisualNode {
  readonly nodeKind = 'heroPicture';

  constructor(readonly drawing: object) {
    super();
  }
}
