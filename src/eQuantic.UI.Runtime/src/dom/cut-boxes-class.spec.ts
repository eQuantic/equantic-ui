import { afterEach, describe, expect, it } from 'vitest';
import { lowerVisualNode } from '../shared/lowering';
import type { VisualNodeValue } from '../shared/nodes';
import { photonTheme } from '../shared/design-system.generated';
import {
  atomicClass,
  declarationFor,
  hashState,
  resetAtomizerForTests,
} from '../shared/style-atomizer';
import { scheduleCutBoxReturn } from './cut-boxes';

/** The names the hash of what a cut box declares proposes: the first, and the one a registry gives where that is taken. */
const [FIRST, NEXT] = [0, 1].map((probe) =>
  atomicClass(hashState(declarationFor('overflow', 'hidden')), probe),
);

/** The page's sheet as a server wrote it, for a registry that has named nothing. */
function served(rules: string): void {
  document.getElementById('eq-atomic')?.remove();
  resetAtomizerForTests();
  const sheet = document.createElement('style');
  sheet.id = 'eq-atomic';
  sheet.textContent = rules;
  document.head.append(sheet);
}

/** A box of the class the lowering of a box with that style writes, that a browser scrolled to the button in it. */
function scrolledBox(style: object): HTMLElement {
  const lowered = lowerVisualNode({ nodeKind: 'box', style } as unknown as VisualNodeValue, {
    textPrimary: photonTheme.textPrimary,
  });
  const box = document.createElement('div');
  box.className = lowered.attributes['class'] ?? '';
  box.append(document.createElement('button'));
  document.body.append(box);
  box.querySelector('button')?.focus();
  box.scrollLeft = 40;
  box.dispatchEvent(new Event('scroll'));
  return box;
}

/** A class belongs to one declaration, so the hash of a cut box's is not always the class it has (#1947). */
describe('a box that cuts is found by the class the registry gave it, where another declaration holds the first name', () => {
  afterEach(() => {
    document.body.innerHTML = '';
  });

  it.each([
    ['the server had named it', `.${FIRST}{opacity:0.5}.${NEXT}{overflow:hidden}`],
    ['the page names it', `.${FIRST}{opacity:0.5}`],
  ])('and only that box goes back to its start: %s', (_, rules) => {
    served(rules);
    scheduleCutBoxReturn();
    const other = scrolledBox({ opacity: 0.5 });
    const cut = scrolledBox({ clip: true });
    expect([...other.classList], 'the other declaration holds the first name').toContain(FIRST);
    expect([...cut.classList], 'and the cut has the next').toContain(NEXT);

    (document.activeElement as HTMLElement).blur();

    expect(cut.scrollLeft, 'the box that cuts').toBe(0);
    expect(other.scrollLeft, 'the one that does not').toBe(40);
  });
});
