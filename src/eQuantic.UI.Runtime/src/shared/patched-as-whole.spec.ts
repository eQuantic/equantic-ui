/**
 * A component's `setState` lowers that component alone, and the page it leaves is the one a whole render draws, whatever
 * node stands around it (#3383). Every kind the vocabulary declares is here: what may hold a component goes around one
 * that draws one thing after another, and what holds none is named. A kind that is neither fails, so a new node comes
 * with its place in the suite.
 */

import { afterAll, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent, StatelessComponent } from '../core/component';
import { AnimatedBuilder } from './animated-builder-node';
import { CodeSurface } from './code-surface-node';
import { CodeEditorController } from './components/CodeEditorController';
import { SheetController } from './components/SheetController';
import { TableScroll } from './components/TableScroll';
import { UniformTableSpans } from './components/UniformTableSpans';
import { CustomMultiChildLayout, CustomSingleChildLayout } from './custom-layout-nodes';
import { Focus, FocusScope } from './focus-nodes';
import { Hero } from './hero-node';
import { LayoutBuilder } from './layout-builder-node';
import { MultiChildLayoutDelegate, SingleChildLayoutDelegate } from './layout-delegates';
import { Listener } from './listener-node';
import { Measured } from './measured-node';
import { NODE_KINDS, type NodeKind } from './node-kinds.generated';
import type { VisualNodeValue } from './nodes';
import { Overlay } from './overlay-nodes';
import { getPhotonTheme } from './photon-context';
import { RawGestureDetector } from './raw-gesture-detector-node';
import { SheetSurface } from './sheet-surface-node';
import { Sortable, SortableItem } from './sortable-nodes';
import { TableViewCell, TableViewport } from './table-nodes';
import { Size, SizeValue } from './value-types';
import * as V from './vocabulary';
import { DragItem, DropZone } from './zone-nodes';

type Around = (child: V.VisualChild) => unknown;
type Drawn = () => VisualNodeValue;

const nothing = (): void => {};
const node = (value: unknown): VisualNodeValue => value as VisualNodeValue;
const text = (says = 'Words'): V.VisualChild => new V.Text(says, 'body') as V.VisualChild;
const box = (child: V.VisualChild, style: object = {}): V.VisualChild => new V.Box(style as never, child) as V.VisualChild;
const lined = <T extends { add(child: V.VisualChild): unknown }>(line: T, ...children: unknown[]): V.VisualChild => {
  for (const child of children) line.add(child as V.VisualChild);
  return line as unknown as V.VisualChild;
};
const column = (...children: unknown[]) => lined(new V.Column(0), ...children);
const row = (...children: unknown[]) => lined(new V.Row(0), ...children);
const button = (says = 'Press', disabled = false): V.VisualChild =>
  new V.Pressable(text(says), nothing, undefined, undefined, disabled) as V.VisualChild;
const field = (): V.VisualChild => new V.TextEntry('', nothing, 'Name') as V.VisualChild;

/** What the component draws, one after another: every pair of neighbours is a change the nodes around it follow. */
const DRAWS = Object.entries({
  text: () => text(),
  button: () => button(),
  'text again': () => text(),
  field,
  'a button after a field': () => button(),
  'a press around a button': () => new V.Pressable(button('Held'), nothing),
  'two buttons': () => column(button('One'), button('Two')),
  'one button': () => button('One'),
  'a disabled button': () => button('Off', true),
  'text after a disabled button': () => text(),
  'a box that fills': () => box(text(), { width: SizeValue.fill, height: SizeValue.fill }),
  'text after a box that fills': () => text(),
  'a button in a node that draws no box': () => new V.InView(button('Seen'), nothing),
  'that button alone': () => button('Seen'),
  'a button as wide as its room': () => new V.Pressable(box(text('Wide'), { width: SizeValue.fill }), nothing),
  'a button again': () => button('Seen'),
  'a checkbox': () => new V.Pressable(text('Ticked'), nothing, undefined, true, false, null, 'checkbox'),
}) as [string, () => unknown][];

class Columns extends MultiChildLayoutDelegate {
  override layout(): Size {
    return new Size(10, 10);
  }
}
class Alone extends SingleChildLayoutDelegate {}

/** The nodes that may hold a component, each with the ways of holding one that decide something of their own. */
const AROUND: Partial<Record<NodeKind, Record<string, Around>>> = {
  adaptive: { 'an arm': (child) => new V.AdaptiveNode(child as never, text('medium') as never) },
  adjustable: {
    'a slider': (child) => new V.Adjustable(child as never, nothing, null, 'slider', null, 'horizontal', 'Volume'),
    'a tab list': (child) => new V.Adjustable(child as never, nothing, null, 'tablist', null, 'horizontal', 'Tabs'),
  },
  anchored: {
    'the anchor of a listbox': (child) => new V.Anchored(child, text('list'), 'bottomStart', null, null, true, nothing, false, false, 'listbox'),
    'the anchor of a menu': (child) => new V.Anchored(child, text('menu'), 'bottomStart', null, null, false, nothing, false, false, 'menu'),
    'the anchor of a tooltip': (child) => new V.Anchored(child, text('tip'), 'bottomStart', null, null, false, null, false, true, 'none', -1, true),
    'a listbox': (child) => new V.Anchored(button('open'), child, 'bottomStart', null, null, true, nothing, false, false, 'listbox'),
    'a tooltip': (child) => new V.Anchored(button('open'), child, 'bottomStart', null, null, false, null, false, true, 'none', -1, true),
  },
  animatedBuilder: { child: (child) => new AnimatedBuilder(1, () => child as never) },
  box: {
    child: (child) => box(child),
    'a least height': (child) => box(child, { minHeight: 200 }),
    'a greatest height': (child) => box(child, { maxHeight: SizeValue.fixed(200) }),
    'a fixed size': (child) => box(child, { width: SizeValue.fixed(200), height: SizeValue.fixed(200) }),
    'its parent\'s size': (child) => box(child, { width: SizeValue.fill, height: SizeValue.fill }),
  },
  codeSurface: { child: (child) => new CodeSurface(child, new CodeEditorController('x')) },
  column: {
    item: (child) => column(child, text('after')),
    'a stretched item': (child) => lined(new V.Column(0, 'start', 'stretch'), child, text('after')),
  },
  component: { child: (child) => new Holds(child) },
  contextTarget: { child: (child) => new V.ContextTarget(child, nothing) },
  control: { child: (child) => new V.Control(child as never) },
  customMultiChildLayout: { child: (child) => lined(new CustomMultiChildLayout(new Columns()), new V.LayoutId(0, child)) },
  customSingleChildLayout: { child: (child) => new CustomSingleChildLayout(new Alone(), child) },
  descriptionPart: { 'a field\'s': (child) => new V.Control(column(new V.DescriptionPart(child as never), field()) as never) },
  dragDismiss: { child: (child) => new V.DragDismiss(child, nothing) },
  dragItem: { child: (child) => new DragItem(child, 'item') },
  draggable: { child: (child) => new V.Draggable(child, nothing) },
  dropTarget: { child: (child) => new V.DropTarget(child, nothing) },
  dropZone: { child: (child) => new DropZone(child, 'zone', nothing) },
  excludeSemantics: { child: (child) => new V.ExcludeSemantics(child as never) },
  flexible: {
    'across a row': (child) => row(new V.Flexible(child), text('after')),
    'down a column': (child) => column(new V.Flexible(child), text('after')),
  },
  focus: {
    child: (child) => new Focus(child),
    'asking for the keyboard': (child) => new Focus(child, null, true),
  },
  focusScope: {
    child: (child) => new FocusScope(child),
    'asking for the keyboard': (child) => new FocusScope(child, null, true),
  },
  grid: { cell: (child) => lined(new V.Grid([V.GridTrack.flex(1)]), child, text('after')) },
  group: {
    child: (child) => new V.Group(child as never),
    named: (child) => new V.Group(child as never, { label: 'Group' }),
  },
  hero: { child: (child) => new Hero('hero', child as never) },
  hoverable: { child: (child) => new V.Hoverable(child, nothing) },
  inFlow: { child: (child) => new V.InFlow(child) },
  inherited: {
    'a theme': (child) => new V.Theme(getPhotonTheme(), child),
    'a direction': (child) => new V.Directionality('rightToLeft', child),
  },
  inView: { child: (child) => new V.InView(child, nothing) },
  labelPart: {
    'a field\'s': (child) => new V.Control(column(new V.LabelPart(child as never), field()) as never),
    'beside it': (child) => new V.Control(column(new V.LabelPart(text('Label') as never), child) as never),
  },
  layoutBuilder: { child: (child) => new LayoutBuilder(() => child as never) },
  layoutId: { child: (child) => lined(new CustomMultiChildLayout(new Columns()), new V.LayoutId(0, box(child))) },
  link: {
    child: (child) => new V.Link('/to', child),
    named: (child) => new V.Link('/to', child, 'Link'),
  },
  listener: { child: (child) => new Listener(child, { onPointerDown: nothing } as never) },
  liveRegion: { child: (child) => new V.LiveRegion(child as never) },
  loopMotion: { child: (child) => new V.LoopMotion(child, 'fade', 0, 1, 100) },
  measured: { child: (child) => new Measured(child, nothing) },
  mergeSemantics: {
    child: (child) => new V.MergeSemantics(child as never),
    'a heading': (child) => new V.MergeSemantics(child as never, 2),
    'a heading of several': (child) => new V.MergeSemantics(row(text('Title'), child) as never, 2),
  },
  navigable: {
    'a row': (child) => new V.Navigable(nothing, [row(child, text('b')) as never], 'Grid'),
    'the header': (child) => new V.Navigable(nothing, [row(child, text('b')) as never, row(text('c')) as never], 'Grid', 'grid', true),
  },
  opacityMask: { child: (child) => new V.OpacityMask(new V.LinearOpacityGradient(90, [new V.OpacityStop(0, 0), new V.OpacityStop(1, 1)]), child) },
  overlay: { child: (child) => new Overlay(child) },
  pinned: {
    child: (child) => new V.ScrollView(column(new V.Pinned(child, 0), text('after'))),
    floating: (child) => column(new V.Pinned(child, 0, { float: true }), text('after')),
  },
  positioned: { child: (child) => lined(new V.Stack(), text('under'), new V.Positioned(child, 0, 0)) },
  presence: { child: (child) => new V.Presence(child) },
  pressable: {
    child: (child) => new V.Pressable(child, nothing),
    named: (child) => new V.Pressable(child, nothing, 'Around'),
    disabled: (child) => new V.Pressable(child, nothing, 'Around', undefined, true),
    selected: (child) => new V.Pressable(child, nothing, 'Around', true),
    'around a node that draws no box': (child) => new V.Pressable(new V.InView(child, nothing), nothing),
    'disabled, around a node that draws no box': (child) =>
      new V.Pressable(new V.InView(child, nothing), nothing, 'Around', undefined, true),
  },
  progress: { child: (child) => new V.Progress(child as never, { label: 'Progress' }) },
  rawGestureDetector: { child: (child) => new RawGestureDetector(child, []) },
  row: {
    item: (child) => row(child, text('after')),
    'a stretched item': (child) => lined(new V.Row(0, 'start', 'stretch'), child, text('after')),
  },
  safeArea: { child: (child) => new V.SafeArea(child) },
  scrollView: {
    'down the page': (child) => new V.ScrollView(child),
    'across it': (child) => new V.ScrollView(child, 'horizontal'),
    'filling its viewport': (child) => new V.ScrollView(child, 'vertical', { fillsViewport: true } as never),
  },
  semantics: { child: (child) => new V.Semantics(child as never, { label: 'Named' }) },
  sheetSurface: { child: (child) => new SheetSurface(child, new SheetController(2, 2)) },
  shortcut: { child: (child) => new V.Shortcut(child, new V.KeyChord('Escape'), nothing) },
  simulated: { child: (child) => new V.Simulated(1, child) },
  sortable: { list: (child) => new Sortable(column(new SortableItem(child, 'one'), new SortableItem(text(), 'two')), 'list', nothing) },
  sortableItem: { child: (child) => new Sortable(box(new SortableItem(box(child), 'one') as never), 'list', nothing) },
  stack: { layer: (child) => lined(new V.Stack(), child, text('over')) },
  tableViewCell: { child: (child) => table(new TableViewCell(0, 0, box(child))) },
  tableViewport: { cell: (child) => table(new TableViewCell(0, 0, child)) },
};

/** The nodes no component stands in. */
const HOLDS_NONE: readonly NodeKind[] = [
  'cameraPreview', 'canvas', 'drawing', 'heroPicture', 'icon', 'image', 'spacer', 'spinner', 'text', 'textEntry', 'vector', 'webFrame',
];

function table(cell: TableViewCell): V.VisualChild {
  const view = new TableViewport(new UniformTableSpans(1, 28), new UniformTableSpans(1, 96), new TableScroll());
  view.add(cell);
  return view as unknown as V.VisualChild;
}

/** The component whose state picks what it draws: the one the page made first is the one it keeps. */
let inner: Draws | null = null;

class Draws extends StatefulComponent {
  at = 0;

  /** `through`: what it draws is drawn by a component it builds, so the two share one element. */
  constructor(private readonly through = false) {
    super();
    inner ??= this;
  }

  next(): void {
    this.setState(() => this.at++);
  }

  build(): VisualNodeValue {
    const drawn = DRAWS[this.at % DRAWS.length][1]();
    return node(this.through ? new Through(drawn) : drawn);
  }
}

class Through extends StatelessComponent {
  constructor(private readonly drawn: unknown) {
    super();
  }

  build(): VisualNodeValue {
    return node(this.drawn);
  }
}

class Holds extends StatefulComponent {
  constructor(private readonly child: V.VisualChild) {
    super();
  }

  build(): VisualNodeValue {
    return node(box(this.child));
  }
}

class Page extends StatefulComponent {
  constructor(private readonly tree: Drawn) {
    super();
  }

  build(): VisualNodeValue {
    return this.tree();
  }

  /** Draws the page whole, every position in it built again. */
  rebuild(): void {
    this._scheduleRender();
  }

  /** Builds the page's own tree again, over what stands in it. */
  again(): void {
    this.setState(() => {});
  }
}

/** A frame, and the one what it scheduled is drawn in. */
const drawn = () => new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

beforeAll(() => {
  // Thousands of frames, each as soon as the last one is over.
  vi.stubGlobal('requestAnimationFrame', (frame: FrameRequestCallback) => setImmediate(() => frame(performance.now())));
});
afterAll(() => vi.unstubAllGlobals());
beforeEach(() => {
  document.body.innerHTML = '';
  inner = null;
});

/** The changes after which the page a patch left, or one the component then stood in, is not the one a whole render draws. */
async function wronglyPatched(around: Around, through = false): Promise<string[]> {
  const host = document.createElement('div');
  document.body.appendChild(host);
  const held = new Draws(through) as unknown as V.VisualChild;
  const page = new Page(() => node(around(held)));
  page.mount(host);
  const after = async (change: () => void): Promise<string> => {
    change();
    await drawn();
    return host.innerHTML;
  };
  const wrong: string[] = [];
  for (let at = 1; at <= DRAWS.length; at++) {
    const patched = await after(() => inner!.next());
    const stood = await after(() => page.again());
    const whole = await after(() => page.rebuild());
    const change = `${DRAWS[at - 1][0]} → ${DRAWS[at % DRAWS.length][0]}`;
    if (patched !== whole) wrong.push(change);
    if (stood !== whole) wrong.push(`${change}, and the page around it built again`);
    // The next change finds a component that stood in the last render.
    if (at % 2 === 0) await after(() => page.again());
  }
  page.unmount();
  return wrong;
}

describe('a page patched where a component changed is the page a whole render draws (#3383)', () => {
  it('every kind of node is here, around a component or among those that hold none', () => {
    expect([...Object.keys(AROUND), ...HOLDS_NONE].sort()).toEqual([...NODE_KINDS].sort());
  });

  for (const [kind, ways] of Object.entries(AROUND))
    for (const [way, around] of Object.entries(ways!)) {
      it(`${kind}, ${way}`, async () => expect(await wronglyPatched(around)).toEqual([]));
      it(`${kind}, ${way}, around a box`, async () => expect(await wronglyPatched((child) => around(box(child)))).toEqual([]));
      it(`${kind}, ${way}, of a component another drew`, async () => expect(await wronglyPatched(around, true)).toEqual([]));
    }
});
