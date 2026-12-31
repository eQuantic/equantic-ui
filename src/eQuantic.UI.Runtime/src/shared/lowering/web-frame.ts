/**
 * The lowering of a web frame (C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerWebFrame`).
 */

import type { HtmlNode } from '../../core/types';
import type { WebFrameNode } from '../nodes';
import { declareFrameChannel, releaseFrameChannel } from '../frame-channels';
import { positionOf } from '../node-states';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { atomicAttrs, givesBackAll, radiusValue, rigid, sizeValue } from './styles';

/** What a WebSandbox flag loosens of the frame's isolation: its `sandbox` token, in declaration order. */
/** WebSandbox.SameOrigin: the flag a frame that talks needs, so its document keeps its origin. */
const SAME_ORIGIN = 2;

const SANDBOX_TOKENS: ReadonlyArray<readonly [number, string]> = [
  [1, 'allow-scripts'],
  [SAME_ORIGIN, 'allow-same-origin'],
  [4, 'allow-forms'],
  [8, 'allow-popups'],
];

/**
 * What a WebSandbox flag hands the document of its page's: the features `allow` delegates to it
 * (Permissions Policy), in declaration order. A passkey is two features, signing in and creating one.
 */
const DELEGATED_FEATURES: ReadonlyArray<readonly [number, string]> = [
  [16, 'payment'],
  [32, 'camera'],
  [64, 'microphone'],
  [128, 'geolocation'],
  [256, 'fullscreen'],
  [512, 'clipboard-write'],
  [1024, 'publickey-credentials-get'],
  [1024, 'publickey-credentials-create'],
];

/**
 * A sandboxed iframe (C# twin: WebRealizer.LowerWebFrame). `sandbox` is ALWAYS emitted — empty
 * means fully locked — with one `allow-` token per flag that loosens the isolation, and a flag that
 * hands the document something of the page's writes its feature into `allow`, which is absent when
 * there is none (#1228). Both halves are pinned against web-frame-attributes.fixture.json, which the
 * C# realizer writes. The border is the frame's own 1990s default, so it goes.
 *
 * The content is ONE attribute and no precedence: WebContent is an address or a document and never
 * both. This doc used to say "inline document wins over source", which is what the node's two
 * nullable strings needed and what the type now makes unrepresentable.
 */
export function lowerWebFrame(
  node: WebFrameNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
): HtmlNode {
  // A frame that talks to a document without an origin of its own is refused, naming the fix, in the
  // words the server's half uses (C# twin, pinned by web-frame-channel.fixture.json, #2078): no
  // message could be traced to it or addressed to it, and the channel would be silent.
  if (node.onMessage || node.post) {
    if (node.content?.isInline) {
      throw new Error(
        `The WebFrame "${node.title ?? ''}" talks (OnMessage or Post) to a document handed over whole, which has no ` +
          'origin of its own a message could be traced to or addressed to, so the channel would hear and send ' +
          'nothing. Load the document by address, with WebContent.Url, or drop OnMessage and Post (#2078).',
      );
    }
    if (!(node.sandbox & SAME_ORIGIN)) {
      throw new Error(
        `The WebFrame "${node.title ?? ''}" talks (OnMessage or Post), and its Sandbox lacks WebSandbox.SameOrigin: ` +
          'the browser gives its document an opaque origin, so no message could be traced to it or addressed to ' +
          'it, and the channel would hear and send nothing. Add WebSandbox.SameOrigin to its Sandbox, or drop ' +
          'OnMessage and Post (#2078).',
      );
    }
  }
  const tokens = SANDBOX_TOKENS.filter(([flag]) => node.sandbox & flag).map(([, token]) => token);
  const features = DELEGATED_FEATURES.filter(([flag]) => node.sandbox & flag).map(([, feature]) => feature);

  const radius = node.cornerRadius;
  const hasRadius =
    !!radius &&
    (radius.topLeft > 0 || radius.topRight > 0 || radius.bottomRight > 0 || radius.bottomLeft > 0);

  const attributes: Record<string, string> = {
    ...atomicAttrs({
      // A document takes the pointer, as a scroller does (C# twin): `none` inherits from any
      // transparent row or column above, and a frame that is not a target passed every press to the
      // page behind it (#2078).
      'pointer-events': 'auto',
      width: sizeValue(node.width),
      height: sizeValue(node.height, true),
      'flex-shrink': rigid(node.width, node.height, horizontalAxis),
      'min-width': givesBackAll(node.width, horizontalAxis === true),
      'min-height': givesBackAll(node.height, horizontalAxis === false),
      border: '0',
      display: 'block',
      'border-radius': hasRadius && radius ? radiusValue(radius) : undefined,
    }),
    sandbox: tokens.join(' '),
    title: node.title ?? '',
  };
  if (features.length > 0) attributes['allow'] = features.join('; ');
  // ONE attribute, no precedence: WebContent is an address or a document and never both.
  if (node.content?.value) attributes[node.content.isInline ? 'srcdoc' : 'src'] = node.content.value;

  // The channel to the document (#2078): declared on the position's state and stamped on the iframe,
  // which the after-pass commit finds once the pass is written. A frame that talks to a document
  // without its own origin was refused above, so what is left without an address here is a frame
  // given none yet. A frame that stops asking lets go of what its position kept, so a dropped
  // callback is never called.
  const address = node.content && !node.content.isInline ? node.content.value : '';
  if (address && (node.onMessage || node.post)) {
    attributes['data-eq-frame'] = declareFrameChannel(positionOf(context.frame, node), {
      address,
      onMessage: node.onMessage ?? undefined,
      post: node.post ?? undefined,
    });
  } else {
    const position = context.frame?.elementAt(node);
    if (position) releaseFrameChannel(position);
  }

  return { tag: 'iframe', attributes, events: {}, children: [] };
}

/**
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerWebFrame`.
 */
const webFrameStrategy: LoweringStrategy<'webFrame'> = { lower: (node, context, horizontalAxis) => lowerWebFrame(node, context, horizontalAxis) };

registerLowering('webFrame', webFrameStrategy);
