import { TypeScale } from './value-types';
/**
 * Overlay + Dialog end to end (Phase C slice 1, REAL eqc output): declarative presence — the app
 * SHOWS the dialog by building it and resolves it through action callbacks; the scrim stays a dead
 * click unless dismissible arms it with onDismiss. Cross-pins the C# OverlayDialogRealizerTests.
 */

import { effectiveStyle } from './style-atomizer';
import { describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { photonTheme } from './design-system.generated';
import { lowerVisualNode, tokenValue } from './lowering';
import { setPhotonTheme } from './photon-context';
import { Overlay } from './overlay-nodes';
import { Box, BoxStyle, Column, Text, VisualNode } from './vocabulary';
import { Dialog } from './components/Dialog';
import { DialogAction } from './components/DialogAction';

setPhotonTheme(photonTheme);

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

const lower = (node: unknown) =>
  lowerVisualNode(node as never, {
    textPrimary: photonTheme.textPrimary,
    componentContext: { theme: photonTheme, typeScale: TypeScale.none },
  });

describe('overlay lowering (C# cross-pin)', () => {
  it('lowers to the generated fixed layer with the child inside', () => {
    const node = lower(new Overlay(new Box(new BoxStyle({ width: 10, height: 10 }))));

    expect(node.tag).toBe('div');
    expect(node.attributes['class']).toMatch(/^eq-overlay(?: |$)/);
    expect(effectiveStyle(node)).toBe('');
    expect(node.children).toHaveLength(1);
  });

  it('the transpiled Dialog composes scrim + centered E5 card', () => {
    const node = lower(
      new Dialog(VisualNode.fromString('Delete card?'), VisualNode.fromString('It will be removed.'), [
        new DialogAction(VisualNode.fromString('Keep card'), null, 'ghost'),
        new DialogAction(VisualNode.fromString('Delete'), null, 'destructive'),
      ]),
    );

    expect(node.attributes['class']).toMatch(/^eq-overlay(?: |$)/);
    // Colors/radii now live in atomic RULES the classes reference — assert through the seam.
    const styles = JSON.stringify(
      (function collect(n: typeof node): string[] {
        return [effectiveStyle(n), ...n.children.flatMap((c) => collect(c as typeof node))];
      })(node),
    );
    expect(styles).toContain(tokenValue(photonTheme.scrim));
    expect(styles).toContain('border-radius: 20px');
    expect(styles).toContain('max-width: 480px');
  });
});

/** Confirm flow host: the dialog exists only while state says so. */
class ConfirmHost extends StatefulComponent {
  confirming = false;
  outcome = 'none';

  build(): Column {
    const column = new Column(8);
    column.add(new Text(`outcome:${this.outcome}`, 'caption'));
    if (this.confirming) {
      column.add(
        new Dialog(VisualNode.fromString('Delete card?'), VisualNode.fromString('It will be removed.'), [
          new DialogAction(
            VisualNode.fromString('Keep card'),
            () =>
              this.setState(() => {
                this.outcome = 'kept';
                this.confirming = false;
              }),
            'ghost',
          ),
          new DialogAction(
            VisualNode.fromString('Delete'),
            () =>
              this.setState(() => {
                this.outcome = 'deleted';
                this.confirming = false;
              }),
            'destructive',
          ),
        ]) as never,
      );
    }
    return column as never;
  }

  open(): void {
    this.setState(() => (this.confirming = true));
  }
}

class DismissibleHost extends StatefulComponent {
  open = true;
  dismissed = 0;

  build(): Column {
    const column = new Column(8);
    column.add(new Text(`d:${this.dismissed}`, 'caption'));
    if (this.open) {
      column.add(
        new Dialog(VisualNode.fromString('Sign out?'), VisualNode.fromString('Anytime.'), [new DialogAction(VisualNode.fromString('Stay'))], true, () =>
          this.setState(() => {
            this.dismissed++;
            this.open = false;
          }),
        ) as never,
      );
    }
    return column as never;
  }
}

describe('Dialog end to end (transpiled component, declarative presence)', () => {
  it('appears with state, resolves through an action, and leaves the tree', async () => {
    const container = document.createElement('div');
    document.body.appendChild(container);
    const host = new ConfirmHost();
    host.mount(container);

    expect(container.querySelector('.eq-overlay')).toBeNull();

    host.open();
    await nextFrame();
    expect(container.querySelector('.eq-overlay')).not.toBeNull();
    expect(container.textContent).toContain('Delete card?');

    const scrim = container.querySelector<HTMLButtonElement>('.eq-overlay button')!;
    expect(scrim.disabled).toBe(true);

    const del = [...container.querySelectorAll('button')].find((b) =>
      b.textContent!.includes('Delete'),
    )!;
    del.click();
    await nextFrame();

    expect(container.textContent).toContain('outcome:deleted');
    expect(container.querySelector('.eq-overlay')).toBeNull();

    container.remove();
  });

  it('a dismissible dialog closes on scrim tap through onDismiss', async () => {
    const container = document.createElement('div');
    document.body.appendChild(container);
    new DismissibleHost().mount(container);

    const scrim = container.querySelector<HTMLButtonElement>('.eq-overlay button')!;
    expect(scrim.disabled).toBe(false);

    scrim.click();
    await nextFrame();
    expect(container.textContent).toContain('d:1');
    expect(container.querySelector('.eq-overlay')).toBeNull();

    container.remove();
  });
});
