/**
 * The node class of cameraPreview, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import { CornerRadii } from './value-types';
import { VisualNode, type VisualNodeConfig } from './vocabulary';
import './lowering/camera-preview';

/**
 * Mirror of the C# `CameraPreview` node: the LIVE surface. The session is whatever ICamera's
 * realization handed back — here that carries the id the lowered <video> finds its stream by.
 */
export class CameraPreview extends VisualNode {
  readonly nodeKind = 'cameraPreview';
  session: { id: string } | null;
  width: number;
  height: number;
  cornerRadius: CornerRadii = new CornerRadii();
  label = '';

  constructor(
    session: { id: string } | null,
    width: number,
    height: number,
    config?: VisualNodeConfig & { cornerRadius?: CornerRadii; label?: string },
  ) {
    super();
    this.session = session;
    this.width = width;
    this.height = height;
    if (config) Object.assign(this, config);
    // The factory hands over what it was given, and C#'s default of a struct is a value.
    this.cornerRadius ??= new CornerRadii();
  }
}
