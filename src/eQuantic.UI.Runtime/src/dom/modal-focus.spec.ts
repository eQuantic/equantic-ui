/**
 * §10 focus management for modal layers: Tab cycles inside, focus lands inside on open, and every
 * close path returns focus to the invoker. The C# realizer pins the SSR half of the same contract
 * (OverlayFocusRealizerTests) — the marker attribute is identical on both producers, which is what
 * lets the focus manager's driver find the layers without any path agreement between them.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { commitFocus } from './focus-commit';
import { installFocusManager, resetFocusManager, type FocusHostAnswer } from './focus-manager';
import { FocusAttachment } from '../shared/components/FocusAttachment';
import { FocusNode } from '../shared/components/FocusNode';
import { StatefulComponent, StatelessComponent } from '../core/component';
import { withPatch } from '../eq';
import { Focus } from '../shared/focus-nodes';
import { Overlay } from '../shared/overlay-nodes';
import {
  Column,
  Link,
  MergeSemantics,
  Presence,
  Pressable,
  Stack,
  Text,
  TextEntry,
  TextRun,
  TransitionSpec,
} from '../shared/vocabulary';
import { StyleChannels } from '../shared/value-types';
import { Dialog } from '../shared/components/Dialog';
import { DialogAction } from '../shared/components/DialogAction';
import { photonTheme } from '../shared/design-system.generated';
import { setPhotonTheme } from '../shared/photon-context';
import { gateCompactUntil, gateExpandedFrom } from '../shared/style-atomizer';

/** A modal layer as the lowerings emit it: the marker plus the dialog semantics. */
function layer(...focusables: HTMLElement[]): HTMLElement {
  const el = document.createElement('div');
  el.setAttribute('role', 'dialog');
  el.setAttribute('aria-modal', 'true');
  el.setAttribute('tabindex', '-1');
  el.setAttribute('data-eq-trap', '');
  for (const child of focusables) el.appendChild(child);
  return el;
}

function button(label: string): HTMLButtonElement {
  const el = document.createElement('button');
  el.textContent = label;
  return el;
}

const tab = (shift = false) => {
  // cancelable: a Tab the driver does not let through must be PREVENTABLE, and an event
  // created without the flag reports defaultPrevented false however often it is prevented.
  const event = new KeyboardEvent('keydown', {
    key: 'Tab',
    shiftKey: shift,
    bubbles: true,
    cancelable: true,
  });
  window.dispatchEvent(event);
  return event;
};

describe('modal focus trap (§10)', () => {
  // The layer's Tab walk is the focus manager's closed-loop scope (#1897): its driver takes the Tab the trap took.
  beforeEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
    installFocusManager();
  });

  afterEach(() => resetFocusManager());

  it('takes focus on open and gives it back to the invoker on close', () => {
    const invoker = button('Delete account');
    document.body.appendChild(invoker);
    invoker.focus();
    expect(document.activeElement).toBe(invoker);

    const confirm = button('Confirm');
    const dialog = layer(button('Cancel'), confirm);
    document.body.appendChild(dialog);
    commitFocus();
    // The rAF hop the driver takes (a layer fading in is not focusable until the style lands)
    // is what the manual focus below stands in for in jsdom; what matters here is the RESTORE.
    confirm.focus();

    dialog.remove();
    commitFocus();
    expect(document.activeElement, 'closing returns focus to the invoker').toBe(invoker);
  });

  it('restores even when the layer stops being a trap without being removed', () => {
    // The keep-mounted close (Overlay.Motion): the layer stays in the DOM and animates out, so the
    // MARKER is what goes away — the trap must end on that, not on removal.
    const invoker = button('Open sheet');
    document.body.appendChild(invoker);
    invoker.focus();

    const sheet = layer(button('Share'));
    document.body.appendChild(sheet);
    commitFocus();
    (sheet.querySelector('button') as HTMLElement).focus();

    sheet.removeAttribute('data-eq-trap');
    commitFocus();
    expect(document.activeElement).toBe(invoker);
  });

  it('cycles Tab inside and never reaches the page behind', () => {
    const behind = button('Behind');
    document.body.appendChild(behind);

    const first = button('Cancel');
    const last = button('Confirm');
    const dialog = layer(first, last);
    document.body.appendChild(dialog);
    commitFocus();

    last.focus();
    const forward = tab();
    expect(forward.defaultPrevented, 'the page behind must not be reachable').toBe(true);
    expect(document.activeElement, 'Tab wraps to the first focusable').toBe(first);

    const backward = tab(true);
    expect(backward.defaultPrevented, 'Shift+Tab wraps to the last').toBe(true);
    expect(document.activeElement).toBe(last);

    // Focus escaping by any other route (a click behind, a return from browser chrome) is pulled
    // back by the focusin guard.
    behind.focus();
    expect(dialog.contains(document.activeElement)).toBe(true);
  });

  // The focused control hears Tab before the trap does (#598): a code editor at either end of a
  // dialog indents on Tab, and the trap cycles only a Tab nothing consumed. Heard in the capture
  // phase, the trap moved the focus and prevented the key before the editor ever saw it.
  it('cycles only a Tab the focused control did not consume', () => {
    const first = button('Cancel');
    const editor = document.createElement('textarea');
    let keeps = true;
    editor.addEventListener('keydown', (event) => {
      if (event.key === 'Tab' && keeps) event.preventDefault();
    });
    document.body.appendChild(layer(first, editor));
    commitFocus();
    const tabOn = (target: HTMLElement) =>
      target.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true }));

    editor.focus();
    tabOn(editor);
    expect(document.activeElement, 'the editor kept the Tab it consumed').toBe(editor);

    keeps = false;
    tabOn(editor);
    expect(document.activeElement, 'a Tab it let go wraps to the first focusable').toBe(first);
  });

  it('the topmost layer owns the keyboard when dialogs stack', () => {
    const outerButton = button('Outer');
    const outer = layer(outerButton);
    document.body.appendChild(outer);
    commitFocus();

    const innerButton = button('Inner');
    const inner = layer(innerButton);
    document.body.appendChild(inner);
    commitFocus();
    innerButton.focus();
    tab();
    expect(document.activeElement, 'a single focusable cycles to itself').toBe(innerButton);

    // Closing the inner one hands the keyboard back to the outer, and focus with it.
    inner.remove();
    commitFocus();
    tab();
    expect(outer.contains(document.activeElement)).toBe(true);
  });

  it('a layer with nothing focusable holds focus on itself', () => {
    const behind = button('Behind');
    document.body.appendChild(behind);
    behind.focus();

    const empty = layer();
    document.body.appendChild(empty);
    commitFocus();

    const event = tab();
    expect(event.defaultPrevented, 'tabindex=-1 makes the container the fallback').toBe(true);
    expect(document.activeElement).toBe(empty);
  });
});
describe('§10 preferred initial focus', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
    // The driver hops one rAF before focusing (a fading-in layer is not focusable until the
    // style lands); a synchronous stub lets these tests observe the LANDING, which is their point.
    vi.stubGlobal('requestAnimationFrame', (cb: FrameRequestCallback) => {
      cb(0);
      return 0;
    });
  });

  afterEach(() => vi.unstubAllGlobals());

  it('the marked SAFE action takes initial focus over the first focusable', () => {
    const trap = document.createElement('div');
    trap.setAttribute('data-eq-trap', '');
    trap.tabIndex = -1;
    const destroy = document.createElement('button');
    destroy.textContent = 'Delete';
    const cancel = document.createElement('button');
    cancel.textContent = 'Cancel';
    // What a `Focus(autofocus: true)` around the button lowers to: a host that answers with its node.
    const host = document.createElement('div');
    host.setAttribute('data-eq-focus', 'node');
    const attachment = new FocusAttachment(new FocusNode(), null, true);
    host.addEventListener('eq-focus', (ev) => ((ev as CustomEvent<FocusHostAnswer>).detail.attachment = attachment));
    host.appendChild(cancel);
    // DOM order puts the destructive action FIRST, and the autofocus must still win.
    trap.appendChild(destroy);
    trap.appendChild(host);
    document.body.appendChild(trap);

    commitFocus();

    expect(document.activeElement).toBe(cancel);
  });

  it('without a marker the first focusable keeps the job', () => {
    const trap = document.createElement('div');
    trap.setAttribute('data-eq-trap', '');
    trap.tabIndex = -1;
    const first = document.createElement('button');
    first.textContent = 'OK';
    trap.appendChild(first);
    document.body.appendChild(trap);

    commitFocus();

    expect(document.activeElement).toBe(first);
  });
});

/**
 * Two layers kept mounted for their exit lose their markers in one pass: the focus is in the inner one, so
 * it is given back from the outer one's opener rather than left where a removed layer's focus would go.
 */
describe('§10 two layers that stop being traps together, kept mounted for their exit', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
  });

  it('give the focus to the outermost one opener, from inside the inner one', () => {
    const settingsButton = button('Settings');
    document.body.appendChild(settingsButton);
    settingsButton.focus();
    const reset = button('Reset');
    const settings = layer(reset, button('Close'));
    document.body.appendChild(settings);
    commitFocus();
    reset.focus();
    const keep = button('Keep');
    const confirm = layer(keep, button('Discard'));
    document.body.appendChild(confirm);
    commitFocus();
    keep.focus();

    // Both close with motion: they stay in the document, sibling layers, and only lose their markers.
    confirm.removeAttribute('data-eq-trap');
    settings.removeAttribute('data-eq-trap');
    commitFocus();

    expect(document.activeElement, 'the focus left the closing confirm for the settings dialog opener').toBe(settingsButton);
  });
});

/**
 * #1811: the invoker gone is no reason to drop the focus. The control now at its place among the
 * controls Tab reaches takes it, which is the same control of the next row when a dialog deleted the
 * row that opened it. Photon's twin is ModalFocusReturnTests, over the same rows.
 */
describe('§10 the focus goes to the control in the invoker place when the invoker is gone', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
  });

  /** Rows with an Edit and a Delete each, in a list on the page. */
  function rows(...names: string[]): Map<string, HTMLElement> {
    const list = document.createElement('div');
    const byName = new Map<string, HTMLElement>();
    for (const name of names) {
      const row = document.createElement('div');
      row.appendChild(button(`Edit ${name}`));
      row.appendChild(button(`Delete ${name}`));
      list.appendChild(row);
      byName.set(name, row);
    }
    document.body.appendChild(list);
    return byName;
  }

  const deleteOf = (row: HTMLElement) => row.querySelectorAll('button')[1] as HTMLElement;

  /** The confirm dialog opened from `opener`, with the focus inside it as the rAF hop leaves it. */
  function confirmFrom(opener: HTMLElement): HTMLElement {
    opener.focus();
    const confirm = button('Delete');
    const dialog = layer(confirm, button('Cancel'));
    document.body.appendChild(dialog);
    commitFocus();
    confirm.focus();
    return dialog;
  }

  it('a row the dialog deleted hands the focus to the same control of the next row', () => {
    const list = rows('one', 'two', 'three');
    const dialog = confirmFrom(deleteOf(list.get('two')!));

    list.get('two')!.remove();
    dialog.remove();
    commitFocus();

    expect(document.activeElement?.textContent).toBe('Delete three');
  });

  it('the last row deleted hands the focus to the row before it', () => {
    const list = rows('one', 'two', 'three');
    const dialog = confirmFrom(deleteOf(list.get('three')!));

    list.get('three')!.remove();
    dialog.remove();
    commitFocus();

    expect(document.activeElement?.textContent).toBe('Delete two');
  });

  it('a control inside a lower dialog is the place, when the dialog over it closes', () => {
    const lower = layer(button('Keep'), button('Remove'), button('Close'));
    document.body.appendChild(lower);
    commitFocus();
    const remove = lower.querySelectorAll('button')[1] as HTMLElement;
    const upper = confirmFrom(remove);

    remove.remove();
    upper.remove();
    commitFocus();

    expect(document.activeElement?.textContent, 'inside the dialog still open, never the page').toBe('Close');
  });

  it('a row removed after the dialog closed hands the focus to the next row', () => {
    const list = rows('one', 'two', 'three');
    const dialog = confirmFrom(deleteOf(list.get('two')!));
    dialog.remove();
    commitFocus();
    expect(document.activeElement?.textContent, 'the row is still there').toBe('Delete two');

    // The server answered: the row goes in a later pass.
    list.get('two')!.remove();
    commitFocus();

    expect(document.activeElement?.textContent).toBe('Delete three');
  });

  it('a row removed later leaves a focus the user moved where it is', () => {
    const list = rows('one', 'two', 'three');
    const dialog = confirmFrom(deleteOf(list.get('two')!));
    dialog.remove();
    commitFocus();
    const moved = list.get('three')!.querySelector('button') as HTMLElement;
    moved.focus();
    commitFocus();

    list.get('two')!.remove();
    commitFocus();

    expect(document.activeElement).toBe(moved);
  });

  it('two dialogs closing together give the focus to the outermost one opener', () => {
    // A control before the opener: the confirm's opener sat first in its dialog, and the page's first
    // control is not the settings dialog's opener, so a place taken across scopes shows.
    document.body.appendChild(button('Before'));
    const settingsButton = button('Settings');
    document.body.appendChild(settingsButton);
    settingsButton.focus();
    const reset = button('Reset');
    const settings = layer(reset, button('Close'));
    document.body.appendChild(settings);
    commitFocus();
    const confirm = confirmFrom(reset);

    confirm.remove();
    settings.remove();
    commitFocus();

    expect(document.activeElement).toBe(settingsButton);
  });

  it('a dialog that leaves with its exit motion hands the last row’s focus to the row before it, never to its own control', () => {
    const list = rows('one', 'two', 'three');
    const dialog = confirmFrom(deleteOf(list.get('three')!));

    // The row goes and the dialog starts leaving in one pass: the reconciler keeps it in the document, unmarked.
    list.get('three')!.remove();
    dialog.removeAttribute('data-eq-trap');
    dialog.setAttribute('data-eq-exiting', '');
    commitFocus();

    expect(document.activeElement?.textContent).toBe('Delete two');
  });

  it('an element the browser focuses by itself gets the focus back', () => {
    // Chromium and Firefox focus a scroller no attribute says a word about, and a custom element that delegates its focus.
    const log = document.createElement('div');
    log.style.overflowY = 'auto';
    document.body.append(button('Before'), log, button('After'));
    const dialog = confirmFrom(log);

    dialog.remove();
    commitFocus();

    expect(document.activeElement).toBe(log);
  });

  it('a control disabled while the dialog was open is not asked to take the focus', () => {
    const send = button('Send') as HTMLButtonElement;
    document.body.append(button('Before'), send, button('After'));
    const dialog = confirmFrom(send);
    const asked = vi.spyOn(send, 'focus');

    send.disabled = true;
    dialog.remove();
    commitFocus();

    expect(asked).not.toHaveBeenCalled();
    expect(document.activeElement?.textContent).toBe('After');
  });

  it('what the browser refuses to focus again hands the focus to the control at its place', () => {
    const link = document.createElement('a');
    link.href = '/terms';
    document.body.append(button('Before'), link, button('After'));
    const dialog = confirmFrom(link);

    // The link lost its address while the dialog was open: a browser focuses it no more.
    link.removeAttribute('href');
    link.focus = () => {};
    dialog.remove();
    commitFocus();

    expect(document.activeElement?.textContent).toBe('After');
  });
});

/**
 * A layer in an adaptive arm the window hides lets go of the keyboard (#1185). The web mounts every arm and
 * its CSS shows one, so a drawer left open in the compact arm kept its marker when the window widened, and
 * held the keyboard in a layer nobody could see. The driver asks the arms' gates when the Tab or the
 * focus arrives, from the same media conditions the gates' CSS applies.
 */
describe('§10 a layer in a hidden adaptive arm', () => {
  let width = 700;
  const matches = (media: string): boolean => {
    const min = /min-width:\s*([\d.]+)px/.exec(media);
    const max = /max-width:\s*([\d.]+)px/.exec(media);
    return (!min || width >= Number(min[1])) && (!max || width <= Number(max[1]));
  };

  beforeEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
    installFocusManager();
    width = 700;
    vi.stubGlobal('matchMedia', (media: string) => ({
      matches: matches(media),
      media,
      addEventListener: () => {},
      removeEventListener: () => {},
    }));
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    resetFocusManager();
  });

  /** An arm behind `gate`, holding `children`, as the lowerings wrap one. */
  function arm(gate: string, ...children: HTMLElement[]): HTMLElement {
    const el = document.createElement('div');
    el.className = gate;
    for (const child of children) el.appendChild(child);
    document.body.appendChild(el);
    return el;
  }

  it('a drawer in the compact arm cycles Tab at 700, lets go of it at 1024, and holds it again back at 700', () => {
    const page = button('Page');
    document.body.appendChild(page);
    const home = button('Home');
    const settings = button('Settings');
    arm(gateCompactUntil(840), layer(home, settings));
    const sidebar = button('Sidebar');
    arm(gateExpandedFrom(840), sidebar);
    page.focus();
    commitFocus();
    settings.focus();

    expect(tab().defaultPrevented, 'at 700 the drawer is on screen and cycles Tab').toBe(true);
    expect(document.activeElement).toBe(home);

    width = 1024;
    tab();
    expect(document.activeElement, 'at 1024 the drawer is hidden, and Tab walks the page').toBe(sidebar);
    sidebar.focus();
    expect(document.activeElement, 'a focus outside the hidden drawer stays where it went').toBe(sidebar);

    width = 700;
    expect(tab().defaultPrevented, 'back at 700 the drawer holds Tab again').toBe(true);
    expect(document.activeElement).toBe(home);
  });

  it('a layer outside every arm holds the keyboard at every width', () => {
    const cancel = button('Cancel');
    const dialog = layer(cancel, button('Delete'));
    document.body.appendChild(dialog);
    commitFocus();
    cancel.focus();

    for (const at of [500, 700, 1024]) {
      width = at;
      const outside = button(`Behind ${at}`);
      document.body.appendChild(outside);
      outside.focus();
      expect(dialog.contains(document.activeElement), `at ${at} the focus is pulled back into the dialog`).toBe(true);
    }
  });

  it('a layer that opens in an arm already hidden takes no focus and traps nothing', () => {
    // A served page carries every arm, and a dialog open from the start in the compact arm reaches a wide
    // window behind its gate.
    width = 1024;
    const page = button('Page');
    document.body.appendChild(page);
    page.focus();
    arm(gateCompactUntil(840), layer(button('Accept'), button('Decline')));
    // The initial focus waits a frame; run it now, so a focus scheduled into the hidden layer shows.
    vi.stubGlobal('requestAnimationFrame', (callback: FrameRequestCallback) => {
      callback(0);
      return 0;
    });
    commitFocus();

    expect(document.activeElement, 'a hidden layer takes no initial focus').toBe(page);
    expect(tab().defaultPrevented, 'Tab walks the page').toBe(false);
  });

  it('a hidden drawer that closes leaves the focus where the user moved it', () => {
    const menu = button('Menu');
    arm(gateCompactUntil(840), menu);
    menu.focus();
    const drawer = layer(button('Home'), button('Settings'));
    const compact = arm(gateCompactUntil(840), drawer);
    commitFocus();
    // Two controls in the wide arm, and the user picks the second: the one a place taken for the menu
    // would not pick, so a restore over the user's choice shows.
    const sidebar = button('Sidebar');
    const search = button('Search');
    arm(gateExpandedFrom(840), sidebar, search);

    width = 1024;
    search.focus();
    compact.remove();
    commitFocus();

    expect(document.activeElement, 'the closed drawer gave nothing back over the user’s choice').toBe(search);
  });

  it('a hidden layer and one on screen closing together give the focus to the opener on screen', () => {
    // A drawer opens from the compact arm's menu, and the window then widens: its arm hides with it open.
    const menu = button('Menu');
    const compact = arm(gateCompactUntil(840), menu);
    menu.focus();
    const drawer = layer(button('Home'), button('Settings'));
    compact.appendChild(drawer);
    commitFocus();
    width = 1024;
    // On screen, a dialog opens from the second control of the wide arm: the first is where the drawer's
    // place, taken for the menu, would put the focus.
    const sidebar = button('Sidebar');
    const share = button('Share');
    const wide = arm(gateExpandedFrom(840), sidebar, share);
    share.focus();
    const copy = button('Copy link');
    const dialog = layer(copy, button('Close'));
    wide.appendChild(dialog);
    commitFocus();
    copy.focus();

    // One pass closes both, the drawer first in the document.
    drawer.remove();
    dialog.remove();
    commitFocus();

    expect(document.activeElement, 'the opener on screen takes the focus back, not the hidden menu’s place').toBe(share);
  });

  it('under a hidden layer, the layer on screen owns the keyboard', () => {
    const keep = button('Keep');
    const discard = button('Discard');
    const dialog = layer(keep, discard);
    document.body.appendChild(dialog);
    commitFocus();
    const home = button('Home');
    arm(gateCompactUntil(840), layer(home, button('Settings')));
    commitFocus();

    width = 1024;
    discard.focus();
    expect(tab().defaultPrevented, 'the dialog on screen cycles Tab').toBe(true);
    expect(document.activeElement).toBe(keep);
  });
});

/**
 * The same contract through the pipeline a page runs, not a commit called by hand: a render's pass ends,
 * the render manager writes the tree, and only then are the traps reconciled. The commit ran at the end
 * of the pass, before the write, and read the DOM the pass before had written, so a dialog a render
 * opened took no focus and recorded no opener until some later pass came; the cases above, which call
 * `commitFocus` themselves, could not see the order (#1812).
 */
describe('§10 through a page’s own render and write', () => {
  /** A row's Delete that opens the confirm, its Cancel the safe action that takes the focus first. */
  class ConfirmPage extends StatefulComponent {
    asking = false;

    build(): never {
      const page = new Stack();
      page.add(
        new Pressable(new Text('Delete one', 'bodyM'), () => this.setState(() => (this.asking = true)), {
          label: 'Delete one',
        }) as never,
      );
      if (this.asking) {
        const actions = new Column(4);
        actions.add(
          new Focus(
            new Pressable(new Text('Cancel', 'bodyM'), () => this.setState(() => (this.asking = false)), {
              label: 'Cancel',
            }) as never,
            null,
            true,
          ) as never,
        );
        page.add(new Overlay(actions, true, 'Delete the row?') as never);
      }
      return page as never;
    }
  }

  /** The same confirm in a column, its actions rising with an exit motion as a sheet's do: a layer the
   * reconciler keeps in the document, moved to the body, while its exit plays. */
  class LeavingPage extends StatefulComponent {
    asking = false;

    build(): never {
      const page = new Column(0);
      page.add(
        new Pressable(new Text('Delete one', 'bodyM'), () => this.setState(() => (this.asking = true)), {
          label: 'Delete one',
        }) as never,
      );
      if (this.asking) {
        const actions = new Column(4);
        actions.add(
          new Focus(
            new Pressable(new Text('Cancel', 'bodyM'), () => this.setState(() => (this.asking = false)), {
              label: 'Cancel',
            }) as never,
            null,
            true,
          ) as never,
        );
        page.add(new Overlay(new Presence(actions, 'slideUp') as never, true, 'Delete the row?') as never);
      }
      return page as never;
    }
  }

  /** A title with a link in it and the rows of the list beside it, which arrive while a dialog is open and take the
   * title one level under theirs. */
  class LoadingPage extends StatefulComponent {
    asking = false;
    rows: string[] = [];

    change(to: Partial<Pick<LoadingPage, 'asking' | 'rows'>>): void {
      this.setState(() => Object.assign(this, to));
    }

    build(): never {
      const list = new Column(0);
      for (const row of this.rows) list.add(new Pressable(new Text(row, 'bodyM'), () => {}, { label: row }) as never);
      const title = new Text('', null, null, 0, null, false, false, null, 0, false, false, [
        withPatch(new TextRun('Message'), { destination: '/m/1' }),
      ]);
      const page = new Stack();
      page.add(list as never);
      page.add(new MergeSemantics(title as never, this.rows.length > 0 ? 2 : 1) as never);
      if (this.asking) page.add(new Overlay(new Pressable(new Text('Close', 'bodyM'), () => {}, { label: 'Close' }) as never, true, 'Find') as never);
      return page as never;
    }
  }

  const nextFrame = () =>
    new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

  const labelled = (label: string) => document.querySelector(`[aria-label="${label}"]`) as HTMLElement;

  beforeEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
  });

  afterEach(() => resetFocusManager());

  it('a dialog a render opens takes the focus, and gives it back to its opener when it closes', async () => {
    const host = document.createElement('div');
    document.body.appendChild(host);
    new ConfirmPage().mount(host);
    await nextFrame();

    labelled('Delete one').focus();
    labelled('Delete one').click();
    await nextFrame();
    await nextFrame();
    expect(document.activeElement).toBe(labelled('Cancel'));

    labelled('Cancel').click();
    await nextFrame();
    await nextFrame();
    expect(document.activeElement).toBe(labelled('Delete one'));
  });

  it('gives the focus back to the link in a title whose level changed while the dialog was open (#2675)', async () => {
    const host = document.createElement('div');
    document.body.appendChild(host);
    const page = new LoadingPage();
    page.mount(host);
    await nextFrame();
    const link = document.querySelector('h1 a') as HTMLElement;
    link.focus();
    page.change({ asking: true });
    await nextFrame();
    await nextFrame();
    expect(document.activeElement).toBe(labelled('Close'));

    page.change({ rows: ['First', 'Second'] });
    await nextFrame();
    expect(document.querySelector('h2 a'), 'the title went one level under with its link').toBe(link);
    page.change({ asking: false });
    await nextFrame();
    await nextFrame();

    expect(document.activeElement, 'and not the row now at its place').toBe(link);
  });

  it('a layer that leaves with its exit motion gives the focus back as it starts leaving (#2020)', async () => {
    // A sheet and a dialog play their exit while the reconciler keeps the layer in the document, moved to the
    // body, and remove it on animationend, outside any pass. Still marked as a trap while it left, it was
    // never reconciled as closed, and the focus it held fell to the body: a date picker's sheet closed with
    // Esc on a phone left the keyboard nowhere.
    const host = document.createElement('div');
    document.body.appendChild(host);
    new LeavingPage().mount(host);
    await nextFrame();

    labelled('Delete one').focus();
    labelled('Delete one').click();
    await nextFrame();
    await nextFrame();
    expect(document.activeElement).toBe(labelled('Cancel'));

    labelled('Cancel').click();
    await nextFrame();
    await nextFrame();

    try {
      expect(document.querySelector('[data-eq-exiting]'), 'the layer is still leaving').not.toBeNull();
      expect(document.activeElement).toBe(labelled('Delete one'));
    } finally {
      document.querySelectorAll('[data-eq-exiting] [data-eq-exit]').forEach((el) => el.dispatchEvent(new Event('animationend')));
    }
  });
});

/** Where a layer starts and what an app says as one opens or closes, through a page's own render and write. The rules are
 * the manager's, held case by case in `focus-traversal.fixture.json`; Photon's twin is `ModalFocusStartTests`. */
describe('§10 what an app says about the focus of a layer', () => {
  const pressable = (label: string, pressed: () => void = () => {}, disabled = false) =>
    new Pressable(new Text(label, 'bodyM'), disabled ? null : pressed, { label, disabled }) as never;
  const controls = (...children: unknown[]) => {
    const column = new Column(4);
    for (const child of children) if (child !== null) column.add(child as never);
    return column as never;
  };
  const layers = (...children: unknown[]) => {
    const stack = new Stack();
    for (const child of children) if (child !== null) stack.add(child as never);
    return stack as never;
  };

  /** A control of an app's own: a component around the press. */
  class OwnControl extends StatelessComponent {
    build(): never {
      return pressable('Own');
    }
  }

  /** A page the cases build by hand, one step at a time. */
  class Page extends StatefulComponent {
    step = 0;

    constructor(private readonly draw: (page: Page) => never) {
      super();
    }

    change(step: number): void {
      this.setState(() => (this.step = step));
    }

    build(): never {
      return this.draw(this);
    }
  }

  const settled = async () => {
    for (let i = 0; i < 4; i++) await new Promise<void>((resolve) => requestAnimationFrame(() => resolve()));
  };
  const labelled = (label: string) => document.querySelector(`[aria-label="${label}"]`) as HTMLElement;
  /** The page, with the focus on the control named `label`, pressed. */
  const pressed = async (label: string, draw: (page: Page) => never) => {
    const host = document.createElement('div');
    document.body.appendChild(host);
    new Page(draw).mount(host);
    await settled();
    await press(label);
  };
  const press = async (label: string) => {
    labelled(label).focus();
    labelled(label).click();
    await settled();
  };

  beforeEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
  });

  afterEach(() => resetFocusManager());

  it.each([
    ['a link', () => new Link('/terms', new Text('Terms', 'bodyM') as never)],
    ["a control of the app's own", () => new OwnControl()],
  ])('starts on %s its autofocus is around, not on its first control', async (_, control) => {
    const second = new FocusNode();
    await pressed('Open', (page) =>
      layers(
        controls(pressable('Open', () => page.change(1))),
        page.step === 0
          ? null
          : new Overlay(controls(pressable('First'), new Focus(control() as never, second, true), pressable('Last')), true, 'Terms'),
      ),
    );
    expect(second.hasFocus).toBe(true);
    expect(document.activeElement).not.toBe(labelled('First'));
  });

  it('a layer that takes the first one’s place gives the focus back to what opened the first', async () => {
    await pressed('Open', (page) =>
      layers(
        controls(pressable('Before'), pressable('Open', () => page.change(1))),
        page.step === 1 ? new Overlay(pressable('Next', () => page.change(2)), true, 'One', false, true, null, { key: 'one' }) : null,
        page.step === 2 ? new Overlay(pressable('Done', () => page.change(0)), true, 'Two', false, true, null, { key: 'two' }) : null,
      ),
    );
    expect(document.activeElement).toBe(labelled('Next'));
    await press('Next');
    expect(document.activeElement).toBe(labelled('Done'));
    await press('Done');
    expect(document.activeElement).toBe(labelled('Open'));
  });

  /** A text field that takes the keyboard as it appears. */
  const field = (label: string) =>
    new TextEntry('', null, label, null, false, false, null, false, null, null, 'text', null, 'bodyL', true);

  it('a dialog with an autofocused field starts in the field, not on its safe action', async () => {
    setPhotonTheme(photonTheme);
    const draw = (page: Page) =>
      layers(
        controls(pressable('Open', () => page.change(1))),
        page.step === 0
          ? null
          : new Dialog(new Text('Rename the card', 'title'), field('Name'), [
              new DialogAction(new Text('Cancel', 'label'), () => page.change(0), 'ghost'),
              new DialogAction(new Text('Save', 'label'), () => page.change(0)),
            ]),
      );
    const host = document.createElement('div');
    document.body.appendChild(host);
    new Page(draw).mount(host);
    await settled();

    await press('Open');
    expect(document.activeElement).toBe(labelled('Name'));
  });

  it('a wizard’s step with an autofocused field gives the focus back to what opened the first', async () => {
    const draw = (page: Page) =>
      layers(
        controls(pressable('Before'), pressable('Open', () => page.change(1))),
        page.step === 1 ? Object.assign(new Overlay(pressable('Next', () => page.change(2))), { key: 'one' }) : null,
        page.step === 2 ? Object.assign(new Overlay(controls(field('Name'), pressable('Done', () => page.change(0)))), { key: 'two' }) : null,
      );
    const host = document.createElement('div');
    document.body.appendChild(host);
    new Page(draw).mount(host);
    await settled();

    await press('Open');
    await press('Next');
    expect(document.activeElement).toBe(labelled('Name'));
    await press('Done');
    expect(document.activeElement).toBe(labelled('Open'));
  });

  it('a layer kept mounted while closed starts on its autofocus each time it opens, and asks for nothing closed', async () => {
    const keep = new FocusNode();
    const beside = new FocusNode();
    const draw = (page: Page) =>
      layers(
        new Overlay(
          controls(pressable('Delete', () => page.change(0)), new Focus(pressable('Keep', () => page.change(0)), keep, true)),
          true,
          'Delete it?',
          false,
          page.step === 1,
          new TransitionSpec(StyleChannels.opacity),
        ),
        controls(pressable('Open', () => page.change(1)), new Focus(pressable('Beside'), beside, true)),
      );
    const host = document.createElement('div');
    document.body.appendChild(host);
    new Page(draw).mount(host);
    await settled();
    expect(beside.hasFocus, 'the closed layer, drawn first, takes no autofocus of the page').toBe(true);

    for (const time of ['first', 'second']) {
      await press('Open');
      expect(keep.hasFocus, `the ${time} time it opens`).toBe(true);
      await press('Keep');
      expect(document.activeElement).toBe(labelled('Open'));
    }
  });

  it('two dialogs opened by one change each start on their safe action, the lower one once the upper has closed', async () => {
    setPhotonTheme(photonTheme);
    const dialog = (title: string, safe: string, close: () => void) =>
      new Dialog(new Text(title, 'title'), new Text('It goes for good.', 'bodyM'), [
        new DialogAction(new Text('Delete', 'label'), () => {}, 'destructive'),
        new DialogAction(new Text(safe, 'label'), close, 'ghost'),
      ]);
    const said = () => document.activeElement?.textContent;
    await pressed('Open', (page) =>
      layers(
        controls(pressable('Open', () => page.change(1)), pressable('Beside')),
        page.step === 1 || page.step === 2 ? dialog('Delete the board?', 'Keep the board', () => page.change(3)) : null,
        page.step === 1 ? dialog('Delete the card?', 'Keep the card', () => page.change(2)) : null,
      ),
    );
    expect(said()).toBe('Keep the card');
    (document.activeElement as HTMLElement).click();
    await settled();
    expect(said(), 'the lower one starts where it says, not on its first control').toBe('Keep the board');
    (document.activeElement as HTMLElement).click();
    await settled();
    expect(document.activeElement).toBe(labelled('Open'));
  });

  it('an opener the change that opens the layer disables gets the focus back once it may take it', async () => {
    const keyed = (node: never, key: string) => Object.assign(node as object, { key }) as never;
    await pressed('Send', (page) =>
      layers(
        controls(
          page.step === 2 ? keyed(pressable('Sent'), 'sent') : null,
          keyed(pressable('Before'), 'before'),
          keyed(pressable('Send', () => page.change(1), page.step === 1), 'send'),
        ),
        page.step === 1 ? new Overlay(pressable('Yes', () => page.change(2)), true, 'Send?') : null,
      ),
    );
    await press('Yes');
    expect(document.activeElement).toBe(labelled('Send'));
  });

  it('an opener that became disabled gives the control at its place', async () => {
    await pressed('Send', (page) =>
      layers(
        controls(pressable('Before'), pressable('Send', () => page.change(1), page.step === 2), pressable('After')),
        page.step === 1 ? new Overlay(pressable('Yes', () => page.change(2)), true, 'Send?') : null,
      ),
    );
    await press('Yes');
    expect(document.activeElement).toBe(labelled('After'));
  });

  it('a request made as the layer closes wins over the return', async () => {
    const after = new FocusNode();
    await pressed('Open', (page) =>
      layers(
        controls(pressable('Open', () => page.change(1)), pressable('Between'), new Focus(pressable('After'), after)),
        page.step === 0
          ? null
          : new Overlay(
              pressable('Go on', () => {
                page.change(0);
                after.requestFocus();
              }),
              true,
              'Go on?',
            ),
      ),
    );
    await press('Go on');
    expect(document.activeElement).toBe(labelled('After'));
  });
});

describe('§10 a layer whose marker no lowering of the page wrote', () => {
  // The modal layer's Tab walk is the focus manager's closed-loop scope (#1897). The browser's lowering is not the only
  // writer of the marker: the server writes it too, and so can markup the SDK does not own. The layer installs the driver
  // when it opens, through the installer the driver's module hands `dom/focus-commit.ts` when it loads.
  beforeEach(() => {
    document.body.innerHTML = '';
    resetFocusManager();
  });

  afterEach(() => resetFocusManager());

  it('installs the driver when it opens, so Tab cycles inside it', () => {
    document.body.appendChild(button('Behind'));
    const first = button('Cancel');
    const last = button('Confirm');
    document.body.appendChild(layer(first, last));
    commitFocus();

    last.focus();
    const forward = tab();
    expect(forward.defaultPrevented, 'the page behind must not be reachable').toBe(true);
    expect(document.activeElement, 'Tab wraps to the first focusable').toBe(first);
  });
});

describe('§10 the first modal layer of a page that has not loaded the focus driver', () => {
  // The driver is not the core's (#1897): a page that builds no `Focus`, `FocusScope` or `Overlay` never downloads the
  // walk, the twins it runs or their records, so the first layer of markup no lowering wrote asks for the driver's module,
  // and the focus goes in once it has arrived. A fresh module graph is read here, as a page's first load reads it: the
  // runtime's aggregator, then the light module the pass's end calls.
  const page = async (offline = false) => {
    vi.resetModules();
    if (offline)
      vi.doMock('./focus-manager', () => {
        throw new Error('offline');
      });
    await import('../shared/runtime-exports');
    const light = await import('./focus-commit');
    document.body.innerHTML = '';
    light.resetFocusCommit();
    expect(light.focusDriverLoading(), 'nothing asks for the driver before a layer opens').toBeNull();
    const opener = button('Delete one');
    document.body.appendChild(opener);
    opener.focus();
    const first = button('Cancel');
    const last = button('Confirm');
    const dialog = layer(first, last);
    document.body.appendChild(dialog);
    light.commitFocus();
    const loading = light.focusDriverLoading();
    expect(loading, 'the aggregator loaded no driver, so the layer asks for its module').not.toBeNull();
    return { light, opener, first, last, dialog, arrived: loading as Promise<void> };
  };
  const nextFrame = () => new Promise<void>((resolve) => requestAnimationFrame(() => resolve()));

  afterEach(async () => {
    vi.doUnmock('./focus-manager');
    (await import('./focus-manager')).resetFocusManager();
    (await import('./focus-commit')).resetFocusCommit();
  });

  it('asks for the driver when it opens, takes the focus once it has arrived, and gives it back to its opener', async () => {
    const { light, opener, first, last, dialog, arrived } = await page();
    await arrived;
    await nextFrame();
    expect(document.activeElement, 'the layer starts on its first control').toBe(first);

    last.focus();
    const forward = tab();
    expect(forward.defaultPrevented, 'the page behind must not be reachable').toBe(true);
    expect(document.activeElement, 'Tab wraps to the first focusable').toBe(first);

    dialog.remove();
    light.commitFocus();
    expect(document.activeElement, 'what had the focus when the layer opened gets it back').toBe(opener);
  });

  it('holds a focus that lands behind it on itself until the driver arrives, then starts on its first control', async () => {
    const { light, opener, first, dialog, arrived } = await page();
    const behind = button('Behind');
    document.body.insertBefore(behind, dialog);
    behind.focus();
    expect(document.activeElement, 'the page behind keeps no focus').toBe(dialog);

    await arrived;
    await nextFrame();
    expect(document.activeElement).toBe(first);
    behind.focus();
    expect(document.activeElement, 'the driver keeps the focus inside from here on').toBe(first);

    dialog.remove();
    light.commitFocus();
    expect(document.activeElement).toBe(opener);
  });

  it('gives the focus back when the layer closes before the driver arrives, and forgets what opened it', async () => {
    const { light, opener, dialog, arrived } = await page();
    opener.blur();
    dialog.remove();
    light.commitFocus();
    expect(document.activeElement, 'what opened the layer gets the focus back').toBe(opener);

    const other = button('Other');
    document.body.appendChild(other);
    other.focus();
    const confirm = button('Yes');
    const second = layer(confirm);
    document.body.appendChild(second);
    light.commitFocus();
    await arrived;
    await nextFrame();
    expect(document.activeElement).toBe(confirm);
    second.remove();
    light.commitFocus();
    expect(document.activeElement, 'the second layer gives it back to what opened the second').toBe(other);
  });

  it('keeps what opened a layer when another replaces it before the driver arrives', async () => {
    const { light, opener, dialog, arrived } = await page();
    // A click behind holds the focus on the layer until the module is there, and the next pass swaps the layer.
    const behind = button('Behind');
    document.body.insertBefore(behind, dialog);
    behind.focus();
    expect(document.activeElement, 'the focus is held on the layer').toBe(dialog);
    const confirm = button('Yes');
    const second = layer(confirm);
    dialog.replaceWith(second);
    light.commitFocus();
    await arrived;
    await nextFrame();
    expect(document.activeElement).toBe(confirm);

    second.remove();
    light.commitFocus();
    expect(document.activeElement).toBe(opener);
  });

  it('leaves the focus where the app put it as the layer closed before the driver arrived', async () => {
    const { light, dialog, arrived } = await page();
    const other = button('Other');
    document.body.appendChild(other);
    dialog.remove();
    other.focus();
    light.commitFocus();
    expect(document.activeElement).toBe(other);
    await arrived;
    expect(document.activeElement, 'the driver finds no layer and moves nothing').toBe(other);
  });

  it('asks again after a load that failed, and still gives the focus back to what opened it', async () => {
    const { light, opener, first, dialog, arrived } = await page(true);
    const behind = button('Behind');
    document.body.insertBefore(behind, dialog);
    behind.focus();
    expect(document.activeElement, 'the page behind keeps no focus').toBe(dialog);
    await arrived;
    expect(light.focusDriverLoading(), 'the load failed, and the next pass may ask again').toBeNull();

    vi.doUnmock('./focus-manager');
    light.commitFocus();
    await light.focusDriverLoading();
    await nextFrame();
    expect(document.activeElement).toBe(first);

    dialog.remove();
    light.commitFocus();
    expect(document.activeElement, 'the focus was held on the layer when the driver was asked for again').toBe(opener);
  });
});
