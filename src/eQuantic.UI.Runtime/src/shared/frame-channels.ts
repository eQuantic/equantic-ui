/**
 * The after-pass half of a WebFrame's channel to the document in it (#2078), the scroll view's
 * pattern (`scroll-viewports.ts`): the lowering DECLARES what a frame wants (the callback that hears
 * the document, the post it sends) on the state the frame's POSITION keeps, whose id it stamps on the
 * iframe as `data-eq-frame`; `commitFrameChannels()` runs once the pass has been WRITTEN, finds the
 * real iframe, and posts each new version of the post to the document in it.
 *
 * What a frame hears is decided by the browser's word and nothing else. One `message` listener serves
 * every frame on the page, and a message reaches a frame's callback only when it came from THAT
 * frame's window and from the origin of the address the frame loaded, which the browser stamps on
 * every message. A message from any other window is passed over, the page's own and a sibling frame's
 * included; one from the frame's window under another origin (it navigated away) is dropped; and so
 * is anything that is not this channel's envelope (`frame-envelope.ts`). A post is addressed to the
 * same origin, so the browser itself refuses to deliver it to a document that is not that one.
 *
 * A document handed over whole (`srcdoc`), and one in a frame without `allow-same-origin`, has an
 * opaque origin: no message from it can be traced to a site, so its frame hears nothing and posts
 * nothing. A framed page that talks keeps its origin.
 *
 * What it remembers between passes (the iframe it adopted and the last version it posted) belongs to
 * the position, so a frame drawn at another's place starts afresh, and a position that leaves the
 * tree leaves the listener's set.
 */

import { afterWrite } from './after-write';
import type { Element as Position } from './components/Element';
import { findNodeState, nodeStateFor, type NodeState } from './node-states';
import { DISPOSABLE } from '../utils/protocols';
import { FrameMessage } from './value-types';
import { originOf, readFrameEnvelope, writeFrameEnvelope } from './frame-envelope';
import { registerSurface } from './surfaces';

export interface FrameChannelDeclaration {
  /** The address the frame loads, as the node wrote it: its origin is the one heard and posted to. */
  address: string;
  /** What the document posts, from that origin only (C# `WebFrame.OnMessage`). */
  onMessage?: (message: FrameMessage) => void;
  /** A message for the document, posted once per version (C# `WebFrame.Post`). */
  post?: { readonly version: number; readonly kind: string; readonly data: string };
}

/** The iframe a frame's position adopted, and which position that was. */
interface AdoptedFrameElement extends HTMLIFrameElement {
  __eqFrame?: FrameChannelState;
}

/**
 * What a frame's position keeps between passes: the latest declaration, the iframe it adopted, and the
 * version of the last post it sent there. Adopting another iframe starts it again.
 */
export class FrameChannelState implements NodeState {
  /** Disposed when its position leaves the tree (`node-states.ts`). */
  static readonly $interfaces = DISPOSABLE;

  /** What the latest pass declared: each pass hands over a new callback over new state. */
  declaration: FrameChannelDeclaration | null = null;
  /** The iframe this position adopted, or null before the first commit and after it let go. */
  frame: AdoptedFrameElement | null = null;
  /** The version of the last post sent: the same post built again sends nothing. */
  posted: number | undefined = undefined;
  /** The iframe that version was sent to: adopting it again, after letting it go, sends nothing new. */
  postedTo: AdoptedFrameElement | null = null;

  /** Takes `frame` as its own: what was posted to another element was not posted to this one. */
  adopt(frame: AdoptedFrameElement): void {
    const before = frame.__eqFrame;
    if (before !== undefined && before !== this && before.frame === frame) before.letGo();
    this.frame = frame;
    frame.__eqFrame = this;
    if (this.postedTo !== frame) this.posted = undefined;
    listening.add(this);
  }

  /** Stops hearing and posting: the frame left, or no longer asks for a channel. */
  letGo(): void {
    listening.delete(this);
    this.frame = null;
  }

  dispose(): void {
    this.letGo();
    this.declaration = null;
  }
}

/** The frames the latest passes declared, by their position's id, until the commit reads them. */
const declared = new Map<string, FrameChannelState>();

/** The frames with an adopted iframe, which the one window listener asks about every message. */
const listening = new Set<FrameChannelState>();

/**
 * Declares what the frame at `position` wants, on the state the position keeps, and answers the id the
 * lowering stamps on its iframe as `data-eq-frame`.
 */
export function declareFrameChannel(position: Position, declaration: FrameChannelDeclaration): string {
  const state = nodeStateFor(position, FrameChannelState);
  state.declaration = declaration;
  const id = String(position.id);
  declared.set(id, state);
  listen();
  return id;
}

/**
 * A frame at `position` that no longer asks for a channel: whatever its position kept stops hearing
 * and posting, so a callback a page dropped is never called again.
 */
export function releaseFrameChannel(position: Position): void {
  findNodeState(position, FrameChannelState)?.dispose();
}

/**
 * Adopts each declared frame's iframe once the pass is written, and posts each post the app made since,
 * once per version, to the document in it at that moment.
 */
export function commitFrameChannels(): void {
  if (declared.size === 0) return;
  if (typeof document === 'undefined') {
    declared.clear();
    return;
  }
  const mounted = document.querySelectorAll<AdoptedFrameElement>('iframe[data-eq-frame]');
  for (const frame of mounted) {
    const state = declared.get(frame.getAttribute('data-eq-frame') ?? '');
    const declaration = state?.declaration;
    if (!state || !declaration) continue;

    if (state.frame !== frame) state.adopt(frame);
    const post = declaration.post;
    if (post && post.version !== state.posted) {
      state.posted = post.version;
      state.postedTo = frame;
      const origin = originOf(declaration.address, document.baseURI);
      // Addressed to the frame's own origin: the browser delivers it to that document and to no other.
      if (origin) frame.contentWindow?.postMessage(writeFrameEnvelope(post.kind, post.data), origin);
    }
  }
  declared.clear();
}

/** Whether the window's listener is installed: once for the page, however many frames talk. */
let installed = false;

function listen(): void {
  if (installed || typeof window === 'undefined') return;
  installed = true;
  window.addEventListener('message', hear);
}

/** Hands a message to the frame whose window sent it, when it came from that frame's own origin. */
function hear(event: MessageEvent): void {
  for (const state of [...listening]) {
    const frame = state.frame;
    if (!frame?.isConnected) {
      // A frame that left the document without a pass to notice (an unmounted root).
      state.letGo();
      continue;
    }
    if (event.source === null || event.source !== frame.contentWindow) continue;
    const declaration = state.declaration;
    const origin = declaration ? originOf(declaration.address, document.baseURI) : null;
    // The frame's window under another origin: the document it loaded is not the one talking.
    if (!declaration?.onMessage || !origin || event.origin !== origin) return;
    const envelope = readFrameEnvelope(event.data);
    if (!envelope) return;
    declaration.onMessage(new FrameMessage(envelope.kind, envelope.data, event.origin));
    return;
  }
}

// A frame that talks adopts its iframe once the pass is written, and posts what the app asked it to post since, to the
// document in it (#2078).
registerSurface('frame', { settle: () => afterWrite(commitFrameChannels) });
