import { afterEach, describe, it, expect, beforeEach, vi } from 'vitest';
import { Reconciler, UNMEASURED_MARK } from './reconciler';
import { commitShortcuts, declareShortcut, resetShortcuts } from './shortcuts';
import { RenderManager } from './renderer';
import { EventHandler, HtmlNode } from '../core/types';
import { dictionary } from '../utils/dictionary';

/**
 * Helper to create HtmlNode (virtual DOM node)
 */
function h(tag: string, key?: string | number | null, children: HtmlNode[] = []): HtmlNode {
  return {
    tag,
    key: key?.toString(),
    children,
    attributes: {},
    events: {},
  };
}

describe('Reconciler Keyed Diffing', () => {
  let reconciler: Reconciler;
  let parent: HTMLElement;

  beforeEach(() => {
    reconciler = new Reconciler();
    parent = document.createElement('div');
  });

  it('should mount children', () => {
    const oldV = h('div', 'root', []);
    reconciler.reconcile(parent, null, oldV);
    const rootEl = parent.childNodes[0] as HTMLElement;

    const newV = h('div', 'root', [h('span', 'A'), h('span', 'B')]);
    reconciler.reconcile(parent, oldV, newV, 0);

    expect(rootEl.childNodes.length).toBe(2);
    expect((rootEl.childNodes[0] as HTMLElement).tagName).toBe('SPAN');
    expect((rootEl.childNodes[1] as HTMLElement).tagName).toBe('SPAN');
  });

  it('should reorder nodes (swap)', () => {
    // Initial: A, B
    const oldV = h('div', 'root', [h('span', 'A'), h('span', 'B')]);
    reconciler.reconcile(parent, null, oldV);
    const rootEl = parent.childNodes[0] as HTMLElement;
    const [nodeA, nodeB] = Array.from(rootEl.childNodes);

    // Update: B, A
    const newV = h('div', 'root', [h('span', 'B'), h('span', 'A')]);
    reconciler.reconcile(parent, oldV, newV, 0);

    // Verify order - same instances should be moved
    expect(rootEl.childNodes.length).toBe(2);
    expect(rootEl.childNodes[0]).toBe(nodeB);
    expect(rootEl.childNodes[1]).toBe(nodeA);
  });

  it('reads nothing of a node, or of children, that are the very ones it had (#2288)', () => {
    let reads = 0;
    /** A node that counts how many times its tag is read, which comparing it with another does before anything else. */
    const counted = (key: string): HtmlNode =>
      Object.defineProperty(h('span', key), 'tag', { get: () => (reads++, 'span') });
    const kept = [counted('A'), counted('B')];
    const oldV = h('div', 'root', kept);
    reconciler.reconcile(parent, null, oldV);

    reads = 0;
    reconciler.reconcile(parent, oldV, oldV, 0);
    reconciler.reconcile(parent, oldV, h('div', 'root', kept), 0);
    expect(reads).toBe(0);

    // The same markup in a list of its own is read, so it is the sameness that spares it.
    reconciler.reconcile(parent, oldV, h('div', 'root', kept.slice()), 0);
    expect(reads).toBeGreaterThan(0);
  });

  it('writes nothing of a node that is the very one it had (#2288)', () => {
    const stood = h('span', 'A');
    const oldV = h('div', 'root', [stood]);
    reconciler.reconcile(parent, null, oldV);
    let reads = 0;
    Object.defineProperty(stood, 'attributes', { get: () => (reads++, {}) });

    reconciler.reconcile(parent, oldV, h('div', 'root', [stood]), 0);
    expect(reads).toBe(0);
    reconciler.reconcile(parent, oldV, h('div', 'root', [h('span', 'A')]), 0);
    expect(reads).toBeGreaterThan(0);
  });

  it('keeps its children before what someone else put after them', () => {
    // #2841: a carry's live region stands last in the modal dialog its list is in, which this tree did not draw.
    const after = (from: string[], to: string[]): string[] => {
      const host = document.createElement('div');
      const draw = (keys: string[]): HtmlNode => h('div', 'root', keys.map((key) => h('span', key)));
      const first = draw(from);
      new Reconciler().reconcile(host, null, first);
      const root = host.childNodes[0] as HTMLElement;
      [...root.children].forEach((child, at) => (child.id = from[at]));
      const stranger = document.createElement('i');
      stranger.id = '*';
      root.appendChild(stranger);
      new Reconciler().reconcile(host, first, draw(to), 0);
      return [...root.children].map((child) => child.id || 'new');
    };
    expect(after(['A'], ['B']), 'its one child replaced').toEqual(['new', '*']);
    expect(after([], ['A']), 'its first child').toEqual(['new', '*']);
    expect(after(['A', 'B'], ['A', 'C', 'D']), 'the last one replaced by two').toEqual(['A', 'new', 'new', '*']);
    expect(after(['A', 'B', 'C'], ['A', 'X', 'C']), 'one in the middle').toEqual(['A', 'new', 'C', '*']);
    expect(after(['A', 'B', 'C', 'D'], ['B', 'A', 'X', 'D']), 'moved before the last').toEqual(['B', 'A', 'new', 'D', '*']);
    expect(after(['A', 'B', 'C'], ['C', 'B', 'A']), 'every one moved').toEqual(['C', 'B', 'A', '*']);
  });

  it('should insert in middle', () => {
    // Initial: A, C
    const oldV = h('div', 'root', [h('span', 'A'), h('span', 'C')]);
    reconciler.reconcile(parent, null, oldV);
    const rootEl = parent.childNodes[0] as HTMLElement;
    const [nodeA, nodeC] = Array.from(rootEl.childNodes);

    // Update: A, B, C
    const newV = h('div', 'root', [h('span', 'A'), h('span', 'B'), h('span', 'C')]);
    reconciler.reconcile(parent, oldV, newV, 0);

    expect(rootEl.childNodes.length).toBe(3);
    expect(rootEl.childNodes[0]).toBe(nodeA);
    expect((rootEl.childNodes[1] as HTMLElement).tagName).toBe('SPAN'); // New B
    expect(rootEl.childNodes[2]).toBe(nodeC);
  });

  it('should remove from middle', () => {
    // Initial: A, B, C
    const oldV = h('div', 'root', [h('span', 'A'), h('span', 'B'), h('span', 'C')]);
    reconciler.reconcile(parent, null, oldV);
    const rootEl = parent.childNodes[0] as HTMLElement;
    const [nodeA, nodeB, nodeC] = Array.from(rootEl.childNodes);

    // Update: A, C
    const newV = h('div', 'root', [h('span', 'A'), h('span', 'C')]);
    reconciler.reconcile(parent, oldV, newV, 0);

    expect(rootEl.childNodes.length).toBe(2);
    expect(rootEl.childNodes[0]).toBe(nodeA);
    expect(rootEl.childNodes[1]).toBe(nodeC);
    // Node B should be detached
    expect(nodeB.parentNode).toBeNull();
  });

  it('should handle complex LIS reorder', () => {
    // Initial: A, B, C, D, E
    const oldV = h('div', 'root', [
      h('span', 'A'),
      h('span', 'B'),
      h('span', 'C'),
      h('span', 'D'),
      h('span', 'E'),
    ]);
    reconciler.reconcile(parent, null, oldV);
    const rootEl = parent.childNodes[0] as HTMLElement;
    const [a, b, c, d, e] = Array.from(rootEl.childNodes);

    // Update: A, C, E, B, D (Mix of moves)
    const newV = h('div', 'root', [
      h('span', 'A'),
      h('span', 'C'),
      h('span', 'E'),
      h('span', 'B'),
      h('span', 'D'),
    ]);
    reconciler.reconcile(parent, oldV, newV, 0);

    // Verify positions
    const newNodes = Array.from(rootEl.childNodes);
    expect(newNodes.length).toBe(5);
    expect(newNodes[0]).toBe(a);
    expect(newNodes[1]).toBe(c);
    expect(newNodes[2]).toBe(e);
    expect(newNodes[3]).toBe(b);
    expect(newNodes[4]).toBe(d);
  });

  it('should replace node when key changes', () => {
    // Initial: A, B, C
    const oldV = h('div', 'root', [h('span', 'A'), h('span', 'B'), h('span', 'C')]);
    reconciler.reconcile(parent, null, oldV);
    const rootEl = parent.childNodes[0] as HTMLElement;
    const originalThird = rootEl.childNodes[2];

    // Update: A, B, D (C replaced by D)
    const newV = h('div', 'root', [h('span', 'A'), h('span', 'B'), h('span', 'D')]);
    reconciler.reconcile(parent, oldV, newV, 0);

    expect(rootEl.childNodes.length).toBe(3);
    // Third node should be a different instance (replaced)
    expect(rootEl.childNodes[2]).not.toBe(originalThird);
  });

  /** What the root holds, each child as its tag. */
  const tagsOf = (root: HTMLElement): string[] =>
    Array.from(root.childNodes).map((node) => (node as HTMLElement).tagName.toLowerCase());

  // #2565: the element is replaced once, and the move pass places the NEW one. It read the element before the patch
  // replaced it, so the old one went back beside its replacement: six children for five, in the wrong order.
  for (const order of ['ACBDE', 'ABDCE', 'ADCBE']) {
    it(`replaces a key that comes back with another tag, and no more, when the list reorders to ${order}`, () => {
      const oldV = h('div', 'root', [...'ABCDE'].map((key) => h('span', key)));
      reconciler.reconcile(parent, null, oldV);
      const rootEl = parent.childNodes[0] as HTMLElement;
      const before = new Map([...'ABCDE'].map((key, index) => [key, rootEl.childNodes[index]]));

      const newV = h('div', 'root', [...order].map((key) => h(key === 'C' ? 'section' : 'span', key)));
      reconciler.reconcile(parent, oldV, newV, 0);

      expect(tagsOf(rootEl)).toEqual([...order].map((key) => (key === 'C' ? 'section' : 'span')));
      [...order].forEach((key, index) => {
        if (key === 'C') expect(rootEl.childNodes[index]).not.toBe(before.get('C'));
        else expect(rootEl.childNodes[index], `${key} keeps its element`).toBe(before.get(key));
      });
    });
  }

  it('inserts before a key that comes back with another tag', () => {
    // Nothing moves here, so the insertions anchor on the element of the key: the one it replaced is out of the
    // parent, and inserting before it throws.
    const oldV = h('div', 'root', [h('span', 'A'), h('span', 'C'), h('span', 'E')]);
    reconciler.reconcile(parent, null, oldV);
    const rootEl = parent.childNodes[0] as HTMLElement;

    const newV = h('div', 'root', [h('b', 'N'), h('section', 'C'), h('i', 'M')]);
    reconciler.reconcile(parent, oldV, newV, 0);

    expect(tagsOf(rootEl)).toEqual(['b', 'section', 'i']);
  });

  // #2566: siblings that share a key are matched in order, as the element engine matches them. All of them matched one
  // new child, so the parent kept the others beside a new one: four children for three, one of them drawn by nothing.
  for (const [from, to, kept] of [
    ['TTA', 'ATT', { 0: 2, 1: 0, 2: 1 }],
    ['TTA', 'BTC', { 1: 0 }],
    ['ATB', 'TCT', { 0: 1 }],
    ['TUTU', 'UTUT', { 0: 1, 1: 0, 2: 3, 3: 2 }],
    ['TTTA', 'BTTC', { 1: 0, 2: 1 }],
    // What both lists end with is matched first, from the end, so the one T left is the T that stood before the A.
    ['TTA', 'BTA', { 1: 1, 2: 2 }],
  ] as [string, string, Record<number, number>][]) {
    it(`matches the children that repeat a key in order, from ${from} to ${to}`, () => {
      const list = (keys: string) => h('div', 'root', [...keys].map((key) => h(key.toLowerCase(), key)));
      const oldV = list(from);
      reconciler.reconcile(parent, null, oldV);
      const rootEl = parent.childNodes[0] as HTMLElement;
      const before = Array.from(rootEl.childNodes);

      reconciler.reconcile(parent, oldV, list(to), 0);

      expect(tagsOf(rootEl)).toEqual([...to].map((key) => key.toLowerCase()));
      const keptFrom = Object.fromEntries(
        Array.from(rootEl.childNodes).map((node, index) => [index, before.indexOf(node)]).filter(([, old]) => old >= 0),
      );
      expect(keptFrom).toEqual(kept);
    });
  }
});

describe('a heading whose level changes (#2675)', () => {
  const link = (label: string): HtmlNode => ({ ...h('a', null, []), attributes: { href: '/m/1', 'aria-label': label } });
  const title = (tag: string, key: string | null = null, label = 'Message'): HtmlNode =>
    h('header', null, [h(tag, key, [h('span', null, []), h('span', null, [link(label)])])]);

  let host: HTMLElement;
  const drawn = (from: HtmlNode, to: HtmlNode): HTMLElement => {
    const reconciler = new Reconciler();
    reconciler.reconcile(host, null, from);
    host.querySelector('a')!.focus();
    expect(document.activeElement).toBe(host.querySelector('a'));
    reconciler.reconcile(host, from, to, 0);
    return host.querySelector('a')!;
  };

  beforeEach(() => {
    host = document.createElement('div');
    document.body.replaceChildren(host);
  });

  afterEach(() => document.body.replaceChildren());

  it('keeps the focus on the link the person was on, without scrolling to it', () => {
    const focus = vi.spyOn(HTMLElement.prototype, 'focus');
    const now = drawn(title('h1'), title('h2'));

    expect(host.querySelector('h1')).toBeNull();
    expect(host.querySelector('h2')!.contains(now)).toBe(true);
    expect(document.activeElement).toBe(now);
    expect(focus).toHaveBeenLastCalledWith({ preventScroll: true });
    focus.mockRestore();
  });

  it('keeps what it holds, updated in place, with the handlers the new title has', () => {
    const said: string[] = [];
    const pressed = (tag: string, says: string): HtmlNode => {
      const node = title(tag, null, says);
      node.children[0].children[1].children[0].events = { click: () => said.push(says) };
      return node;
    };
    const reconciler = new Reconciler();
    reconciler.reconcile(host, null, pressed('h1', 'before'));
    const link = host.querySelector('a')!;
    link.addEventListener('click', (event) => event.preventDefault());
    reconciler.reconcile(host, pressed('h1', 'before'), pressed('h2', 'after'), 0);

    expect(host.querySelector('h2')!.contains(link), 'the link is the element it was').toBe(true);
    expect(link.getAttribute('aria-label')).toBe('after');
    link.click();
    expect(said).toEqual(['after']);
  });

  it('keeps it on the heading that holds it itself', () => {
    const heading = (tag: string): HtmlNode => ({ ...h(tag), attributes: { tabindex: '-1' } });
    const reconciler = new Reconciler();
    reconciler.reconcile(host, null, heading('h1'));
    host.querySelector('h1')!.focus();
    reconciler.reconcile(host, heading('h1'), heading('h2'), 0);

    expect(document.activeElement).toBe(host.querySelector('h2'));
  });

  it('gives it to nothing where the new title has no link there', () => {
    const plain = h('header', null, [h('h2', null, [h('span', null, []), h('span', null, [h('span', null, [])])])]);
    const reconciler = new Reconciler();
    reconciler.reconcile(host, null, title('h1'));
    host.querySelector('a')!.focus();
    reconciler.reconcile(host, title('h1'), plain, 0);

    expect(document.activeElement).toBe(document.body);
  });

  it("gives it to no other node's link: one with another key, or one that was no heading", () => {
    drawn(title('h1', 'first'), title('h2', 'second'));
    expect(document.activeElement, 'another key is another title').toBe(document.body);

    host.replaceChildren();
    drawn(title('div'), title('section'));
    expect(document.activeElement, 'another kind of element is another node').toBe(document.body);
  });

  it('takes the focus from nobody when it is somewhere else', () => {
    const elsewhere = document.body.appendChild(document.createElement('button'));
    const reconciler = new Reconciler();
    reconciler.reconcile(host, null, title('h1'));
    elsewhere.focus();
    reconciler.reconcile(host, title('h1'), title('h2'), 0);

    expect(document.activeElement).toBe(elsewhere);
  });
});

const SVG_NS = 'http://www.w3.org/2000/svg';

function el(
  tag: string,
  attributes: Record<string, string> = {},
  children: HtmlNode[] = [],
): HtmlNode {
  return { tag, children, attributes, events: {} };
}

describe('Reconciler boolean attributes', () => {
  let reconciler: Reconciler;

  beforeEach(() => {
    reconciler = new Reconciler();
  });

  it('disabled="false" must NOT disable (attribute removed)', () => {
    const btn = reconciler.createDomElement(
      el('button', { disabled: 'false' }),
    ) as HTMLButtonElement;
    expect(btn.disabled).toBe(false);
    expect(btn.hasAttribute('disabled')).toBe(false);
  });

  it('disabled="" (presence) disables', () => {
    const btn = reconciler.createDomElement(el('button', { disabled: '' })) as HTMLButtonElement;
    expect(btn.disabled).toBe(true);
  });

  it('checked="false" must NOT check the box', () => {
    const input = reconciler.createDomElement(
      el('input', { type: 'checkbox', checked: 'false' }),
    ) as HTMLInputElement;
    expect(input.checked).toBe(false);
  });

  it('checked="true" checks the box', () => {
    const input = reconciler.createDomElement(
      el('input', { type: 'checkbox', checked: 'true' }),
    ) as HTMLInputElement;
    expect(input.checked).toBe(true);
  });

  it('readonly="false" maps to readOnly=false', () => {
    const input = reconciler.createDomElement(
      el('input', { readonly: 'false' }),
    ) as HTMLInputElement;
    expect(input.readOnly).toBe(false);
  });
});

describe('Reconciler dispose', () => {
  it('detaches event listeners from the DOM on dispose', () => {
    const reconciler = new Reconciler();
    let clicks = 0;
    const node: HtmlNode = {
      tag: 'button',
      children: [],
      attributes: {},
      events: {
        click: () => {
          clicks++;
        },
      },
    };

    const btn = reconciler.createDomElement(node) as HTMLButtonElement;
    document.body.appendChild(btn);

    btn.click();
    expect(clicks).toBe(1);
    expect(reconciler.getEventListenerCount()).toBe(1);

    reconciler.dispose();
    expect(reconciler.getEventListenerCount()).toBe(0);

    btn.click();
    expect(clicks).toBe(1); // listener was removed, no further increments

    document.body.removeChild(btn);
  });
});

describe('Reconciler over a node built in C#', () => {
  // A consumer's HtmlElement builds its node in C#, where Attributes and Events are dictionaries,
  // and the runtime's Dictionary is what arrives here.
  const built = (attributes: [string, string][], click?: () => void): HtmlNode =>
    ({
      tag: 'button',
      children: [],
      attributes: dictionary(attributes),
      events: dictionary<string, EventHandler>(click ? [['click', click]] : []),
    }) as unknown as HtmlNode;

  it('creates the element with its attributes and its listener', () => {
    const reconciler = new Reconciler();
    let clicks = 0;
    const btn = reconciler.createDomElement(
      built([['id', 'go'], ['title', 'Go']], () => clicks++),
    ) as HTMLButtonElement;
    btn.click();
    expect(btn.id).toBe('go');
    expect(btn.title).toBe('Go');
    expect(clicks).toBe(1);
    reconciler.dispose();
  });

  it('drops an attribute and a listener named like a prototype member when the next node drops it', () => {
    const reconciler = new Reconciler();
    const container = document.createElement('div');
    let calls = 0;
    const before = {
      tag: 'button',
      children: [],
      attributes: dictionary([['toString', 'a'], ['constructor', 'b']]),
      events: dictionary<string, EventHandler>([['toString', () => calls++]]),
    } as unknown as HtmlNode;
    reconciler.reconcile(container, null, before);
    reconciler.reconcile(container, before, built([['id', 'b']]), 0);
    const btn = container.firstChild as HTMLButtonElement;
    btn.dispatchEvent(new Event('toString'));
    expect(btn.hasAttribute('tostring')).toBe(false);
    expect(btn.hasAttribute('constructor')).toBe(false);
    expect(calls).toBe(0);
    reconciler.dispose();
  });

  it('updates an attribute and a listener from one such node to the next', () => {
    const reconciler = new Reconciler();
    const container = document.createElement('div');
    let first = 0;
    let second = 0;
    const before = built([['id', 'a'], ['title', 'x']], () => first++);
    reconciler.reconcile(container, null, before);
    reconciler.reconcile(container, before, built([['id', 'b']], () => second++), 0);
    const btn = container.firstChild as HTMLButtonElement;
    btn.click();
    expect(btn.id).toBe('b');
    expect(btn.hasAttribute('title')).toBe(false);
    expect([first, second]).toEqual([0, 1]);
    reconciler.dispose();
  });
});

describe('Reconciler SVG namespace', () => {
  let reconciler: Reconciler;

  beforeEach(() => {
    reconciler = new Reconciler();
  });

  it('creates <svg> and descendants in the SVG namespace', () => {
    const svg = reconciler.createDomElement(
      el('svg', { viewBox: '0 0 24 24' }, [el('path', { d: 'M0 0' })]),
    ) as Element;
    expect(svg.namespaceURI).toBe(SVG_NS);
    expect(svg.firstChild && (svg.firstChild as Element).namespaceURI).toBe(SVG_NS);
  });

  it('preserves camelCase SVG attribute names (viewBox)', () => {
    const svg = reconciler.createDomElement(el('svg', { viewBox: '0 0 24 24' })) as Element;
    expect(svg.getAttribute('viewBox')).toBe('0 0 24 24');
    expect(svg.hasAttribute('viewbox')).toBe(false);
  });

  it('keeps plain HTML elements in the HTML namespace', () => {
    const div = reconciler.createDomElement(el('div')) as Element;
    expect(div.namespaceURI).toBe('http://www.w3.org/1999/xhtml');
  });
});

describe('Reconciler hydration', () => {
  it('aligns children when the virtual tree has a whitespace text node the DOM omitted', () => {
    const reconciler = new Reconciler();
    const container = document.createElement('div');
    container.innerHTML = '<button>Click</button>'; // SSR emitted only the button

    let clicks = 0;
    const text = (content: string): HtmlNode => ({
      tag: '#text',
      textContent: content,
      attributes: {},
      events: {},
      children: [],
    });
    const virtualNode: HtmlNode = {
      tag: 'div',
      attributes: {},
      events: {},
      children: [
        text('  '), // whitespace-only text node that the server did not render
        {
          tag: 'button',
          attributes: {},
          events: {
            click: () => {
              clicks++;
            },
          },
          children: [text('Click')],
        },
      ],
    };

    const result = reconciler.hydrate(container, virtualNode);
    expect(result.success).toBe(true);

    (container.querySelector('button') as HTMLButtonElement).click();
    expect(clicks).toBe(1);
  });

  /**
   * An EMPTY text node writes nothing into HTML, so SSR of a blank caption produces
   * `<span></span>` — zero children — while the client tree holds a `#text ''`. The patch then
   * addressed a DOM node that was not there and returned in silence: a form field with no helper
   * text NEVER showed its error, on the web only, for as long as the page lived.
   */
  it('fills a node the server left empty, because empty text renders as no node at all', () => {
    const reconciler = new Reconciler();
    const container = document.createElement('div');
    container.innerHTML = '<span class="caption"></span>'; // SSR of a caption with nothing to say

    const caption = (content: string): HtmlNode => ({
      tag: 'span',
      attributes: { class: 'caption' },
      events: {},
      children: [{ tag: '#text', textContent: content, attributes: {}, events: {}, children: [] }],
    });

    reconciler.reconcile(container, caption(''), caption('The two values do not match.'));

    expect(container.querySelector('.caption')?.textContent).toBe('The two values do not match.');
  });
});

/**
 * What the server could not MEASURE, the client draws. The server has no font, so a component whose
 * geometry is text geometry is built on zeros there, and the C# realizer marks it. Everything else
 * is adopted as it always was: the mark costs the page one subtree, where a failed adoption cost it
 * the whole tree.
 */
describe('hydration of a subtree the server could not measure', () => {
  const node = (
    tag: string,
    attributes: Record<string, string>,
    children: HtmlNode[] = [],
    events: HtmlNode['events'] = {},
  ): HtmlNode => ({ tag, attributes, events, children });
  const text = (content: string): HtmlNode => ({
    tag: '#text',
    textContent: content,
    attributes: {},
    events: {},
    children: [],
  });

  /** The client's page: a heading, a code block whose gutter it measured, and a line after it. */
  const page = (gutter: string, pressed: () => void = () => {}, title = 'Ledger'): HtmlNode =>
    node('div', { class: 'page' }, [
      node('h1', { class: 'title' }, [text(title)]),
      node('div', { class: 'block' }, [
        node('div', { class: 'gutter', style: `width:${gutter}` }, [text('1')], { click: pressed }),
      ]),
      node('p', { class: 'after' }, [text('kept')]),
    ]);

  /** The server's page: the same, with the block built on a width of 0 and marked for it. */
  const served = (container: HTMLElement) => {
    container.innerHTML =
      '<div class="page"><h1 class="title">Ledger</h1>' +
      `<div class="block" ${UNMEASURED_MARK}=""><div class="gutter" style="width:12px">1</div></div>` +
      '<p class="after">kept</p></div>';
  };

  it('draws it instead of adopting the zeros it was built on, and adopts everything else', () => {
    const container = document.createElement('div');
    served(container);
    const title = container.querySelector('.title');
    const after = container.querySelector('.after');
    const draft = container.querySelector('.block');
    let presses = 0;

    const result = new Reconciler().hydrateRoot(container, page('44px', () => presses++));

    expect(result.success).toBe(true);
    // The listeners the drawn subtree carries count as attached, as the adopted ones do.
    expect(result.attachedListeners).toBe(1);
    expect(container.querySelector('.block')).not.toBe(draft);
    expect(container.querySelector('.block')?.hasAttribute(UNMEASURED_MARK)).toBe(false);
    expect((container.querySelector('.gutter') as HTMLElement).style.width).toBe('44px');
    (container.querySelector('.gutter') as HTMLElement).click();
    expect(presses).toBe(1);
    // The rest of the page is the server's own elements, adopted.
    expect(container.querySelector('.title')).toBe(title);
    expect(container.querySelector('.after')).toBe(after);
  });

  it('draws it even where the draft does not agree with the client on its shape', () => {
    const container = document.createElement('div');
    // A draft with a different tag and a child fewer: a subtree the client replaces is not one it
    // has to agree with, so this is not a failed adoption and the page is not drawn again whole.
    container.innerHTML = `<div class="page"><span ${UNMEASURED_MARK}=""></span></div>`;
    const root = container.firstElementChild;

    const result = new Reconciler().hydrateRoot(
      container,
      node('div', { class: 'page' }, [node('div', { class: 'block' }, [text('drawn')])]),
    );

    expect(result.success).toBe(true);
    expect(container.firstElementChild).toBe(root);
    expect(container.querySelector('.block')?.textContent).toBe('drawn');
  });

  /**
   * The bug itself: every update after hydration diffs the client's tree against the client's
   * tree, so a gutter still holding the server's 12px is never corrected by one that changes
   * something else. Drawn at hydration, it is the client's from the start.
   */
  it('holds the client geometry through updates that change something else', () => {
    const container = document.createElement('div');
    served(container);
    const renderer = new RenderManager();

    renderer.hydrate(page('44px'), container);
    renderer.update(page('44px', () => {}, 'Ledger, edited'));

    expect(container.querySelector('.title')?.textContent).toBe('Ledger, edited');
    expect((container.querySelector('.gutter') as HTMLElement).style.width).toBe('44px');
  });
});

describe('Reconciler event contracts', () => {
  it('a submit handler owns submission: default prevented, handler invoked with no args', () => {
    // OnSubmit is C#'s hand on the form (validate, call a server action) — the browser's own
    // navigate-away submission never runs. A form wanting native submission has no handler.
    const reconciler = new Reconciler();
    const parent = document.createElement('div');
    document.body.appendChild(parent);

    let submits = 0;
    const form: HtmlNode = {
      tag: 'form',
      attributes: {},
      events: {
        submit: (() => {
          submits++;
        }) as unknown as import('../core/types').EventHandler,
      },
      children: [],
    };
    reconciler.reconcile(parent, null, form);

    const event = new Event('submit', { bubbles: true, cancelable: true });
    (parent.querySelector('form') as HTMLFormElement).dispatchEvent(event);

    expect(submits).toBe(1);
    expect(event.defaultPrevented).toBe(true);

    parent.remove();
  });

  it('a click handler keeps the browser defaults (a checkbox still toggles)', () => {
    const reconciler = new Reconciler();
    const parent = document.createElement('div');
    document.body.appendChild(parent);

    let clicks = 0;
    const box: HtmlNode = {
      tag: 'input',
      attributes: { type: 'checkbox' },
      events: {
        click: (() => {
          clicks++;
        }) as unknown as import('../core/types').EventHandler,
      },
      children: [],
    };
    reconciler.reconcile(parent, null, box);

    const input = parent.querySelector('input') as HTMLInputElement;
    input.click();

    expect(clicks).toBe(1);
    expect(input.checked).toBe(true);

    parent.remove();
  });
});

/**
 * A key a Shortcut took reaches nothing else, which is what Photon does (PhotonHost.KeyDown asks
 * the shortcuts first and stops there). The window's shortcut listener runs in the capture phase
 * and the element's own keydown ran after it anyway: Escape closing the code editor's find bar also
 * reached the editor, which released its Tab, so the next Tab left the editor instead of indenting.
 */
describe('a key a shortcut took', () => {
  it("reaches no element's own keydown, and every other key still does", () => {
    resetShortcuts();
    let closed = 0;
    declareShortcut({ chord: 'escape', handler: () => closed++ });
    commitShortcuts();
    const seen: string[] = [];
    const parent = document.createElement('div');
    document.body.appendChild(parent);
    const input: HtmlNode = {
      tag: 'textarea',
      attributes: {},
      children: [],
      events: { keydown: ((e: KeyboardEvent) => seen.push(e.key)) as unknown as EventHandler },
    };
    new Reconciler().reconcile(parent, null, input);
    const element = parent.firstElementChild!;

    element.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true }));
    element.dispatchEvent(new KeyboardEvent('keydown', { key: 'a', bubbles: true, cancelable: true }));

    expect(closed).toBe(1);
    expect(seen).toEqual(['a']);
    parent.remove();
    resetShortcuts();
  });
});

/**
 * #1302: hydration adopts the server's elements, and the tree it keeps is the client's, so an attribute or
 * a text the server decided otherwise is made the client's then, or no later render ever corrects it.
 */
describe('Hydration takes the client attributes and text', () => {
  const node = (tag: string, attributes: Record<string, string>, children: HtmlNode[] = []): HtmlNode => ({
    tag,
    attributes,
    events: {},
    children,
  });
  const text = (content: string): HtmlNode => ({
    tag: '#text',
    textContent: content,
    attributes: {},
    events: {},
    children: [],
  });
  const served = (html: string) => {
    const container = document.createElement('div');
    container.innerHTML = html;
    document.body.appendChild(container);
    return container;
  };

  it('enables a button the server drew disabled, and keeps it the same element', () => {
    const container = served('<div class="page"><button class="save" disabled="">Save</button></div>');
    const button = container.querySelector('button')!;
    const pressed = vi.fn();
    const save = { ...node('button', { class: 'save' }, [text('Save')]), events: { click: pressed } };

    const result = new Reconciler().hydrateRoot(container, node('div', { class: 'page' }, [save]));

    expect(result.success).toBe(true);
    expect(container.querySelector('button')).toBe(button);
    expect(button.disabled).toBe(false);
    expect(button.hasAttribute('disabled')).toBe(false);
    button.click();
    expect(pressed).toHaveBeenCalledTimes(1);
    container.remove();
  });

  it('writes the client value of an attribute both sides have, and one only the client has', () => {
    const container = served('<div class="page"><a class="link" href="/en/terms">terms</a></div>');

    new Reconciler().hydrateRoot(
      container,
      node('div', { class: 'page' }, [node('a', { class: 'link', href: '/pt-BR/terms', 'aria-current': 'page' }, [text('terms')])]),
    );

    const link = container.querySelector('a')!;
    expect(link.getAttribute('href')).toBe('/pt-BR/terms');
    expect(link.getAttribute('aria-current')).toBe('page');
    container.remove();
  });

  it('writes the client text where the server wrote another', () => {
    const container = served('<div class="page"><span class="state">Unavailable</span></div>');

    new Reconciler().hydrateRoot(
      container,
      node('div', { class: 'page' }, [node('span', { class: 'state' }, [text('Ready')])]),
    );

    expect(container.querySelector('.state')?.textContent).toBe('Ready');
    container.remove();
  });

  it('records each text and attribute the client wrote over, so a test can say the two disagreed (#1775)', () => {
    const container = served(
      '<div class="page"><section><p class="title">Our cakes</p></section>' +
        '<a class="link" href="/en/terms">terms</a><button disabled="">Save</button></div>',
    );

    const result = new Reconciler().hydrateRoot(
      container,
      node('div', { class: 'page' }, [
        node('section', {}, [node('p', { class: 'title' }, [text('')])]),
        node('a', { class: 'link', href: '/pt-BR/terms' }, [text('terms')]),
        node('button', {}, [text('Save')]),
      ]),
    );

    expect(result.success).toBe(true);
    expect(result.differences).toEqual([
      { kind: 'text', where: 'div > div > section > p', server: 'Our cakes', client: '' },
      { kind: 'attribute', where: 'div > div > a', name: 'href', server: '/en/terms', client: '/pt-BR/terms' },
      { kind: 'attribute', where: 'div > div > button', name: 'disabled', server: '', client: null },
    ]);
    container.remove();
  });

  it('records a text the server wrote that the client replaced, and an element only the server wrote', () => {
    const container = served('<div class="page"><p>Ready</p><aside>promo</aside></div>');

    const result = new Reconciler().hydrateRoot(container, node('div', { class: 'page' }, [node('p', {}, [text('Waiting')])]));

    expect(result.differences).toEqual([
      { kind: 'text', where: 'div > div > p', server: 'Ready', client: 'Waiting' },
      { kind: 'element', where: 'div > div', server: 'aside', client: null },
    ]);
    container.remove();
  });

  it('takes the server\'s words out of a text the client draws with none, so the next ones stand alone (#2100)', () => {
    const container = served('<div class="page"><p>Last saved 10:42</p></div>');
    const renderer = new RenderManager();
    const page = (words: string) => node('div', { class: 'page' }, [node('p', {}, words ? [text(words)] : [])]);

    const result = renderer.hydrate(page(''), container);

    expect(result.differences).toEqual([{ kind: 'text', where: 'div > div > p', server: 'Last saved 10:42', client: '' }]);
    const line = container.querySelector('p')!;
    expect(line.textContent).toBe('');
    renderer.update(page('Saved'));
    expect(line.textContent).toBe('Saved');
    renderer.update(page(''));
    expect(line.textContent).toBe('');
    container.remove();
  });

  it('draws, keeps and changes the words an element built in C# says itself, before its children', () => {
    const container = served('<main><h1>About us</h1><p>We write <b>software</b></p></main>');
    const page = (title: string): HtmlNode =>
      node('main', {}, [
        { ...node('h1', {}), textContent: title },
        { ...node('p', {}, [node('b', {}, [text('software')])]), textContent: 'We write ' },
      ]);
    const renderer = new RenderManager();
    const [heading, bold] = [container.querySelector('h1')!, container.querySelector('b')!];

    expect(renderer.hydrate(page('About us'), container).differences).toEqual([]);
    expect(container.innerHTML).toBe('<main><h1>About us</h1><p>We write <b>software</b></p></main>');
    renderer.update(page('Our team'));
    expect(container.innerHTML).toBe('<main><h1>Our team</h1><p>We write <b>software</b></p></main>');
    expect(container.querySelector('h1')).toBe(heading);
    expect(container.querySelector('b')).toBe(bold);
    renderer.update(page(''));
    expect(heading.childNodes).toHaveLength(0);
    container.remove();

    const mounted = document.createElement('div');
    new Reconciler().reconcile(mounted, null, page('About us'));
    expect(mounted.innerHTML).toBe('<main><h1>About us</h1><p>We write <b>software</b></p></main>');
  });

  it('leaves the element that says its words as the app made it, which may read them again', () => {
    const kept: HtmlNode = { ...node('h1', {}), textContent: 'About us' };
    const page = (): HtmlNode => node('main', {}, [kept, node('p', {}, [text(kept.textContent!)])]);
    const renderer = new RenderManager();
    const container = document.createElement('div');

    renderer.mount(page(), container);
    renderer.update(page());

    expect(container.innerHTML).toBe('<main><h1>About us</h1><p>About us</p></main>');
    expect(kept.children).toEqual([]);
  });

  it('reads the words of its own and a text that follows as the one text the browser made of them', () => {
    const container = served('<main><p>Hello world</p></main>');
    const page = (who: string): HtmlNode => node('main', {}, [{ ...node('p', {}, [text(who)]), textContent: 'Hello ' }]);
    const line = container.querySelector('p')!;
    const renderer = new RenderManager();

    const { success, differences } = renderer.hydrate(page('world'), container);
    expect([success, differences]).toEqual([true, []]);
    renderer.update(page('Ana'));

    expect(container.querySelector('p')).toBe(line);
    expect(line.innerHTML).toBe('Hello Ana');
  });

  it('changes one element beside the words its parent says, and no other', () => {
    const drawn = node('b', {}, [text('software')]);
    const page: HtmlNode = { ...node('p', {}, [drawn, node('i', {}, [text('and docs')])]), textContent: 'We write ' };
    const container = document.createElement('div');
    const renderer = new RenderManager();
    renderer.mount(page, container);

    const next = node('b', {}, [text('games')]);
    expect(renderer.patch(drawn, next)).toBe(true);
    expect(container.innerHTML).toBe('<p>We write <b>games</b><i>and docs</i></p>');
    expect(renderer.patch(next, null)).toBe(true);
    expect(container.innerHTML).toBe('<p>We write <i>and docs</i></p>');
    expect(renderer.patch(page.children[1], node('i', {}, [text('and prose')]))).toBe(true);
    expect(container.innerHTML).toBe('<p>We write <i>and prose</i></p>');
  });

  it('draws the rows that take the place of its words, one with a key before one with none', () => {
    const list = (rest: Partial<HtmlNode>): HtmlNode => ({ ...node('ul', {}), ...rest });
    const rows = (more: string) => list({ children: [h('li', 'a', [text('A')]), node('p', {}, [text(more)])] });
    const container = document.createElement('div');
    const renderer = new RenderManager();
    renderer.mount(list({ textContent: 'Loading' }), container);

    renderer.update(rows('more'));
    expect(container.innerHTML).toBe('<ul><li>A</li><p>more</p></ul>');
    renderer.update(rows('no more'));
    expect(container.innerHTML).toBe('<ul><li>A</li><p>no more</p></ul>');
  });

  it("leaves the words a custom element's script wrote, and those a person typed in an editable one", () => {
    const container = served('<main><x-clock>10:42</x-clock><div contenteditable="true">Dear Ana</div></main>');
    const page = () => node('main', {}, [node('x-clock', {}), node('div', { contenteditable: 'true' })]);
    const renderer = new RenderManager();

    expect(renderer.hydrate(page(), container).success).toBe(true);
    renderer.update(page());

    expect(container.innerHTML).toBe('<main><x-clock>10:42</x-clock><div contenteditable="true">Dear Ana</div></main>');
    container.remove();
  });

  it('records nothing where the two agree, nor a framework marker, a field a person used or the classes in another order', () => {
    const container = served(
      '<div class="page" data-eq-island="a1"><input class="typed" value=""><span class="b a">x</span></div>',
    );
    container.querySelector<HTMLInputElement>('.typed')!.value = 'mine';

    const result = new Reconciler().hydrateRoot(
      container,
      node('div', { class: 'page', 'data-eq-table': '224' }, [
        node('input', { class: 'typed', value: 'draft' }),
        node('span', { class: 'a b' }, [text('x')]),
      ]),
    );

    expect(result.differences).toEqual([]);
    container.remove();
  });

  it("keeps a framework marker the server wrote that the client's tree does not name", () => {
    const container = served('<div class="page" data-eq-island="a1"><span>x</span></div>');

    new Reconciler().hydrateRoot(container, node('div', { class: 'page' }, [node('span', {}, [text('x')])]));

    expect(container.firstElementChild?.getAttribute('data-eq-island')).toBe('a1');
    container.remove();
  });

  it("writes the client's value of a framework marker both sides name", () => {
    const container = served('<div class="page" data-eq-island="server"><span>x</span></div>');

    new Reconciler().hydrateRoot(
      container,
      node('div', { class: 'page', 'data-eq-island': 'client' }, [node('span', {}, [text('x')])]),
    );

    expect(container.firstElementChild?.getAttribute('data-eq-island')).toBe('client');
    container.remove();
  });

  it('keeps what a person typed or ticked before the runtime loaded, and fills a field nobody used', () => {
    const container = served(
      '<div class="page"><input class="typed" value=""><input class="untouched" value="">' +
        '<input class="ticked" type="checkbox"></div>',
    );
    const typed = container.querySelector<HTMLInputElement>('.typed')!;
    const ticked = container.querySelector<HTMLInputElement>('.ticked')!;
    typed.value = 'what I wrote';
    ticked.checked = true;

    new Reconciler().hydrateRoot(
      container,
      node('div', { class: 'page' }, [
        node('input', { class: 'typed', value: 'draft' }),
        node('input', { class: 'untouched', value: 'draft' }),
        node('input', { class: 'ticked', type: 'checkbox' }),
      ]),
    );

    expect(typed.value).toBe('what I wrote');
    expect(ticked.checked).toBe(true);
    expect(container.querySelector<HTMLInputElement>('.untouched')!.value).toBe('draft');
    container.remove();
  });
});
