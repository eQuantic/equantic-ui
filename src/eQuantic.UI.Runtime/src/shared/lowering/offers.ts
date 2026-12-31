/**
 * What a surface offers and explains over what it draws, lowered once for every surface that carries them (C# twin:
 * `WebLoweringVisitor.Text.cs`, `LowerOffers`): the code surface over its code, and the sheet surface over its grid
 * while a formula is typed (#989).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import type { PositionedNode, SurfaceOffers } from '../nodes';
import { writesInto } from '../lowered-records';
import type { LoweringContext } from './registry';
import { spaceValue } from '../css-distances';
import { sectionInEffect, spaceScaleOf } from '../photon-context';
import { element, prependClass, px } from './styles';
import { lowerNode } from './walk';
import { numberItemRows } from './containers';

/**
 * The notes and the list a surface carries, written into `surface` after its door (`input`).
 * <p>
 * Each note stands over what the surface draws and its carets, at its start and top in the surface's coordinates. A
 * note takes the pointer: a press on it is its own, never what the surface draws under it and never the keyboard
 * leaving the door, and a pointer moving over it reaches no model, so a card being read stays open. Its prose wraps:
 * a code surface's `pre` keeps the spaces of its token runs, and a card's message is not one.
 * </p>
 * <p>
 * The list stands at its origin as the door's listbox. Its rows are options, numbered as an Anchored listbox numbers
 * its rows, and the door says it completes from a list, names it and points at the one the keyboard is on. A press on
 * the list is the list's: it never reaches what the surface draws under it (a code's caret, a sheet's cell), and never
 * takes the keyboard from the door. No `aria-expanded`: ARIA allows it on a combobox and not on the textbox a textarea
 * is, and the list it controls and the option it points at already say that one is showing.
 * </p>
 * <p>
 * Answers where each stands in the surface, in the order they are written, which is what draws them over the page
 * (`surface-rooms.ts`).
 * </p>
 */
export function lowerOffers(
  offers: SurfaceOffers,
  surface: HtmlNode,
  input: HtmlNode,
  context: LoweringContext,
  path: string,
  id: string,
): { x: number; y: number }[] {
  const places: { x: number; y: number }[] = [];
  // Where a note is raised is a number of dp, so a step of its place is read on the scale in effect here.
  const scale = spaceScaleOf(sectionInEffect().theme);
  (offers.notes ?? []).forEach((note, at) => {
    const positioned = note as PositionedNode;
    const explained = lowerNode(positioned.child, context, null, `${path}/note/${at}`);
    if (!explained) return;
    const wrapper = element(
      'div',
      {
        position: 'absolute',
        left: spaceValue(positioned.start ?? 0),
        top: spaceValue(positioned.top ?? 0),
        'white-space': 'normal',
      },
      [explained],
    );
    prependClass(wrapper, 'eq-code-note');
    keepThePointer(wrapper);
    surface.children.push(wrapper);
    places.push({ x: scale.resolve(positioned.start ?? 0), y: scale.resolve(positioned.top ?? 0) });
  });

  if (!offers.options) return places;
  const offered = lowerNode(offers.options, context, null, path + '/1');
  if (!offered) return places;
  const listId = `eq-options-${id}`;
  const origin = offers.optionsOrigin ?? { x: 0, y: 0 };
  const list = element(
    'div',
    { position: 'absolute', left: px(origin.x), top: px(origin.y), 'white-space': 'normal' },
    [offered],
  );
  list.attributes['role'] = 'listbox';
  list.attributes['id'] = listId;
  // A textbox does not name the list it controls, as a combobox would, so the list is named after its field (C# twin).
  const name = input.attributes['aria-label'];
  if (name) list.attributes['aria-label'] = name;
  writesInto(list);
  numberItemRows(list, listId, { next: 0 });
  keepThePointer(list);
  input.attributes['aria-autocomplete'] = 'list';
  input.attributes['aria-controls'] = listId;
  const highlighted = offers.highlightedOption ?? -1;
  if (highlighted >= 0) input.attributes['aria-activedescendant'] = `${listId}-${highlighted}`;
  surface.children.push(list);
  places.push({ x: origin.x, y: origin.y });
  return places;
}

/** A press, a move and a release over `owner` are its own: they stop there, and the press's `mousedown` moves no
 * keyboard. */
function keepThePointer(owner: HtmlNode): void {
  const own = ((event: Event) => {
    event.stopPropagation();
    if (event.type === 'mousedown') event.preventDefault();
  }) as unknown as EventHandler;
  owner.events['pointerdown'] = own;
  owner.events['mousedown'] = own;
  owner.events['pointermove'] = own;
  owner.events['pointerup'] = own;
}
