/**
 * The node class of webFrame, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import { CornerRadii, FrameMessage, FramePost, SizeValue, WebContent } from './value-types';
import { VisualNode, type VisualNodeConfig } from './vocabulary';
import './lowering/web-frame';

/**
 * Mirror of the C# `WebFrame` node: an embedded, isolated web document. `sandbox` carries the
 * [Flags] NUMBER (1 scripts · 2 same-origin · 4 forms · 8 popups · 16 payment · 32 camera ·
 * 64 microphone · 128 location · 256 fullscreen · 512 copy to clipboard · 1024 passkeys) exactly as
 * the C# enum crosses;
 * scripts-only until told otherwise, filling the parent unless given explicit dp. `onMessage` and
 * `post` are its channel to the framed document (frame-channels.ts).
 */
export class WebFrame extends VisualNode {
  readonly nodeKind = 'webFrame';
  content: WebContent;
  title: string;
  sandbox: number;
  width: SizeValue;
  height: SizeValue;
  cornerRadius: CornerRadii;
  /** What the framed document posts, from the frame's own origin only (C# `WebFrame.OnMessage`, #2078). */
  onMessage: ((message: FrameMessage) => void) | null;
  /** A message for the framed document, posted once per version (C# `WebFrame.Post`, #2078). */
  post: FramePost | null;

  // Every knob is a constructor parameter, in the C# order, as the factory mirrors it (#2148).
  constructor(
    content: WebContent,
    title: string,
    sandbox = 1,
    // The factory hands over what it was given, and C#'s default of a struct is a value.
    cornerRadius: CornerRadii = new CornerRadii(),
    onMessage: ((message: FrameMessage) => void) | null = null,
    post: FramePost | null = null,
    width: SizeValue | number | null = null,
    height: SizeValue | number | null = null,
    config?: VisualNodeConfig,
  ) {
    super();
    this.content = WebContent.from(content);
    this.title = title;
    this.sandbox = sandbox;
    this.cornerRadius = cornerRadius;
    this.onMessage = onMessage;
    this.post = post;
    this.width = width == null ? SizeValue.fill : SizeValue.from(width);
    this.height = height == null ? SizeValue.fill : SizeValue.from(height);
    if (config) Object.assign(this, config);
  }
}
