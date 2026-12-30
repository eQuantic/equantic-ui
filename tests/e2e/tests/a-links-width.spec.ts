import { expect, test } from '@playwright/test';
import { hydration, mounted, nextFrames, open } from '../support/pages';

// Firefox too: how wide a block that says `fit-content` is, in a box, a column, a grid and a share, is each engine's own (#3252).

/**
 * A link is as wide as what it holds, and answers the pointer over that alone, as on Photon (#3252), whose twin of this is
 * <c>ALinkIsAsWideAsWhatItHoldsTests</c>. An anchor is a block, so one in a box was as wide as the box: a link around a drawing 60
 * wide took the pointer over 240. What gives its items a width still gives it to a link, and what fills a link still fills it.
 *
 * jsdom lays nothing out, so this is the browser's own answer, of the runtime's own modules mounted in a page.
 */
test('a link is as wide as what it holds, unless what holds it gives it a width (#3252)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async () => {
    const { StatefulComponent, StatelessComponent, SizeValue, Box, BoxStyle, Row, Column, Grid, GridTrack, Flexible, Hoverable, Link, Pressable, Text } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const { fill, fixed } = { fill: SizeValue.fill, fixed: SizeValue.fixed };
    const box = (style: object, child: unknown = null) => new Box(new BoxStyle(style), child);
    const drawn = () => box({ width: fixed(60), height: fixed(24) });
    const holding = (node: { add(child: unknown): void }, ...children: unknown[]) => {
      for (const child of children) node.add(child);
      return node;
    };
    const row = (child: unknown = drawn(), size: object = {}) => holding(new Row(0, 'start', 'start', false, null, null, size), child);
    const column = (child: unknown) => holding(new Column(0, 'start', 'stretch', false, null, null, { width: fill }), child);
    const link = (child: unknown = row()) => new Link('#there', child);
    class Filling extends StatelessComponent {
      build() {
        return box({ width: fill, height: fixed(24) });
      }
    }
    const cases: Record<string, unknown> = {
      'in a box': box({}, link()),
      'in a box, through a wrapper': box({}, new Hoverable(link(), () => {})),
      'in a box, around a control': box({}, link(new Pressable(drawn(), () => {}, 'Press'))),
      'in a box, around what fills it': box({}, link(box({ width: fill, height: fixed(24) }))),
      'in a box, around a component that fills it': box({}, link(new Filling())),
      'in a box, around a line longer than it': box({}, link(new Text('A line of words far longer than the two hundred and forty it has', 'bodyM', null, 1))),
      'in a column': column(link()),
      'in a column, through a wrapper': column(new Hoverable(link(), () => {})),
      'in a column, around what states its width': column(link(drawn())),
      'in a share': row(new Flexible(link()), { width: fill }),
      'in a grid': holding(new Grid([GridTrack.flex(), GridTrack.flex()]), link()),
    };
    class Probe extends StatefulComponent {
      build() {
        return holding(new Column(0, 'start', 'stretch', false, null, null, { width: fill }), ...Object.values(cases));
      }
    }
    const host = document.createElement('div');
    host.id = 'link-probe';
    host.dataset.cases = JSON.stringify(Object.keys(cases));
    host.style.cssText = 'position: fixed; left: 0; top: 0; width: 240px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  });
  await nextFrames(page);

  const measured = await page.locator('#link-probe').evaluate((host) => {
    const names: string[] = JSON.parse(host.dataset.cases!);
    const links = [...host.querySelectorAll('a')];
    // Whether the pointer meets the link just inside its end, and just past it.
    const answers = (link: Element, across: number) => {
      const own = link.getBoundingClientRect();
      return link.contains(document.elementFromPoint(own.left + across, own.top + own.height / 2));
    };
    const cut = links[names.indexOf('in a box, around a line longer than it')].firstElementChild!;
    return {
      widths: Object.fromEntries(names.map((name, at) => [name, Math.round(links[at].getBoundingClientRect().width)])),
      inside: answers(links[0], 58),
      past: answers(links[0], 62),
      ellipsis: cut.scrollWidth > cut.clientWidth && getComputedStyle(cut).textOverflow === 'ellipsis',
    };
  });

  expect(measured).toEqual({
    widths: {
      'in a box': 60,
      'in a box, through a wrapper': 60,
      'in a box, around a control': 60,
      'in a box, around what fills it': 240,
      'in a box, around a component that fills it': 240,
      'in a box, around a line longer than it': 240,
      'in a column': 240,
      'in a column, through a wrapper': 240,
      'in a column, around what states its width': 60,
      'in a share': 240,
      'in a grid': 120,
    },
    inside: true,
    past: false,
    ellipsis: true,
  });
});
