/**
 * A WebFrame's channel to the document in it (#2078), on the host's side: the lowering declares it,
 * the after-pass commit adopts the iframe and posts, and one window listener hands each message to the
 * frame whose window sent it, from the frame's own origin alone. The browser's own delivery between
 * two origins is proved in the e2e suite (`frame-messages.spec.ts`); these hold the decisions this
 * module makes about what it was handed.
 */

import { beforeEach, describe, expect, it, vi } from 'vitest';
import { lowerVisualNode, type LoweringContext } from './lowering';
import './web-frame-node';
import type { WebFrameNode } from './nodes';
import { commitFrameChannels } from './frame-channels';
import { writeFrameEnvelope } from './frame-envelope';
import { photonTheme } from './design-system.generated';
import { effectiveStyle } from './style-atomizer';
import type { HtmlNode } from '../core/types';
import { rendersOfOnePage } from './test-positions';
import { FrameMessage, FramePost } from './value-types';
import webFrameChannel from './web-frame-channel.fixture.json';

function context(): LoweringContext {
  return { textPrimary: photonTheme.textPrimary } as LoweringContext;
}

/** A render after a render of one page, so the frame keeps its position: see `rendersOfOnePage`. */
function keptRenders(): (node: WebFrameNode) => HtmlNode {
  const render = rendersOfOnePage();
  return (node) => render(() => lowerVisualNode(node, context()));
}

const SITE = 'https://site.example';

function frameNode(overrides: Partial<WebFrameNode>): WebFrameNode {
  return {
    nodeKind: 'webFrame',
    content: { value: `${SITE}/edit?ticket=1`, isInline: false },
    sandbox: 3,
    title: 'Site',
    ...overrides,
  } as WebFrameNode;
}

/** A window that stands for the document in the frame: what the frame posts to, and what it posts from. */
function framedWindow(): Window & { postMessage: ReturnType<typeof vi.fn> } {
  return { postMessage: vi.fn() } as unknown as Window & { postMessage: ReturnType<typeof vi.fn> };
}

/** Mounts an iframe as the render manager would, stamped with the lowering's id and holding `inside`. */
function mount(lowered: HtmlNode, inside: Window): HTMLIFrameElement {
  const id = (lowered as { attributes: Record<string, string> }).attributes['data-eq-frame'];
  expect(id, 'a frame that talks is stamped for the commit to find').toBeDefined();
  const frame = document.createElement('iframe');
  frame.setAttribute('data-eq-frame', id);
  Object.defineProperty(frame, 'contentWindow', { value: inside, configurable: true });
  // happy-dom refuses to load an address into a frame here and says so on the console; an empty
  // document it writes in place. What the channel reads is the declaration's address and the window
  // above, never the element's own content.
  frame.setAttribute('srcdoc', '');
  document.body.append(frame);
  return frame;
}

function message(source: unknown, origin: string, data: unknown): MessageEvent {
  return new MessageEvent('message', { data, origin, source: source as MessageEventSource });
}

describe('WebFrame channel', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
  });

  it('hears what the framed document posts, with the origin the browser stamped', () => {
    const heard: FrameMessage[] = [];
    const inside = framedWindow();
    mount(lowerVisualNode(frameNode({ onMessage: (m) => heard.push(m as FrameMessage) }), context()), inside);
    commitFrameChannels();

    window.dispatchEvent(message(inside, SITE, writeFrameEnvelope('select', 'text:Home_Title')));

    expect(heard).toHaveLength(1);
    expect(heard[0]).toBeInstanceOf(FrameMessage);
    expect(heard[0]).toEqual(new FrameMessage('select', 'text:Home_Title', SITE));
  });

  it("drops a message from the frame's window under another origin, and from any other window", () => {
    const heard: unknown[] = [];
    const inside = framedWindow();
    const sibling = framedWindow();
    mount(lowerVisualNode(frameNode({ onMessage: (m) => heard.push(m) }), context()), inside);
    commitFrameChannels();

    // The frame navigated to another site, which now talks through the same window.
    window.dispatchEvent(message(inside, 'https://elsewhere.example', writeFrameEnvelope('select', 'x')));
    // The frame's own origin, but not the frame's window: the page itself, and another frame.
    window.dispatchEvent(message(window, SITE, writeFrameEnvelope('select', 'x')));
    window.dispatchEvent(message(sibling, SITE, writeFrameEnvelope('select', 'x')));
    // The right window and origin, and not this channel's: another library's message.
    window.dispatchEvent(message(inside, SITE, { kind: 'select', data: 'x' }));
    window.dispatchEvent(message(inside, SITE, '{"channel":"eq.frame","kind":1,"data":"x"}'));

    expect(heard).toEqual([]);
  });

  it("posts once per version, addressed to the frame's own origin", () => {
    const render = keptRenders();
    const inside = framedWindow();
    mount(render(frameNode({ post: new FramePost(1, 'refresh', '') })), inside);
    commitFrameChannels();

    expect(inside.postMessage).toHaveBeenCalledTimes(1);
    expect(inside.postMessage).toHaveBeenCalledWith(writeFrameEnvelope('refresh', ''), SITE);

    // The same post built again sends nothing.
    render(frameNode({ post: new FramePost(1, 'refresh', '') }));
    commitFrameChannels();
    expect(inside.postMessage).toHaveBeenCalledTimes(1);

    // A new version sends again.
    render(frameNode({ post: new FramePost(2, 'refresh', 'text:Home_Title') }));
    commitFrameChannels();
    expect(inside.postMessage).toHaveBeenCalledTimes(2);
    expect(inside.postMessage).toHaveBeenLastCalledWith(writeFrameEnvelope('refresh', 'text:Home_Title'), SITE);
  });

  it('sends a version once even when the frame stops talking and starts again', () => {
    const render = keptRenders();
    const inside = framedWindow();
    mount(render(frameNode({ post: new FramePost(3, 'refresh', '') })), inside);
    commitFrameChannels();

    render(frameNode({}));
    commitFrameChannels();
    render(frameNode({ post: new FramePost(3, 'refresh', '') }));
    commitFrameChannels();

    expect(inside.postMessage).toHaveBeenCalledTimes(1);
  });

  it("reads a relative address against the page's own, so a frame of the app's own pages talks too", () => {
    const heard: unknown[] = [];
    const inside = framedWindow();
    const own = new URL(document.baseURI).origin;
    mount(
      lowerVisualNode(
        frameNode({
          content: { value: '/inside', isInline: false },
          onMessage: (m) => heard.push(m),
          post: new FramePost(1, 'hello', ''),
        }),
        context(),
      ),
      inside,
    );
    commitFrameChannels();

    expect(inside.postMessage).toHaveBeenCalledWith(writeFrameEnvelope('hello', ''), own);
    window.dispatchEvent(message(inside, own, writeFrameEnvelope('select', 'x')));
    expect(heard).toEqual([new FrameMessage('select', 'x', own)]);
  });

  it('refuses a frame that talks without its origin, naming the fix (C# twin)', () => {
    const lower = () => lowerVisualNode(frameNode({ sandbox: 1, onMessage: () => {} }), context());

    expect(lower).toThrow(/WebSandbox\.SameOrigin/);
  });

  it('refuses a document handed over whole that talks: its origin is opaque (C# twin)', () => {
    const lower = () =>
      lowerVisualNode(
        frameNode({ content: { value: '<p>hi</p>', isInline: true }, post: new FramePost(1, 'x', '') }),
        context(),
      );

    expect(lower).toThrow(/WebContent\.Url/);
  });

  // The server's half writes the fixture (WebFrameRealizerTests): a frame it writes and this half
  // refuses, or the other way round, is a page that renders until it hydrates.
  it.each(webFrameChannel)(
    'refuses as the server does: sandbox $sandbox, inline $inline, talks $talks',
    ({ sandbox, inline, talks, refusal }) => {
      const node = frameNode({
        title: 'Frame',
        sandbox,
        content: inline ? { value: '<p>hi</p>', isInline: true } : { value: `${SITE}/edit`, isInline: false },
        onMessage: talks === 'onMessage' ? () => {} : undefined,
        post: talks === 'post' ? new FramePost(1, 'refresh', '') : undefined,
      });
      const lower = () => lowerVisualNode(node, context());

      if (refusal === null) expect(lower).not.toThrow();
      else expect(lower).toThrow(new Error(refusal));
    },
  );

  it('declares the frame a target, so a press inside a column reaches the document (C# twin)', () => {
    const lowered = lowerVisualNode(frameNode({}), context()) as unknown as {
      attributes: Record<string, string | undefined>;
    };

    expect(effectiveStyle(lowered)).toContain('pointer-events: auto');
  });

  it('stamps nothing on a frame that does not talk, so a quiet frame is written as before', () => {
    const lowered = lowerVisualNode(frameNode({}), context()) as { attributes: Record<string, string> };

    expect(lowered.attributes['data-eq-frame']).toBeUndefined();
  });

  it('stops calling a callback the page dropped', () => {
    const render = keptRenders();
    const heard: unknown[] = [];
    const inside = framedWindow();
    mount(render(frameNode({ onMessage: (m) => heard.push(m) })), inside);
    commitFrameChannels();
    window.dispatchEvent(message(inside, SITE, writeFrameEnvelope('select', 'a')));
    expect(heard).toHaveLength(1);

    // The page builds the frame again without a callback.
    render(frameNode({}));
    commitFrameChannels();
    window.dispatchEvent(message(inside, SITE, writeFrameEnvelope('select', 'b')));

    expect(heard).toHaveLength(1);
  });

  it('hears nothing for a frame that left the document', () => {
    const heard: unknown[] = [];
    const inside = framedWindow();
    const frame = mount(lowerVisualNode(frameNode({ onMessage: (m) => heard.push(m) }), context()), inside);
    commitFrameChannels();
    frame.remove();

    window.dispatchEvent(message(inside, SITE, writeFrameEnvelope('select', 'x')));

    expect(heard).toEqual([]);
  });
});
