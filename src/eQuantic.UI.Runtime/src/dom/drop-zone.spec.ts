/**
 * Items carried over an area and dropped wherever in it (#2117), driven as a mouse, a finger and a keyboard drive them:
 * through the lowering of real `DropZone` and `DragItem` nodes, so the controller's reports reach the callbacks a
 * component hands them. jsdom lays nothing out, so each zone and block is given the box a week's grid would draw, and
 * `elementsFromPoint` answers from those boxes.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { photonTheme } from '../shared/design-system.generated';
import { setPhotonTheme } from '../shared/photon-context';
import {
  Box,
  BoxStyle,
  Directionality,
  Positioned,
  Row,
  Stack,
  Text,
} from '../shared/vocabulary';
import { DragItem, DropZone } from '../shared/zone-nodes';
import type { TextDirectionValue } from '../shared/enums.generated';
import { Sortable, SortableItem } from '../shared/sortable-nodes';
import { Rect, Size, ZoneAnnouncements, type SortDrop, type ZoneDrop } from '../shared/value-types';
import { SdkStrings } from '../shared/components/SdkStrings';
import { SortPlacement$holdMs } from '../shared/components/SortPlacement$holdMs';
import { ZonePlacement$furthest } from '../shared/components/ZonePlacement$furthest';
import { ZonePlacement$keyStep } from '../shared/components/ZonePlacement$keyStep';
import { ZonePlacement$neighbour } from '../shared/components/ZonePlacement$neighbour';
import { ZonePlacement$place } from '../shared/components/ZonePlacement$place';
import { ZonePlacement$snap } from '../shared/components/ZonePlacement$snap';
import { resetDropZoneController } from './drop-zone';
import { resetSortableController } from './sortable';

setPhotonTheme(photonTheme);

const dropped: ZoneDrop[] = [];
const hovered: (ZoneDrop | null)[] = [];
let pressed: string[] = [];

/** The days of a week, each its own zone of one group, 100 wide and 480 tall, a step of 24 down (half an hour); the
 * dentist on Monday from 48 to 96, the gym on Wednesday; and a zone of another group. */
class Week extends StatefulComponent {
  /** Where a carried event would land, which a week that `rebuilds` paints, as an app does. */
  private landing: ZoneDrop | null = null;

  constructor(
    private readonly guard: ((drop: ZoneDrop) => boolean) | null = null,
    private readonly words: ZoneAnnouncements | null = SdkStrings.zones,
    private readonly describes: ((drop: ZoneDrop) => string) | null = (drop) =>
      `${drop.to} ${drop.position.y}`,
    private readonly rebuilds = false,
  ) {
    super();
  }

  private hover(drop: ZoneDrop | null): void {
    hovered.push(drop);
    if (this.rebuilds) this.setState(() => (this.landing = drop));
  }

  build(): Row {
    const row = new Row(0);
    const day = (id: string, events: string[], group = 'week'): DropZone => {
      const grid = new Stack();
      // The place a carried event would land, painted first, under the events, as the samples paint it.
      if (this.landing?.to === id)
        grid.add(
          new Positioned(
            new Box(new BoxStyle({ height: 48 })) as never,
            this.landing.position.y,
          ) as never,
        );
      for (const event of events)
        grid.add(
          new Positioned(
            new DragItem(new Text(event) as never, event) as never,
            48,
            null,
            null,
            0,
          ) as never,
        );
      return new DropZone(grid as never, id, (drop: ZoneDrop) => dropped.push(drop), this.words, {
        group,
        step: new Size(0, 24),
        label: id,
        onHovered: (drop: ZoneDrop | null) => this.hover(drop),
        accepts: this.guard,
        describes: this.describes,
      });
    };
    row.add(day('mon', ['dentist']) as never);
    row.add(day('tue', []) as never);
    row.add(day('wed', ['gym']) as never);
    row.add(day('other', [], 'else') as never);
    return row as never;
  }
}

/** A board 400 by 800 with no steps, and a card 200 by 420 on it (#2832). */
class Board extends StatefulComponent {
  constructor(private readonly guard: (drop: ZoneDrop) => boolean) {
    super();
  }

  build(): never {
    const held = new Stack();
    held.add(new Positioned(new DragItem(new Text('Card') as never, 'card') as never, 0, null, null, 0) as never);
    return new DropZone(held as never, 'board', (drop: ZoneDrop) => dropped.push(drop), null, {
      accepts: this.guard,
      onHovered: (drop: ZoneDrop | null) => hovered.push(drop),
    }) as never;
  }
}

/** One day shown at a time in one zone, whose id is the day's: an app that turns the page under a carried event. Its guard
 * takes nothing on the second day. */
class Pager extends StatefulComponent {
  readonly heard: string[] = [];
  private day = 1;

  constructor(private readonly list = false) {
    super();
  }

  turn(): void {
    this.setState(() => (this.day += 1));
  }

  build(): never {
    const text = new Text('dentist') as never;
    const held = new Stack();
    held.add(
      new Positioned((this.list ? new SortableItem(text, 'dentist') : new DragItem(text, 'dentist')) as never, 48, null, null, 0) as never,
    );
    const dropped = (drop: ZoneDrop | SortDrop) => void this.heard.push(`dropped ${drop.to}`);
    const says = {
      group: 'week',
      accepts: (drop: ZoneDrop | SortDrop) => {
        this.heard.push(`asked ${drop.to}`);
        return drop.to !== 'day2';
      },
      onHovered: (drop: ZoneDrop | SortDrop | null) => void this.heard.push(drop === null ? 'left' : `hovered ${drop.to}`),
    };
    const id = `day${this.day}`;
    return (
      this.list
        ? Object.assign(new Sortable(held as never, id, dropped), says)
        : new DropZone(held as never, id, dropped, null, { ...says, step: new Size(0, 24) })
    ) as never;
  }
}

const last = <T>(values: T[]): T | undefined => values[values.length - 1];

type Drawn = { left: number; top: number; width: number; height: number };
const boxes = new Map<Element, Drawn>();

function give(element: Element, box: Drawn): void {
  boxes.set(element, box);
  (element as HTMLElement).getBoundingClientRect = () =>
    ({
      ...box,
      right: box.left + box.width,
      bottom: box.top + box.height,
      x: box.left,
      y: box.top,
      toJSON: () => box,
    }) as DOMRect;
}

/** Each zone, or list, a column 100 wide from the reading start, each block 48 tall at 48 down its zone, as wide as its zone. */
function mount(component: StatefulComponent, rtl = false): HTMLElement {
  const container = document.createElement('div');
  document.body.appendChild(container);
  component.mount(container);
  const zones = Array.from(container.querySelectorAll('[data-eq-zone], [data-eq-sort]'));
  zones.forEach((zone, column) => {
    const left = rtl ? (zones.length - 1 - column) * 100 : column * 100;
    give(zone, { left, top: 0, width: 100, height: 480 });
    for (const block of Array.from(zone.querySelectorAll('[data-eq-zone-item], [data-eq-sort-item]')))
      give(block, { left, top: 48, width: 100, height: 48 });
  });
  // Innermost first, as the browser answers.
  (
    document as unknown as { elementsFromPoint: (x: number, y: number) => Element[] }
  ).elementsFromPoint = (x, y) =>
    Array.from(boxes.entries())
      .filter(([, b]) => x >= b.left && x < b.left + b.width && y >= b.top && y < b.top + b.height)
      .map(([element]) => element)
      .sort((p, q) => (p.contains(q) ? 1 : q.contains(p) ? -1 : 0));
  return container;
}

const block = (container: HTMLElement, id: string) =>
  container.querySelector(`[data-eq-zone-item="${id}"]`) as HTMLElement;

function pointer(
  target: EventTarget,
  type: string,
  x: number,
  y: number,
  pointerType = 'mouse',
): PointerEvent {
  const event = new PointerEvent(type, {
    clientX: x,
    clientY: y,
    bubbles: true,
    cancelable: true,
    pointerType,
    button: 0,
  });
  target.dispatchEvent(event);
  return event;
}

/** Presses the dentist 10 in and 12 down, and carries it along `path`. */
function carry(container: HTMLElement, path: [number, number][], release = true): void {
  pointer(block(container, 'dentist'), 'pointerdown', 10, 60);
  for (const [x, y] of path) pointer(document, 'pointermove', x, y);
  if (release) pointer(document, 'pointerup', path[path.length - 1][0], path[path.length - 1][1]);
}

const place = (drop: ZoneDrop | null | undefined) =>
  drop ? [drop.item, drop.from, drop.to, drop.position.x, drop.position.y] : null;

describe('ZonePlacement, the twin both targets run (#2117)', () => {
  it('snaps a place to the steps and keeps it inside the zone, the last step that fits at the far edge', () => {
    expect(ZonePlacement$snap(98, 480, 48, 24)).toBe(96);
    expect(ZonePlacement$snap(110, 480, 48, 24)).toBe(120);
    expect(ZonePlacement$snap(-30, 480, 48, 24)).toBe(0);
    expect(ZonePlacement$furthest(470, 48, 24)).toBe(408);
    expect(ZonePlacement$snap(900, 470, 48, 24)).toBe(408);
    // An axis without a step takes whole pixels.
    expect(ZonePlacement$snap(40.4, 300, 100, 0)).toBe(40);
    const at = ZonePlacement$place(
      140,
      98,
      new Size(100, 48),
      new Size(300, 480),
      new Size(100, 24),
    );
    expect([at.x, at.y]).toEqual([100, 96]);
  });

  it('moves a key one step, and answers null past the edge or on an axis without a step', () => {
    expect(ZonePlacement$keyStep(48, 1, 480, 48, 24)).toBe(72);
    expect(ZonePlacement$keyStep(0, -1, 480, 48, 24)).toBeNull();
    expect(ZonePlacement$keyStep(432, 1, 480, 48, 24)).toBeNull();
    expect(ZonePlacement$keyStep(10, 1, 480, 48, 0)).toBeNull();
    // A start between two steps moves to the next one.
    expect(ZonePlacement$keyStep(50, 1, 480, 48, 24)).toBe(72);
  });

  it('takes the nearest zone that way, preferring one in line', () => {
    const days = [new Rect(0, 0, 100, 480), new Rect(100, 0, 100, 480), new Rect(200, 0, 100, 480)];
    expect(ZonePlacement$neighbour(days, 0, 1, 0)).toBe(1);
    expect(ZonePlacement$neighbour(days, 1, -1, 0)).toBe(0);
    expect(ZonePlacement$neighbour(days, 2, 1, 0)).toBe(-1);
    expect(ZonePlacement$neighbour(days, 0, 0, 1)).toBe(-1);
    // A second week below: across stays on the same week before it drops to the next.
    const weeks = [...days, new Rect(0, 500, 100, 480)];
    expect(ZonePlacement$neighbour(weeks, 0, 1, 0)).toBe(1);
    expect(ZonePlacement$neighbour(weeks, 0, 0, 1)).toBe(3);
  });
});

describe('items carried over a zone', () => {
  beforeEach(() => {
    vi.stubGlobal('requestAnimationFrame', () => 0);
    vi.stubGlobal('cancelAnimationFrame', () => undefined);
  });

  afterEach(async () => {
    vi.useRealTimers();
    // A carry's swallowed click is waited for for 50 ms: the next case's first click is not its.
    await new Promise((resolve) => setTimeout(resolve, 60));
    resetDropZoneController();
    resetSortableController();
    vi.unstubAllGlobals();
    document.body.innerHTML = '';
    boxes.clear();
    dropped.length = 0;
    hovered.length = 0;
    pressed = [];
  });

  it('moves an event later the same day, its top where its top was carried, snapped to the half hour', () => {
    const container = mount(new Week());
    // Pressed 12 below its top, carried until the pointer is at 110: its top at 98, the nearest step 96.
    carry(container, [
      [10, 66],
      [10, 110],
    ]);
    expect(dropped).toHaveLength(1);
    expect(place(dropped[0])).toEqual(['dentist', 'mon', 'mon', 0, 96]);
    expect([dropped[0].pointer.x, dropped[0].pointer.y]).toEqual([10, 110]);
    expect(block(container, 'dentist').style.opacity).toBe('');
    expect(document.querySelectorAll('[aria-hidden="true"][style*="fixed"]')).toHaveLength(0);
  });

  it('moves an event to another day of its group, kept inside the column, and offers no place to a zone of another', () => {
    const container = mount(new Week());
    carry(container, [
      [20, 66],
      [350, 110],
    ]);
    expect(dropped).toHaveLength(0);
    carry(container, [
      [20, 66],
      [150, 110],
    ]);
    expect(place(dropped[0])).toEqual(['dentist', 'mon', 'tue', 0, 96]);
    expect(dropped[0].pointer.x).toBe(50);
  });

  it('reports a place each time its step changes and not on every pixel, then null when the carry ends', () => {
    const container = mount(new Week());
    carry(
      container,
      [
        [10, 66],
        [10, 110],
        [10, 112],
        [10, 115],
      ],
      false,
    );
    const reports = hovered.filter((drop) => drop !== null).map((drop) => drop!.position.y);
    expect(reports).toEqual([48, 96]);
    pointer(document, 'pointermove', 10, 125);
    expect(last(hovered)?.position.y).toBe(120);
    pointer(document, 'pointerup', 10, 125);
    expect(last(hovered)).toBeNull();
    expect(dropped[0].position.y).toBe(120);
  });

  it('keeps the carried event dimmed while the app builds again at each place it is told of', async () => {
    const container = mount(new Week(null, SdkStrings.zones, null, true));
    carry(
      container,
      [
        [10, 66],
        [10, 110],
      ],
      false,
    );
    // The build each report asks for: the backstop the render scheduler keeps when no frame comes.
    await new Promise((resolve) => setTimeout(resolve, 150));
    const dentist = block(container, 'dentist');
    expect(container.querySelectorAll('[data-eq-zone-item]').length).toBe(2);
    expect(dentist.style.opacity).toBe('0.4');
    expect(dentist.hasAttribute('data-eq-zone-lifted')).toBe(true);
    pointer(document, 'pointerup', 10, 110);
    expect(dentist.style.opacity).toBe('');
    expect(dentist.hasAttribute('data-eq-zone-lifted')).toBe(false);
  });

  it("takes items in a zone drawn as a disabled item's own element, the item's off being its own mark", () => {
    class Shared extends StatefulComponent {
      build(): Row {
        const row = new Row(0);
        const mon = new Stack();
        mon.add(
          new Positioned(new DragItem(new Text('dentist') as never, 'dentist') as never, 48, null, null, 0) as never,
        );
        row.add(
          new DropZone(mon as never, 'mon', (drop: ZoneDrop) => dropped.push(drop), null, { group: 'week' }) as never,
        );
        // Neither node draws an element of its own: the zone marks the element its disabled item draws.
        row.add(
          new DropZone(
            new DragItem(new Text('lid') as never, 'lid', { enabled: false }) as never,
            'tue',
            (drop: ZoneDrop) => dropped.push(drop),
            null,
            { group: 'week' },
          ) as never,
        );
        return row as never;
      }
    }
    const container = mount(new Shared());
    const lid = block(container, 'lid');
    expect(lid.hasAttribute('data-eq-zone-item-off')).toBe(true);
    expect(lid.hasAttribute('data-eq-zone-off')).toBe(false);
    carry(container, [
      [20, 60],
      [150, 60],
    ]);
    expect(dropped.map((drop) => drop.to)).toEqual(['tue']);
  });

  it('keeps a place inside its zone at its far edge', () => {
    const container = mount(new Week());
    carry(container, [
      [10, 66],
      [10, 479],
    ]);
    expect(dropped[0].position.y).toBe(432);
  });

  it("asks about an event held at its day's edge, and reports it, again at each step its pointer goes on", () => {
    const asked: ZoneDrop[] = [];
    const container = mount(new Week((drop) => asked.push(drop) > 0));
    // Its top held at 432, the last half hour that fits, from the pointer at 444: a step further is another place.
    carry(
      container,
      [
        [10, 66],
        [10, 444],
        [10, 446],
        [10, 470],
        [60, 471],
      ],
      false,
    );
    const places = [
      [48, 60],
      [432, 444],
      [432, 470],
    ];
    expect(hovered.map((drop) => [drop?.position.y, drop?.pointer.y])).toEqual(places);
    // Once per half hour, and not again for a pointer that goes across the day.
    expect(asked).toHaveLength(3);
  });

  it('asks about a tall card held at the edge of a board without steps where its pointer went', () => {
    const container = mount(new Board((drop) => drop.pointer.y < 700));
    give(container.querySelector('[data-eq-zone]')!, { left: 0, top: 0, width: 400, height: 800 });
    const card = block(container, 'card');
    give(card, { left: 0, top: 0, width: 200, height: 420 });

    pointer(card, 'pointerdown', 20, 20);
    for (const y of [40, 400, 520, 640]) pointer(document, 'pointermove', 20, y);
    expect(place(last(hovered))).toEqual(['card', 'board', 'board', 0, 380]);
    expect(last(hovered)?.pointer.y).toBe(640);

    pointer(document, 'pointermove', 20, 720);
    pointer(document, 'pointerup', 20, 720);
    expect(dropped).toHaveLength(0);
  });

  it("offers no place the zone's guard refuses, and drops nothing there", () => {
    const container = mount(new Week((drop) => drop.to !== 'wed'));
    carry(
      container,
      [
        [10, 66],
        [150, 110],
      ],
      false,
    );
    expect(last(hovered)?.to).toBe('tue');
    pointer(document, 'pointermove', 250, 110);
    expect(last(hovered)).toBeNull();
    pointer(document, 'pointerup', 250, 110);
    expect(dropped).toHaveLength(0);
  });

  it.each([
    [false, 1, ['asked day2', 'left']],
    [false, 2, ['asked day3', 'hovered day3', 'left', 'dropped day3']],
    [true, 1, ['asked day2', 'left']],
    [true, 2, ['asked day3', 'hovered day3', 'left', 'dropped day3']],
  ])('asks the guard of a zone or a list (%s) given another id where it stands, after %i turns', async (list, turns, expected) => {
    const pager = new Pager(list);
    const container = mount(pager);
    const mark = list ? 'data-eq-sort' : 'data-eq-zone';
    pointer(container.querySelector(`[${mark}-item="dentist"]`)!, 'pointerdown', 10, 66);
    pointer(document, 'pointermove', 10, 200);
    pager.heard.length = 0;
    for (let turn = 0; turn < turns; turn++) pager.turn();
    await vi.waitFor(() => expect(container.querySelector(`[${mark}-id="day${turns + 1}"]`)).not.toBeNull());

    pointer(document, 'pointermove', 11, 201);
    pointer(document, 'pointerup', 11, 201);

    expect(pager.heard).toEqual(expected);
  });

  it('dims the item under a copy that follows, which is no zone and no item of its own, and Escape puts it back', () => {
    const container = mount(new Week());
    const dentist = block(container, 'dentist');
    pointer(dentist, 'pointerdown', 10, 60);
    pointer(document, 'pointermove', 10, 70);
    expect(dentist.style.opacity).toBe('0.4');
    expect(dentist.hasAttribute('data-eq-zone-lifted')).toBe(true);
    const copy = document.body.lastElementChild as HTMLElement;
    expect(copy.style.position).toBe('fixed');
    expect(copy.getAttribute('aria-hidden')).toBe('true');
    expect(copy.querySelector('[data-eq-zone-item]')).toBeNull();
    expect(copy.hasAttribute('data-eq-zone-item')).toBe(false);
    document.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true }),
    );
    expect(dentist.style.opacity).toBe('');
    expect(last(hovered)).toBeNull();
    pointer(document, 'pointerup', 10, 110);
    expect(dropped).toHaveLength(0);
  });

  it('leaves a press that does not travel to the block, so a link still opens, and swallows the click a carry ends in', () => {
    const container = mount(new Week());
    const dentist = block(container, 'dentist');
    dentist.addEventListener('click', () => pressed.push('dentist'));
    pointer(dentist, 'pointerdown', 10, 60);
    pointer(document, 'pointermove', 12, 61);
    pointer(document, 'pointerup', 12, 61);
    dentist.click();
    expect(pressed).toEqual(['dentist']);
    expect(hovered).toHaveLength(0);
    carry(container, [
      [10, 66],
      [10, 110],
    ]);
    dentist.click();
    expect(pressed).toEqual(['dentist']);
  });

  it('waits for a finger to hold still, and lets a swipe scroll', () => {
    vi.useFakeTimers();
    const container = mount(new Week());
    const dentist = block(container, 'dentist');
    // A finger that travels first is scrolling the week.
    pointer(dentist, 'pointerdown', 10, 60, 'touch');
    pointer(document, 'pointermove', 10, 100, 'touch');
    vi.advanceTimersByTime(SortPlacement$holdMs + 10);
    pointer(document, 'pointerup', 10, 100, 'touch');
    expect(hovered).toHaveLength(0);
    // A finger that holds still picks the event up, and carries it.
    pointer(dentist, 'pointerdown', 10, 60, 'touch');
    vi.advanceTimersByTime(SortPlacement$holdMs + 10);
    expect(dentist.style.opacity).toBe('0.4');
    pointer(document, 'pointermove', 150, 110, 'touch');
    pointer(document, 'pointerup', 150, 110, 'touch');
    expect(place(dropped[0])).toEqual(['dentist', 'mon', 'tue', 0, 96]);
  });

  describe('by the keyboard', () => {
    const press = (key: string): KeyboardEvent => {
      const event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true });
      (document.activeElement ?? document.body).dispatchEvent(event);
      return event;
    };
    const said = (): string =>
      document.querySelector('[data-eq-sort-announcer]')?.textContent ?? '';

    it("picks an event up with Space, moves it by the steps down and to the next day across, and drops it with Enter, saying each step in the app's words", () => {
      const container = mount(new Week());
      const dentist = block(container, 'dentist');
      expect(dentist.getAttribute('tabindex')).toBe('0');
      dentist.focus();
      expect(dentist.getAttribute('aria-describedby')).toContain('eq-zone-instructions');

      const lift = press(' ');
      expect(lift.defaultPrevented).toBe(true);
      expect(said()).toBe('Picked up dentist, mon 48.');
      expect(dentist.style.opacity).toBe('0.4');
      press('ArrowDown');
      expect(said()).toBe('dentist, mon 72.');
      expect(place(last(hovered))).toEqual(['dentist', 'mon', 'mon', 0, 72]);
      press('ArrowRight');
      expect(said()).toBe('dentist, tue 72.');
      press('Enter');
      expect(dropped).toHaveLength(1);
      expect(place(dropped[0])).toEqual(['dentist', 'mon', 'tue', 0, 72]);
      expect([dropped[0].pointer.x, dropped[0].pointer.y]).toEqual([50, 96]);
      expect(said()).toBe('Dropped dentist, tue 72.');
      expect(dentist.style.opacity).toBe('');
    });

    it('speaks through a region the page holds, empty, before the event is picked up', () => {
      // #2841: the region came with its first words, and a reader says none of a region it did not know.
      const container = mount(new Week());
      block(container, 'dentist').focus();
      const region = document.querySelector('[data-eq-sort-announcer]');
      expect(region?.textContent, 'in the page and empty').toBe('');
      press(' ');
      expect(said()).toBe('Picked up dentist, mon 48.');
      expect(document.querySelector('[data-eq-sort-announcer]')).toBe(region);
    });

    it('puts the event back on Escape, and on Tab, which goes on', () => {
      const container = mount(new Week());
      block(container, 'dentist').focus();
      press(' ');
      press('ArrowDown');
      press('Escape');
      expect(dropped).toHaveLength(0);
      expect(last(hovered)).toBeNull();
      expect(said()).toBe('Put dentist back where it was.');

      press(' ');
      const tab = press('Tab');
      expect(tab.defaultPrevented).toBe(false);
      expect(dropped).toHaveLength(0);
    });

    it('passes over a day the guard refuses, as a pointer does', () => {
      const container = mount(new Week((drop) => drop.to !== 'tue'));
      block(container, 'dentist').focus();
      press(' ');
      press('ArrowRight');
      expect(said()).toBe('dentist, wed 48.');
      expect(last(hovered)?.to).toBe('wed');
    });

    it('stays, saying the first refused place, when every place that way is refused', () => {
      const closed = mount(new Week((drop) => drop.to === 'mon'));
      block(closed, 'dentist').focus();
      press(' ');
      press('ArrowRight');
      expect(said()).toBe('dentist cannot go to tue 48.');
      press('Enter');
      expect(dropped[0].to).toBe('mon');
    });

    it('says where the event stands at an edge with nowhere to go, and names a place by the zone when the app describes none', () => {
      const container = mount(new Week(null, SdkStrings.zones, null));
      block(container, 'dentist').focus();
      press(' ');
      expect(said()).toBe('Picked up dentist, mon.');
      press('ArrowLeft');
      expect(said()).toBe('dentist, mon.');
    });

    it('holds off the release of the Space that picked an event up and of the one that dropped it, and leaves the next Space to its button, after Enter and Escape too', () => {
      const release = (): KeyboardEvent => {
        const event = new KeyboardEvent('keyup', { key: ' ', bubbles: true, cancelable: true });
        (document.activeElement ?? document.body).dispatchEvent(event);
        return event;
      };
      const container = mount(new Week());
      block(container, 'dentist').focus();
      press(' ');
      expect(release().defaultPrevented).toBe(true);
      press(' ');
      expect(dropped).toHaveLength(1);
      expect(release().defaultPrevented).toBe(true);
      expect(release().defaultPrevented).toBe(false);

      press(' ');
      release();
      press('Enter');
      expect(release().defaultPrevented).toBe(false);

      press(' ');
      release();
      press('Escape');
      expect(release().defaultPrevented).toBe(false);
    });

    it('names no keys on an event of a zone that is off, which takes no carry', () => {
      class Off extends StatefulComponent {
        build(): Row {
          const row = new Row(0);
          const grid = new Stack();
          grid.add(
            new Positioned(new DragItem(new Text('dentist') as never, 'dentist') as never, 48, null, null, 0) as never,
          );
          row.add(
            new DropZone(grid as never, 'mon', (drop: ZoneDrop) => dropped.push(drop), SdkStrings.zones, {
              enabled: false,
            }) as never,
          );
          return row as never;
        }
      }
      const container = mount(new Off());
      const dentist = block(container, 'dentist');
      dentist.focus();
      expect(dentist.getAttribute('aria-describedby') ?? '').not.toContain('eq-zone-instructions');
      expect(press(' ').defaultPrevented).toBe(false);
    });

    it('says nothing with no words', () => {
      const container = mount(new Week(null, null));
      block(container, 'dentist').focus();
      press(' ');
      press('ArrowDown');
      press('Enter');
      expect(said()).toBe('');
      expect(dropped[0].position.y).toBe(72);
    });
  });

  describe('in the reading order (rtl)', () => {
    class Reading extends StatefulComponent {
      constructor(
        private readonly direction: TextDirectionValue,
        private readonly inner: { build(): unknown },
      ) {
        super();
      }

      build(): never {
        return new Directionality(this.direction, this.inner.build() as never) as never;
      }
    }

    it("measures a place from the zone's right edge, and swaps the arrows across", () => {
      const week = new Week();
      // Monday is the rightmost column under rtl: 300 to 400.
      const container = mount(new Reading('rightToLeft', week), true);
      pointer(block(container, 'dentist'), 'pointerdown', 390, 60);
      pointer(document, 'pointermove', 380, 66);
      pointer(document, 'pointermove', 380, 110);
      expect(last(hovered)?.pointer.x).toBe(20);
      pointer(document, 'pointerup', 380, 110);
      expect(place(dropped[0])).toEqual(['dentist', 'mon', 'mon', 0, 96]);

      block(container, 'dentist').focus();
      const say = (): string =>
        document.querySelector('[data-eq-sort-announcer]')?.textContent ?? '';
      document.activeElement!.dispatchEvent(
        new KeyboardEvent('keydown', { key: ' ', bubbles: true, cancelable: true }),
      );
      // Toward the reading end is leftwards: Tuesday.
      document.activeElement!.dispatchEvent(
        new KeyboardEvent('keydown', { key: 'ArrowLeft', bubbles: true, cancelable: true }),
      );
      expect(say()).toBe('dentist, tue 48.');
    });
  });
});
