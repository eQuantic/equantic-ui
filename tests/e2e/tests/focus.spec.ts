import { test, expect, type Page } from '@playwright/test';
import { mounted, settled } from '../support/pages';

/**
 * The keyboard focus moved from code, and one walk for Tab (#1897), and by direction (#1898).
 *
 * The dashboard's `/focus` screen holds a search field in a `Focus` with a node of its own, a `FocusScope` of results
 * whose edge goes on in the page, each result in a `Focus` with its own node, and a "Start over" button after them.
 * Enter in the field asks the first result shown for the keyboard, the arrows call the focused result's `NextFocus()`
 * and `PreviousFocus()`, and Escape gives the field the keyboard back; the line under the heading follows each
 * `Focus`'s `onFocusChange`. Under them a keypad's arrows call the focused key's `FocusInDirection`, which the manager
 * decides from where each key is drawn. Photon drives the same screen, compiled from the same file, with the same keys
 * (`FocusNodeHostTests`).
 *
 * The second half measures the claim the driver rests on: the order the one `FocusManager` walks is the browser's
 * own. The driver's Tab is switched off by stopping the key at the document, before it reaches the window where the
 * driver listens, without preventing it, so the browser's own Tab runs; then the same walk with the driver on is the
 * order `Traverse` answers. Any difference fails, and is cured by widening the driver's selector
 * (`dom/focusables.ts`), never the comparison.
 */
// Firefox too: the order the walk is compared with is the engine's own, and the two stop at different scrollers (#2823).

async function open(page: Page, route: string): Promise<void> {
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.goto(route);
  await settled(page);
}

const keyboardLine = (page: Page) => page.getByRole('group', { name: 'Keyboard', exact: true });
const result = (page: Page, city: string) =>
  page.getByRole('group', { name: 'Results', exact: true }).getByRole('button', { name: city, exact: true });
const field = (page: Page) => page.getByRole('textbox', { name: 'Search a city' });
const startOver = (page: Page) => page.getByRole('button', { name: 'Start over', exact: true });
const key = (page: Page, name: string) =>
  page.getByRole('group', { name: 'Keypad', exact: true }).getByRole('button', { name, exact: true });
const typed = (page: Page) => page.getByRole('group', { name: 'Typed', exact: true });

test.describe('The dashboard\'s Focus screen', () => {
  test('Enter opens the results, the arrows walk them and on past the last, Escape goes back', async ({ page }) => {
    await open(page, '/focus');
    await expect(keyboardLine(page)).toHaveText('Nothing here has the keyboard.');

    await field(page).click();
    await expect(keyboardLine(page)).toHaveText('The keyboard is on the search field.');
    await page.keyboard.type('r');
    await expect(result(page, 'Lisbon')).toHaveCount(0);

    await page.keyboard.press('Enter');
    // The first city the search shows, not the first city.
    await expect(result(page, 'Madrid')).toBeFocused();
    await expect(keyboardLine(page)).toHaveText('The keyboard is on Madrid.');

    await page.keyboard.press('ArrowDown');
    await expect(result(page, 'Paris')).toBeFocused();
    await page.keyboard.press('ArrowDown');
    await expect(result(page, 'Rome')).toBeFocused();
    await expect(keyboardLine(page)).toHaveText('The keyboard is on Rome.');
    // Past the last result the scope hands the walk back to the page, as Tab does.
    await page.keyboard.press('ArrowDown');
    await expect(startOver(page)).toBeFocused();
    await expect(keyboardLine(page)).toHaveText('The keyboard is on Start over.');

    await page.keyboard.press('Shift+Tab');
    await expect(result(page, 'Rome')).toBeFocused();
    await page.keyboard.press('ArrowUp');
    await expect(result(page, 'Paris')).toBeFocused();

    await page.keyboard.press('Escape');
    await expect(field(page)).toBeFocused();
    await expect(keyboardLine(page)).toHaveText('The keyboard is on the search field.');
  });

  test('arrows pressed without waiting land where as many Tabs land, and past the last result too', async ({ page }) => {
    const landed: Record<string, string> = {};
    for (const key of ['ArrowDown', 'Tab']) {
      await open(page, '/focus');
      await field(page).click();
      await page.keyboard.press('Enter');
      await expect(result(page, 'Lisbon'), 'with nothing typed the first city takes the keyboard').toBeFocused();
      // Four keys before one write: an arrow asks the node that has the keyboard, and a request lands after the next
      // write, so the second arrow is asked before the first one landed. Sent in one task, so no write falls between
      // them whatever the machine's load: pressed one by one from here, a write slipped between them under load and
      // the old rule passed one run in three.
      await page.evaluate((name) => {
        for (let press = 0; press < 4; press++) {
          (document.activeElement ?? document.body).dispatchEvent(
            new KeyboardEvent('keydown', { key: name, code: name, bubbles: true, cancelable: true }),
          );
        }
      }, key);
      await expect(result(page, 'Vienna'), `four ${key}s from Lisbon`).toBeFocused();
      await page.keyboard.press(key);
      await expect(result(page, 'Vienna')).not.toBeFocused();
      landed[key] = await page.evaluate(() => document.activeElement?.textContent?.trim() ?? '');
    }
    expect(landed).toEqual({ ArrowDown: 'Start over', Tab: 'Start over' });
  });

  test('the keypad\'s arrows move the keyboard to the nearest key that way, and Up retraces Down', async ({ page }) => {
    await open(page, '/focus');
    await key(page, '0').click();
    await expect(typed(page)).toHaveText('Typed: 0');

    await page.keyboard.press('ArrowUp');
    // Nothing to retrace: the key nearest above the 0's centre.
    await expect(key(page, '8')).toBeFocused();
    await page.keyboard.press('ArrowLeft');
    await expect(key(page, '7')).toBeFocused();
    // The 0 lies under the 7, where Tab's order goes on to the 8.
    await page.keyboard.press('ArrowDown');
    await expect(key(page, '0')).toBeFocused();
    // Up after Down takes the same path back, where the search alone picks the 8.
    await page.keyboard.press('ArrowUp');
    await expect(key(page, '7')).toBeFocused();
    await page.keyboard.press('ArrowUp');
    await expect(key(page, '4')).toBeFocused();
    await page.keyboard.press('ArrowRight');
    await expect(key(page, '5')).toBeFocused();
    await page.keyboard.press('ArrowRight');
    await expect(key(page, '6')).toBeFocused();
    // The keypad's scope keeps the keyboard at its edge, its directional edge being Stop.
    await page.keyboard.press('ArrowRight');
    await expect(key(page, '6')).toBeFocused();
    await expect(keyboardLine(page)).toHaveText('The keyboard is on the key 6.');

    await page.keyboard.press('Enter');
    await expect(typed(page), 'the key the arrows reached is the one Enter presses').toHaveText('Typed: 06');

    // Back from the 6, past the 1: Tab leaves the keypad at its edge rather than wrapping inside it.
    for (let press = 0; press < 5; press++) await page.keyboard.press('Shift+Tab');
    await expect(key(page, '1')).toBeFocused();
    await page.keyboard.press('Shift+Tab');
    await expect(startOver(page), 'the keypad hands Tab back to the page').toBeFocused();
  });
});

test.describe('The first Tab goes from where the person is', () => {
  /**
   * Raw markup after the app, as an escape hatch writes it: a paragraph, then a control inside a `Focus` host that skips
   * traversal, then a control the walk lands on. The host answers the driver as the lowering's own does (`eq-focus`,
   * `lowering/focus.ts` `answerFocus`), with a node of the runtime's that skips traversal. The node and its attachment
   * are the library's, which is not the core: each comes from the module of the set that exports it.
   */
  async function tail(page: Page): Promise<void> {
    await mounted(page, async () => {
      const { FocusNode } = (await import('@equantic/runtime/FocusNode.js' as string)) as {
        FocusNode: new () => { skipTraversal: boolean };
      };
      const { FocusAttachment } = (await import('@equantic/runtime/FocusAttachment.js' as string)) as {
        FocusAttachment: new (node: unknown, onFocusChange: null, autofocus: boolean) => unknown;
      };
      const block = document.createElement('div');
      block.innerHTML =
        '<p id="eq-tail" aria-label="Tail text">A paragraph after the app</p>' +
        '<div data-eq-focus="node"><button aria-label="Skipped">Skipped</button></div>' +
        '<button aria-label="After">After</button>';
      document.body.appendChild(block);
      const node = new FocusNode();
      node.skipTraversal = true;
      const attachment = new FocusAttachment(node, null, false);
      block.querySelector('[data-eq-focus]')!.addEventListener('eq-focus', (event) => {
        (event as CustomEvent<{ attachment: unknown }>).detail.attachment = attachment;
      });
    });
  }

  test('a click in the page\'s text, then Tab, lands on the next control after it', async ({ page }) => {
    await open(page, '/focus');
    // The screen's description, between its heading and the search field: no control of its own.
    // Forced: a layout box above the text takes the pointer, as it takes a person's click there.
    await page.getByText('Search a city and press Enter', { exact: false }).click({ force: true });
    await page.keyboard.press('Tab');
    await expect(field(page), 'the control after the text, not the page\'s first').toBeFocused();
  });

  test('past a control that skips traversal, to the one the walk would land on', async ({ page }) => {
    await open(page, '/focus');
    await tail(page);
    await page.getByText('A paragraph after the app').click();
    await page.keyboard.press('Tab');
    await expect(page.getByRole('button', { name: 'After', exact: true })).toBeFocused();
  });

  test('from a fragment the page was moved to', async ({ page }) => {
    await open(page, '/focus');
    await tail(page);
    await page.evaluate(() => {
      location.hash = 'eq-tail';
    });
    await page.keyboard.press('Tab');
    await expect(page.getByRole('button', { name: 'After', exact: true })).toBeFocused();
  });
});

test.describe('A drop zone\'s keyboard carry, with the focus walk installed', () => {
  test('the zone keeps its keys while it carries, and Tab puts the item back', async ({ page }) => {
    // The Focus screen installs the driver, and a client navigation keeps it for the week (#2121).
    await open(page, '/focus');
    await navigate(page, '/week');
    const dentist = page.getByRole('button', { name: /Dentist/ });
    await expect(dentist).toHaveText(/10:00 Dentist/);
    await dentist.focus();

    // Space picks it up, two arrows carry it an hour down, Enter drops it: none of them is the walk's.
    await page.keyboard.press('Space');
    await page.keyboard.press('ArrowDown');
    await page.keyboard.press('ArrowDown');
    await page.keyboard.press('Enter');
    await expect(dentist).toHaveText(/11:00 Dentist/);
    await expect(dentist, 'the dropped item keeps the keyboard').toBeFocused();

    // Where Tab goes from the item when nothing is carried: the stop after it.
    await page.keyboard.press('Tab');
    const after = await focusedStop(page);
    await dentist.focus();

    // Picked up again, the item keeps the keyboard while it is carried, though the week builds it again at every place
    // the zone reports (#2123), and Tab puts it back where it was and goes on from it: the zone hears Tab before the walk
    // does, and the walk goes on to the stop after the item, as it does when nothing is carried.
    await page.keyboard.press('Space');
    await expect(dentist, 'the carried item keeps the keyboard').toBeFocused();
    await page.keyboard.press('ArrowDown');
    await expect(dentist, 'and keeps it as it moves').toBeFocused();
    await page.keyboard.press('Tab');
    await expect(dentist, 'Tab put the item back').toHaveText(/11:00 Dentist/);
    expect(await focusedStop(page), 'Tab went on from the item it put back').toBe(after);
  });
});

/** What the keyboard is on: the element, named, and the control inside a frame when the focus is in one. */
async function focusedStop(page: Page): Promise<string> {
  return page.evaluate(() => {
    const nameOf = (el: Element): string =>
      el.getAttribute('aria-label') ?? el.getAttribute('title') ?? (el.textContent ?? '').replace(/\s+/g, ' ').trim().slice(0, 40);
    const describe = (el: Element | null, doc: Document): string => {
      if (el === null || el === doc.body || el === doc.documentElement) return '(the page)';
      const tag = el.tagName.toLowerCase();
      const name = nameOf(el);
      // Two controls of one name are told apart by their place among the controls of that tag and name.
      const twins = Array.from(doc.querySelectorAll(tag)).filter((other) => nameOf(other) === name);
      return `${tag} "${name}"${twins.length > 1 ? ` #${twins.indexOf(el)}` : ''}`;
    };
    const active = document.activeElement;
    let text = describe(active, document);
    if (active instanceof HTMLIFrameElement && active.contentDocument) {
      text += ` > ${describe(active.contentDocument.activeElement, active.contentDocument)}`;
    }
    return text;
  });
}

/**
 * The browser's own Tab, or the driver's: `browser` stops a Tab at the document, so the window, where the driver
 * listens, never hears it, and nothing prevents it, so the browser moves the focus. Installed once per document.
 */
async function tabBy(page: Page, browser: boolean): Promise<void> {
  await page.evaluate((own) => {
    const w = window as unknown as { __browserTab?: boolean; __tabStopper?: boolean; __driverTabs?: number };
    if (!w.__tabStopper) {
      w.__tabStopper = true;
      w.__driverTabs = 0;
      document.addEventListener('keydown', (event) => {
        if (event.key === 'Tab' && w.__browserTab) event.stopPropagation();
      });
      // After the driver's own listener (installed when the first screen lowered a focus node): whether it took the key.
      window.addEventListener('keydown', (event) => {
        if (event.key === 'Tab' && event.defaultPrevented) w.__driverTabs = (w.__driverTabs ?? 0) + 1;
      });
    }
    w.__browserTab = own;
  }, browser);
}

/** How many Tabs the driver has taken in this document. */
const driverTabs = (page: Page): Promise<number> =>
  page.evaluate(() => (window as unknown as { __driverTabs?: number }).__driverTabs ?? 0);

/**
 * The stops a walk lands on from `start`, pressing Tab (or Shift+Tab) until the focus comes back to where it started,
 * or a control keeps the key three presses in a row (a code editor indents with it), or `limit` presses.
 */
async function walk(page: Page, start: () => Promise<void>, key: 'Tab' | 'Shift+Tab', limit: number): Promise<string[]> {
  await start();
  const origin = await focusedStop(page);
  const landed = [origin];
  let held = 0;
  for (let press = 0; press < limit; press++) {
    await page.keyboard.press(key);
    const at = await focusedStop(page);
    landed.push(at);
    const stayed = at === landed[landed.length - 2];
    // The controls of a frame of another origin all read as the frame, so a walk that starts in one has not come back yet.
    if (at === origin && !stayed) break;
    held = stayed ? held + 1 : 0;
    if (held >= 2) break;
  }
  return landed;
}

/**
 * The browser's own answer at the page's edge, which the driver hands over in both walks, may depend on what it did
 * the last time: Google Chrome's alternates (from the first control, Shift+Tab takes the focus out of the page, and the
 * next crossing, in either direction, wraps to the other end instead: out, wrap, out, across loads and clicks), while
 * Playwright's Chromium goes out every time. So each walk starts with the browser in the state where the next crossing
 * goes out: a crossing that wrapped leaves it there, and of two crossings in a row one did. `first` is the page's
 * first stop.
 */
async function nextCrossingLeaves(page: Page, first: () => Promise<void>): Promise<void> {
  await tabBy(page, true);
  for (let crossing = 0; crossing < 2; crossing++) {
    await first();
    await page.keyboard.press('Shift+Tab');
    // It wrapped: the next crossing goes out.
    if (await page.evaluate(() => document.hasFocus())) return;
  }
}

/** The screens with a control that takes Tab for itself, where a walk ends: a code editor indents with it, and a sheet
 * moves to the next cell. */
const SCREENS_THAT_KEEP_TAB = ['/code', '/csharp', '/diff', '/sheet'];

/** The dashboard's own routes, read from the navigation the home page draws, as `content-security.spec.ts` reads them. */
async function routesOf(page: Page): Promise<string[]> {
  await open(page, '/');
  const hrefs = await page.locator('a[href^="/"]').evaluateAll((anchors) =>
    anchors.map((anchor) => (anchor as HTMLAnchorElement).getAttribute('href') ?? ''));
  return [...new Set(['/', ...hrefs.map((href) => href.split('#')[0].split('?')[0])])].filter(Boolean);
}

/** A client navigation to `route` through its link in the sidebar, so the driver the first screen installed stays. */
async function navigate(page: Page, route: string): Promise<void> {
  // The screen a walk passes through on its way, by something only it draws: the walk must not start while it is still
  // on the page, as it was once in three on a loaded machine, when a fixed wait let the walk read the screen before.
  const from = new URL(page.url()).pathname;
  const leaving = from === route ? undefined : PASSED_THROUGH[from];
  await page.locator(`nav a[href="${route}"], a[href="${route}"]`).first().click();
  await page.waitForFunction((path) => location.pathname === path, route);
  await page.waitForLoadState('load');
  // A link to the page it is on loads the document again, and that one has to hydrate before a link in it is the client's.
  await settled(page);
  if (route in PASSED_THROUGH) await expect(page.locator(PASSED_THROUGH[route])).toHaveCount(1);
  if (leaving !== undefined) {
    // As long as a page has to load (support/pages.ts): the module of the screen that opens is loaded after the address changes.
    await expect(page.locator(leaving), 'the screen the walk came through has left').toHaveCount(0, { timeout: 15_000 });
  }
  // The screen's module is loaded and built after the address changes: let its first frames land.
  await page.waitForTimeout(400);
}

/** What only the screens a walk passes through draw: the focus screen's field, the gestures screen's cards. */
const PASSED_THROUGH: Record<string, string> = {
  '/focus': 'input[aria-label="Search a city"]',
  '/gestures': '[role="group"][aria-label="Cards"]',
};

/** The controls Tab lands on, `presses` times, each with whether it stands inside `dialog`. */
async function tabsIn(page: Page, dialog: string, key: 'Tab' | 'Shift+Tab', presses: number): Promise<string[]> {
  const landed: string[] = [];
  for (let press = 0; press < presses; press++) {
    await page.keyboard.press(key);
    const inside = await page.getByRole('dialog', { name: dialog }).evaluate((layer) => layer.contains(document.activeElement));
    landed.push(`${inside ? '' : 'OUTSIDE '}${await focusedStop(page)}`);
  }
  return landed;
}

/** Every module the page has fetched, by its path. */
function modulesOf(page: Page): Promise<string[]> {
  return page.evaluate(() => performance.getEntriesByType('resource')
    .map((entry) => new URL(entry.name).pathname).filter((path) => path.endsWith('.js')).sort());
}

test.describe('The dashboard\'s dialogs walked by Tab', () => {
  test('a dialog keeps Tab and Shift+Tab inside, in a loop, and gives the focus back when it closes', async ({ page }) => {
    await open(page, '/');
    // The home page builds an overlay, whose lowering brings the walk's driver (#1899): it is in the graph the document
    // preloads, so the dialog asks for no module as it opens and has not to wait for one.
    const modules = await modulesOf(page);
    expect(modules.length, 'the page is made of modules').toBeGreaterThan(0);
    const invoker = page.getByRole('button', { name: 'New payment' }).filter({ visible: true });
    await invoker.click();
    const dialog = page.getByRole('dialog', { name: 'New payment' });
    await expect(dialog).toBeVisible();
    await expect.poll(() => dialog.evaluate((layer) => layer.contains(document.activeElement)), 'the focus went into the dialog').toBe(true);
    expect(await modulesOf(page), 'the dialog opened with what the page had').toEqual(modules);

    const forward = await tabsIn(page, 'New payment', 'Tab', 6);
    expect(forward.filter((stop) => stop.startsWith('OUTSIDE')), 'Tab never leaves the dialog').toEqual([]);
    const period = forward.indexOf(forward[0], 1);
    // More than one control in the loop: a Tab stuck on one control would repeat it at once.
    expect(period, `Tab walks the dialog's controls in a loop: ${forward.join(' | ')}`).toBeGreaterThan(1);
    expect(forward.slice(period), 'the loop repeats').toEqual(forward.slice(0, forward.length - period));

    const back = await tabsIn(page, 'New payment', 'Shift+Tab', period);
    expect(back.filter((stop) => stop.startsWith('OUTSIDE')), 'Shift+Tab never leaves the dialog').toEqual([]);
    // Shift+Tab walks the same loop the other way, from where Tab left the focus.
    const loop = forward.slice(0, period);
    const at = loop.indexOf(forward[forward.length - 1]);
    const expected = Array.from({ length: period }, (_, step) => loop[(at - 1 - step + 2 * period) % period]);
    expect(back).toEqual(expected);

    await page.keyboard.press('Escape');
    await expect(dialog).toHaveCount(0);
    await expect(invoker, 'the dialog gives the focus back to the control that opened it').toBeFocused();
  });

  test('the compact drawer keeps Tab inside while it is open', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/charts');
    await settled(page);
    await page.getByRole('button', { name: /menu|navigation/i }).filter({ visible: true }).first().click();
    const drawer = page.getByRole('dialog').filter({ visible: true }).first();
    await expect(drawer).toBeVisible();
    await expect.poll(() => drawer.evaluate((layer) => layer.contains(document.activeElement)), 'the focus went into the drawer').toBe(true);
    const controls = await drawer.evaluate((layer) => layer.querySelectorAll('a[href], button').length);
    expect(controls, 'the drawer holds more than one control to walk').toBeGreaterThan(1);
    for (const key of ['Tab', 'Shift+Tab'] as const) {
      const visited = new Set<string>();
      for (let press = 0; press < 40; press++) {
        await page.keyboard.press(key);
        expect(await drawer.evaluate((layer) => layer.contains(document.activeElement)), `${key} ${press + 1} stays in the drawer`).toBe(true);
        visited.add(await focusedStop(page));
      }
      // A Tab that moved nothing would stay inside too: the walk has to go from control to control.
      expect(visited.size, `${key} walks the drawer's controls: ${[...visited].join(' | ')}`).toBeGreaterThan(1);
    }
  });
});

test.describe('A dialog of the dashboard\'s Focus screen', () => {
  // Photon runs the same screen with the same keys (`FocusNodeHostTests`).
  const file = (page: Page, name: string) => page.getByRole('button', { name: `Delete ${name}`, exact: true });
  const deleteAll = (page: Page) => page.getByRole('button', { name: 'Delete them all', exact: true });
  const action = (page: Page, title: string, name: string) =>
    page.getByRole('alertdialog', { name: title, exact: true }).getByRole('button', { name, exact: true });

  for (const opened of ['a click', 'Enter', 'Backspace'] as const) {
    test(`opened by ${opened} starts on its safe action, and gives the focus back to what opened it`, async ({ page }) => {
      await open(page, '/focus');
      if (opened === 'a click') await file(page, 'Invoice').click();
      else {
        await file(page, 'Invoice').focus();
        await page.keyboard.press(opened);
      }
      await expect(action(page, 'Delete Invoice?', 'Keep')).toBeFocused();
      // The key that opened the dialog has not pressed what it landed on.
      await expect(page.getByRole('alertdialog')).toHaveCount(1);
      await page.keyboard.press('Tab');
      await expect(action(page, 'Delete Invoice?', 'Delete')).toBeFocused();
      await page.keyboard.press('Tab');
      await expect(action(page, 'Delete Invoice?', 'Keep')).toBeFocused();
      await page.keyboard.press('Enter');
      await expect(page.getByRole('alertdialog')).toHaveCount(0);
      await expect(file(page, 'Invoice')).toBeFocused();
    });
  }

  test('that deletes the file it was opened from gives the focus to the button in its place', async ({ page }) => {
    await open(page, '/focus');
    await file(page, 'Invoice').focus();
    await page.keyboard.press('Enter');
    await expect(action(page, 'Delete Invoice?', 'Keep')).toBeFocused();
    await page.keyboard.press('Tab');
    await page.keyboard.press('Enter');
    await expect(file(page, 'Invoice')).toHaveCount(0);
    await expect(file(page, 'Receipt')).toBeFocused();

    await page.keyboard.press('Enter');
    await expect(action(page, 'Delete Receipt?', 'Keep')).toBeFocused();
    await page.keyboard.press('Tab');
    await page.keyboard.press('Enter');
    await expect(file(page, 'Receipt')).toHaveCount(0);
    await expect(deleteAll(page)).toBeFocused();
  });

  test('two dialogs closing together give the focus back to what opened the first', async ({ page }) => {
    await open(page, '/focus');
    await deleteAll(page).focus();
    await page.keyboard.press('Enter');
    await expect(action(page, 'Delete them all?', 'Keep them')).toBeFocused();
    await page.keyboard.press('Tab');
    await page.keyboard.press('Enter');
    await expect(action(page, 'Are you sure?', 'Leave')).toBeFocused();
    await page.keyboard.press('Enter');
    await expect(page.getByRole('alertdialog')).toHaveCount(0);
    await expect(deleteAll(page)).toBeFocused();
  });

  test('takes back a focus the page behind it asks for', async ({ page }) => {
    await open(page, '/focus');
    await file(page, 'Invoice').click();
    await expect(action(page, 'Delete Invoice?', 'Keep')).toBeFocused();
    await deleteAll(page).evaluate((button) => (button as HTMLElement).focus());
    await expect(action(page, 'Delete Invoice?', 'Keep')).toBeFocused();
  });
});

test.describe('The manager\'s Tab order is the browser\'s', () => {
  test('on every screen of the dashboard, forward and back', async ({ page, browserName }) => {
    test.setTimeout(600_000);
    const routes = await routesOf(page);
    expect(routes.length, 'the home page links the dashboard\'s screens').toBeGreaterThan(5);
    expect(routes).toContain('/focus');

    // Chromium refuses the frame of /frames when the server was started by hand without the settings playwright.config.ts gives
    // its own, and the walk back ends in the error page drawn in its place, which reads as a control that keeps Tab.
    await open(page, '/frames');
    await expect(page.frameLocator('iframe').getByRole('button').first(),
      'the server on this port lets the page be framed, as playwright.config.ts starts it').toBeVisible();

    // The Focus screen lowers focus nodes, which installs the driver; client navigations keep it for every screen.
    await open(page, '/focus');
    const differences: string[] = [];
    const keepTheKey: string[] = [];
    for (const route of routes) {
      const orders: Record<string, string[]> = {};
      for (const by of ['browser', 'driver'] as const) {
        for (const key of ['Tab', 'Shift+Tab'] as const) {
          // Firefox holds the focus at the page's edge, so a walk back from the screen's link would leave the page's
          // start and see none of the screen: it goes back from the page's end, where the walk forward was held.
          if (browserName !== 'firefox' || key === 'Tab') {
            if (browserName !== 'firefox') {
              await nextCrossingLeaves(page, () => page.locator('a[href="/"]').first().focus());
            }
            // From the screen's own link, which the click that navigated left focused: a start both walks share.
            await navigate(page, route === '/focus' ? '/gestures' : '/focus');
            await navigate(page, route);
            await tabBy(page, by === 'browser');
          }
          orders[`${by} ${key}`] = await walk(page, async () => {}, key, 300);
        }
      }
      if (orders['browser Shift+Tab'].length < orders['browser Tab'].length) keepTheKey.push(route);
      for (const key of ['Tab', 'Shift+Tab']) {
        const browser = orders[`browser ${key}`];
        const driver = orders[`driver ${key}`];
        if (JSON.stringify(browser) !== JSON.stringify(driver)) {
          differences.push(`${route} ${key}\n  browser: ${browser.join(' | ')}\n  driver:  ${driver.join(' | ')}`);
        }
      }
    }
    expect(await driverTabs(page), 'the driver took the Tabs of its walks: the instrument measured the manager').toBeGreaterThan(0);
    expect(differences, 'the manager walks the browser\'s order').toEqual([]);
    // Every other walk back went over the whole screen, so the comparison is not of two walks that saw none of it.
    expect(keepTheKey.sort(), 'the screens where a control keeps Tab for itself').toEqual(SCREENS_THAT_KEEP_TAB);
  });

  test('over content the manager does not own: raw markup, a frame, a native select and boxes that scroll', async ({ page, browserName }) => {
    // Four walks of every stop of the page: 11 to 20 seconds in Firefox beside three other files, and over 30 beside three of itself.
    test.setTimeout(90_000);
    const orders: Record<string, string[]> = {};
    for (const by of ['browser', 'driver'] as const) {
      for (const key of ['Tab', 'Shift+Tab'] as const) {
        // A page of its own for each walk, from one end to the other: Firefox goes on in a frame from where the last Tab
        // left it, and past the page's edge it leaves a frame for the page's start, with no runtime on the page (#2823).
        await open(page, '/focus');
        await writeRawContent(page);
        await tabBy(page, by === 'browser');
        const ends = [page.getByLabel('Raw field'), page.getByRole('button', { name: 'Held in the box' })];
        const [from, to] = key === 'Tab' ? ends : ends.reverse();
        await from.focus();
        const landed: string[] = [];
        while (landed.length < 200 && !(await to.evaluate((end) => end === document.activeElement))) {
          await page.keyboard.press(key);
          landed.push(await focusedStop(page));
        }
        await expect(to, `${key} of the ${by} reaches the other end`).toBeFocused();
        orders[`${by} ${key}`] = landed;
        if (by === 'driver') expect(await driverTabs(page), 'the driver took the Tabs of its walk').toBeGreaterThan(0);
      }
    }
    for (const key of ['Tab', 'Shift+Tab']) {
      expect(orders[`driver ${key}`].join('\n'), key).toBe(orders[`browser ${key}`].join('\n'));
      // The foreign controls are on the walk, the frame's own controls included.
      for (const stop of ['a "Raw link"', 'iframe "Frame" > button "Inside one"', 'iframe "Frame" > button "Inside two"', 'select "Raw choice"']) {
        expect(orders[`driver ${key}`], `${stop} is reached by ${key}`).toContain(stop);
      }
    }
    // Which boxes each engine stops at, so the comparison above is known to have met every rule of `scrollersUnder`.
    const boxes = ['Box with a button', 'Box with a cell', 'Outer box', 'Inner box', 'Box out of Tab'];
    expect(boxes.filter((box) => orders['browser Tab'].includes(`div "${box}"`))).toEqual(
      browserName === 'firefox' ? ['Box with a button', 'Box with a cell', 'Outer box', 'Inner box'] : ['Box with a cell', 'Inner box'],
    );
  });

  test('into a frame past controls the walk skips: at its first control, wherever a press left it (#2823)', async ({ page, browserName }) => {
    const inside = (name: string) => page.frameLocator('iframe[title="Skipping frame"]').getByRole('button', { name });
    for (const [from, key, first] of [
      ['Before the frame', 'Tab', 'Inside one'],
      ['After the frame', 'Shift+Tab', 'Inside three'],
    ] as const) {
      await open(page, '/focus');
      await writeSkippingFrame(page);
      await expect(inside('Inside three')).toBeVisible();
      await inside('Inside two').click();
      await page.getByRole('button', { name: from, exact: true }).focus();
      const control = `iframe "Skipping frame" > button "${first}"`;
      const landed: string[] = [];
      while (landed.length < 4 && landed.at(-1) !== control) {
        await page.keyboard.press(key);
        landed.push(await focusedStop(page));
      }
      // Firefox stops at the box, which scrolls, and at the frame's page. Neither stops at a control the walk skips.
      const before = browserName === 'firefox' ? [expect.stringMatching(/^div "/), 'iframe "Skipping frame" > (the page)'] : [];
      expect(landed, `${key} from "${from}"`).toEqual([...before, control]);
    }
  });
});

test('a frame a stylesheet hides is passed, and so are the controls the walk skips on both sides of it (#2823)', async ({ page, browserName }) => {
  for (const [from, key, to] of [
    ['Before the frame', 'Tab', 'After the frame'],
    ['After the frame', 'Shift+Tab', 'Before the frame'],
  ] as const) {
    await open(page, '/focus');
    await writeSkippingFrame(page);
    await page.locator('iframe[title="Skipping frame"]').evaluate((frame) => {
      (frame as HTMLElement).style.display = 'none';
    });
    await page.getByRole('button', { name: from, exact: true }).focus();
    const landed: string[] = [];
    while (landed.length < 4 && !landed.at(-1)?.endsWith(`"${to}"`)) {
      await page.keyboard.press(key);
      landed.push(await focusedStop(page));
    }
    // Firefox stops at the two boxes, which scroll. Neither stops at a control the walk skips.
    const boxes = browserName === 'firefox' ? [expect.stringMatching(/^div "/), expect.stringMatching(/^div "/)] : [];
    expect(landed, `${key} from "${from}"`).toEqual([...boxes, expect.stringContaining(`"${to}"`)]);
  }
});

test('a frame a stylesheet hides does not let Tab out of a closed loop (#2823)', async ({ page }) => {
  await open(page, '/focus');
  await mounted(page, async () => {
    const { StatelessComponent, Column, Pressable, Text } = (await import('@equantic/runtime')) as Record<string, any>;
    const { Focus, FocusScope } = (await import('@equantic/runtime/focus-nodes.js' as string)) as Record<string, any>;
    const button = (name: string) => new Pressable(new Text(name), () => {});
    class Probe extends StatelessComponent {
      build() {
        const inner = new Column(4);
        for (const child of [button('Loop first'), button('Loop last'), new Focus(button('Loop skipped'), null, false, null, null, true)])
          inner.add(child);
        const column = new Column(4);
        column.add(new FocusScope(inner, null, false, null, 'closedLoop'));
        column.add(button('Past the loop'));
        return column;
      }
    }
    const host = document.createElement('div');
    document.body.appendChild(host);
    new Probe().mount(host);
    const frame = document.createElement('iframe');
    frame.srcdoc = '<button>Inside</button>';
    frame.style.display = 'none';
    host.querySelector('[data-eq-focus="scope"]')!.append(frame);
  });
  const named = (name: string) => page.getByRole('button', { name, exact: true });
  await named('Loop last').focus();
  await page.keyboard.press('Tab');
  await expect(named('Loop first')).toBeFocused();
  await page.keyboard.press('Shift+Tab');
  await expect(named('Loop last')).toBeFocused();
});

/** A frame between two controls the walk skips on each side, one of them alone in a box that scrolls, and a button at each end. */
async function writeSkippingFrame(page: Page): Promise<void> {
  await mounted(page, async () => {
    const { StatelessComponent, Box, BoxStyle, Column, Pressable, Row, ScrollView, Text } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const { Focus } = (await import('@equantic/runtime/focus-nodes.js' as string)) as Record<string, any>;
    const button = (name: string) => new Pressable(new Text(name), () => {});
    class Probe extends StatelessComponent {
      constructor(private readonly drawn: () => unknown[]) {
        super();
      }
      build() {
        const row = new Row(20);
        for (const child of this.drawn()) row.add(child);
        return row;
      }
    }
    // A node that skips traversal: Tab passes the control, and the browser's own would stop at it.
    const skipped = (name: string) => new Focus(button(name), null, false, null, null, true);
    // Alone in a box that scrolls: with the control out of Tab's way, Chromium's own Tab would stop at the box.
    const boxed = (name: string) => {
      const tall = new Column(0);
      tall.add(skipped(name));
      tall.add(new Box(new BoxStyle({ width: 60, height: 300 })));
      return new Box(new BoxStyle({ width: 160, height: 40 }), new ScrollView(tall));
    };
    const part = (drawn: () => unknown[]) => {
      const host = document.createElement('div');
      document.body.appendChild(host);
      new Probe(drawn).mount(host);
    };
    part(() => [button('Before the frame'), skipped('Skipped before'), boxed('Boxed before')]);
    const frame = document.createElement('iframe');
    frame.title = 'Skipping frame';
    frame.srcdoc = '<button>Inside one</button><button>Inside two</button><button>Inside three</button>';
    document.body.appendChild(frame);
    part(() => [boxed('Boxed after'), skipped('Skipped after'), button('After the frame')]);
  });
}

/**
 * What an escape hatch writes and the SDK never lowers, around the app: raw markup with an input and a link before it, a
 * frame with two controls of its own, a native select, an editable region, a summary and boxes that scroll after it.
 */
async function writeRawContent(page: Page): Promise<void> {
  await page.evaluate(() => {
    const part = (html: string): HTMLElement => {
      const written = document.createElement('div');
      written.innerHTML = html;
      return written;
    };
    // A box that scrolls, around `inner`: each engine stops at some of them, and by a rule of its own.
    const scrolls = (name: string, inner: string, more = '') =>
      `<div aria-label="${name}"${more} style="width: 120px; height: 40px; overflow: auto">${inner}<p style="height: 300px">tall</p></div>`;
    document.body.insertBefore(
      part('<input aria-label="Raw field"><a href="#raw" aria-label="Raw link">raw</a>'),
      document.body.firstChild,
    );
    document.body.appendChild(
      part(
        '<iframe title="Frame" srcdoc="<button>Inside one</button><button>Inside two</button>"></iframe>' +
          '<select aria-label="Raw choice"><option>one</option><option>two</option></select>' +
          '<div contenteditable="true" aria-label="Raw notes">notes</div>' +
          '<details><summary>Raw details</summary>more</details>' +
          scrolls('Box with a button', '<button>In the box</button>') +
          scrolls('Box with a cell', '<div tabindex="-1">cell</div>') +
          scrolls('Outer box', scrolls('Inner box', '')) +
          scrolls('Box out of Tab', '<button>Held in the box</button>', ' tabindex="-1"'),
      ),
    );
  });
  // The frame's own document, not the about:blank it starts as: its last control is drawn.
  await expect(page.frameLocator('iframe[title="Frame"]').getByRole('button', { name: 'Inside two' })).toBeVisible();
}

/** A pressable that may not take the keyboard, around a button that may: the pair is the button, on the web as on Photon. */
test('a wrapper that takes no keyboard leaves it to the button it holds, by Tab and by a press (#2646)', async ({ page }) => {
  await open(page, '/');
  await mounted(page, async () => {
    const { StatelessComponent, Box, BoxStyle, EdgeInsets, Pressable, Row, Text } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const heard: string[] = ((window as any).heard = []);
    const button = (name: string) => new Pressable(new Text(name), () => heard.push(name));
    class Probe extends StatelessComponent {
      build() {
        const row = new Row(20);
        row.add(button('Before'));
        row.add(new Pressable(new Box(new BoxStyle({ padding: EdgeInsets.all(30) }), button('Help')), () => heard.push('card'),
          null, null, false, null, 'button', false));
        row.add(button('After'));
        return row;
      }
    }
    const host = document.createElement('div');
    host.id = 'pair-probe';
    host.style.cssText = 'position: fixed; left: 20px; top: 80px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  });
  const named = (name: string) => page.locator('#pair-probe').getByRole('button', { name, exact: true });
  const heard = () => page.evaluate(() => (window as any).heard.splice(0));
  await expect(page.locator('#pair-probe').getByRole('button'), 'the wrapper is no button of its own').toHaveCount(3);

  await named('Before').focus();
  await page.keyboard.press('Tab');
  await expect(named('Help')).toBeFocused();
  await page.keyboard.press('Enter');
  expect(await heard()).toEqual(['Help', 'card']);
  await page.keyboard.press('Tab');
  await expect(named('After')).toBeFocused();

  const help = (await named('Help').boundingBox())!;
  await page.mouse.click(help.x - 15, help.y + help.height / 2);
  expect(await heard()).toEqual(['card']);
  await expect(named('After'), 'a press on the padding is the wrapper\'s, which takes no keyboard').toBeFocused();
  await page.mouse.click(help.x + help.width / 2, help.y + help.height / 2);
  expect(await heard()).toEqual(['Help', 'card']);
  await expect(named('Help'), 'a press on the button is the button\'s').toBeFocused();
});

/** What is no such pair keeps every press inside it from moving the keyboard: a menu's row closes with the button in it. */
test('a press inside a row, or on the padding of a wrapper in between, leaves the keyboard where it was (#2646)', async ({ page }) => {
  await open(page, '/');
  await mounted(page, async () => {
    const { StatelessComponent, Box, BoxStyle, EdgeInsets, Pressable, Row, Text } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const heard: string[] = ((window as any).heard = []);
    const button = (name: string) => new Pressable(new Text(name), () => heard.push(name));
    class Probe extends StatelessComponent {
      build() {
        const item = new Row(10);
        item.add(new Text('Report'));
        item.add(button('Pin'));
        const row = new Row(20);
        row.add(button('Before'));
        row.add(new Pressable(item, () => heard.push('item'), null, null, false, null, 'menuItem', false));
        row.add(
          new Pressable(
            new Pressable(new Box(new BoxStyle({ padding: EdgeInsets.all(30) }), button('Help')), () => heard.push('between')),
            () => heard.push('outer'),
            null, null, false, null, 'button', false,
          ),
        );
        return row;
      }
    }
    const host = document.createElement('div');
    host.id = 'row-probe';
    host.style.cssText = 'position: fixed; left: 20px; top: 80px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  });
  const named = (name: string) => page.locator('#row-probe').getByRole('button', { name, exact: true });
  const heard = () => page.evaluate(() => (window as any).heard.splice(0));

  await named('Before').focus();
  await named('Pin').click();
  expect(await heard(), 'the button beside other content is pressed alone (#2747)').toEqual(['Pin']);
  await expect(named('Before'), 'the row keeps the keyboard where it is, the button in it included').toBeFocused();

  const help = (await named('Help').boundingBox())!;
  await page.mouse.click(help.x - 15, help.y + help.height / 2);
  expect(await heard()).toEqual(['between', 'outer']);
  await expect(named('Before'), 'and so does the outer one of two around a button').toBeFocused();
  await named('Help').click();
  expect(await heard()).toEqual(['Help', 'between', 'outer']);
  await expect(named('Help')).toBeFocused();
});
