import { describe, expect, it } from 'vitest';
import { lowerVisualNode } from './lowering';
import type { LoweringContext } from './lowering';
import { photonTheme } from './design-system.generated';
import type { HtmlNode } from '../core/types';
import { beginParts, containerLowered, controlLowered, inPartsWalk, otherLowered, partLowered } from './naming-parts';
import { lowerRecorded, patchableAt, recordOf } from './lowered-records';
import type { Element as Position } from './components/Element';
import { Overlay } from './overlay-nodes';
import {
  Anchored,
  Column,
  Control,
  DescriptionPart,
  Group,
  LabelPart,
  Positioned,
  Pressable,
  Row,
  Stack,
  Text,
  TextEntry,
} from './vocabulary';
import type { VisualNodeValue } from './nodes';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

const text = (content: string) => new Text(content, 'bodyM', photonTheme.textPrimary);
const column = (...children: unknown[]) => {
  const node = new Column(8);
  for (const child of children) node.add(child as never);
  return node;
};
const line = (...children: unknown[]) => {
  const node = new Row(8);
  for (const child of children) node.add(child as never);
  return node;
};
const lower = (node: unknown) => lowerVisualNode(node as VisualNodeValue, ctx);

/** Every element of a lowered tree, outermost first. */
function* walk(node: HtmlNode): Generator<HtmlNode> {
  yield node;
  for (const child of node.children) yield* walk(child);
}

/** The text a node holds, as a reader would read a part named by `aria-labelledby`. */
function said(node: HtmlNode): string {
  if (node.tag === '#text') return node.textContent ?? '';
  return node.children.map(said).join(node.tag === 'div' ? ' ' : '');
}

/** The first element of `tree` with `role`. */
function withRole(tree: HtmlNode, role: string): HtmlNode {
  const found = [...walk(tree)].find((node) => node.attributes['role'] === role);
  expect(found, `an element with role="${role}"`).toBeDefined();
  return found!;
}

/** The words a dialog's `aria-labelledby` points at in `tree`, or null when it has none. */
function titleOf(dialog: HtmlNode, tree: HtmlNode): string | null {
  const ids = dialog.attributes['aria-labelledby'];
  if (ids === undefined) return null;
  const byId = new Map<string, HtmlNode>();
  for (const node of walk(tree)) if (node.attributes['id']) byId.set(node.attributes['id'], node);
  return ids
    .split(' ')
    .filter((id) => id)
    .map((id) => said(byId.get(id)!))
    .join(' ')
    .replace(/\s+/g, ' ')
    .trim();
}

/** The words the ids `attribute` of `target` lists point at in `tree`, or null when it lists none. */
function referenced(target: HtmlNode, tree: HtmlNode, attribute: string): string | null {
  const ids = target.attributes[attribute];
  if (ids === undefined) return null;
  const byId = new Map<string, HtmlNode>();
  for (const node of walk(tree)) if (node.attributes['id']) byId.set(node.attributes['id'], node);
  return ids
    .split(' ')
    .filter((id) => id)
    .map((id) => said(byId.get(id)!))
    .join(' ')
    .replace(/\s+/g, ' ')
    .trim();
}

/** The `<input>` of a lowered tree. */
function input(tree: HtmlNode): HtmlNode {
  const found = [...walk(tree)].find((node) => node.tag === 'input');
  expect(found, 'an input').toBeDefined();
  return found!;
}

/**
 * The browser's half of the parts that name and describe their nearest nameable (#1916; C# twin: NamingParts, held to
 * the same markup by the component-parity fixture). What the fixture cannot say is drawn here: a dialog panel, the
 * nearest layer, two parts, a field and its own label, a part the fields beside it leave to a container, the refusal,
 * and a component a part writes into from above.
 */
describe('the part that names a dialog, on the web', () => {
  it('names a modal layer by the words of a composite part', () => {
    const tree = lower(new Overlay(column(new LabelPart(line(text('Rename'), text('file'))), text('The name is shared.'))));
    const dialog = withRole(tree, 'dialog');
    expect(titleOf(dialog, tree)).toBe('Rename file');
  });

  it('lists two parts in reading order', () => {
    const tree = lower(new Overlay(column(new LabelPart(text('Step 2')), new LabelPart(text('Payment')))));
    const dialog = withRole(tree, 'dialog');
    expect(dialog.attributes['aria-labelledby']!.split(' ')).toHaveLength(2);
    expect(titleOf(dialog, tree)).toBe('Step 2 Payment');
  });

  it('keeps the label beside the parts, for the browser to fall back on', () => {
    const tree = lower(new Overlay(new LabelPart(text('Rename file')), true, 'Settings'));
    const dialog = withRole(tree, 'dialog');
    expect(dialog.attributes['aria-label']).toBe('Settings');
    expect(titleOf(dialog, tree)).toBe('Rename file');
  });

  it('names only the nearest layer, so a part inside a toast names neither', () => {
    const tree = lower(
      new Overlay(new Overlay(new LabelPart(text('Saved')), false), true, 'Editor'),
    );
    const dialog = withRole(tree, 'dialog');
    expect(dialog.attributes['aria-labelledby']).toBeUndefined();
    expect(dialog.attributes['aria-label']).toBe('Editor');
  });

  it('names a closed layer nothing, as it is no dialog right now', () => {
    const tree = lower(new Overlay(new LabelPart(text('Rename file')), true, null, false, false));
    expect(tree.attributes['role']).toBeUndefined();
    expect(tree.attributes['aria-labelledby']).toBeUndefined();
  });

  it('names a dialog panel by its part, and a menu panel by none', () => {
    const panel = () => column(new LabelPart(text('Pick a day')), text('July'));
    const trigger = () => new Pressable(text('Pick'), () => {});
    const dialogTree = lower(new Anchored(trigger(), panel(), 'bottomStart', null, 4, true, null, false, false, 'dialog'));
    const dialog = withRole(dialogTree, 'dialog');
    expect(titleOf(dialog, dialogTree)).toBe('Pick a day');

    const menuTree = lower(new Anchored(trigger(), panel(), 'bottomStart', null, 4, true, null, false, false, 'menu'));
    expect(withRole(menuTree, 'menu').attributes['aria-labelledby']).toBeUndefined();
  });

  it('reads a part inside a part once, as words of the outer one', () => {
    const tree = lower(new Overlay(column(new LabelPart(line(new LabelPart(text('Rename')), text('file'))))));
    const dialog = withRole(tree, 'dialog');
    expect(dialog.attributes['aria-labelledby']!.split(' ')).toHaveLength(1);
    expect(titleOf(dialog, tree)).toBe('Rename file');
  });

  it('gives a part outside every layer no id', () => {
    const tree = lower(new LabelPart(text('Orders')));
    expect([...walk(tree)].some((node) => node.attributes['id'] !== undefined)).toBe(false);
  });

});

describe('the parts that name and describe a field, a group and a check, on the web', () => {
  it('names a field by the label beside it, and describes it after its own description', () => {
    const tree = lower(
      column(
        new LabelPart(text('Email')),
        new TextEntry('', null, null, null, false, false, 'Required'),
        new DescriptionPart(text('We never share it.')),
      ),
    );
    const entry = input(tree);
    expect(referenced(entry, tree, 'aria-labelledby')).toBe('Email');
    expect(referenced(entry, tree, 'aria-describedby')).toBe('Required We never share it.');
  });

  it('leaves a field that names itself to its label, so a dialog title names the dialog', () => {
    const tree = lower(
      new Overlay(column(new LabelPart(text('Rename file')), new TextEntry('notes.txt', null, 'Name'))),
    );
    expect(input(tree).attributes['aria-labelledby']).toBeUndefined();
    expect(referenced(withRole(tree, 'dialog'), tree, 'aria-labelledby')).toBe('Rename file');
  });

  it('names a group by its part', () => {
    const tree = lower(new Group(column(new LabelPart(text('Shipping')), text('Two days'))));
    expect(referenced(withRole(tree, 'group'), tree, 'aria-labelledby')).toBe('Shipping');
  });

  it('names a checkbox by the part beside it', () => {
    const tree = lower(
      line(new Pressable(text(''), () => {}, null, true, false, null, 'checkbox'), new LabelPart(text('I accept'))),
    );
    expect(referenced(withRole(tree, 'checkbox'), tree, 'aria-labelledby')).toBe('I accept');
  });

  it('names no control in another branch once the fields beside it named themselves', () => {
    const tree = lower(
      column(
        column(new LabelPart(text('Contact')), new TextEntry('', null, 'Name')),
        new Pressable(text('Remember me'), () => {}, null, false, false, null, 'checkbox'),
      ),
    );
    expect(withRole(tree, 'checkbox').attributes['aria-labelledby']).toBeUndefined();
  });

  it('still names the dialog around a part the fields beside it left waiting', () => {
    const tree = lower(
      new Overlay(
        column(
          column(new LabelPart(text('Contact')), new TextEntry('', null, 'Name')),
          new Pressable(text('Remember me'), () => {}, null, false, false, null, 'checkbox'),
        ),
      ),
    );
    expect(withRole(tree, 'checkbox').attributes['aria-labelledby']).toBeUndefined();
    expect(referenced(withRole(tree, 'dialog'), tree, 'aria-labelledby')).toBe('Contact');
  });

  // A combobox is a nameable control (#2061; C# twin: NamingPartsNameAComboboxTests).
  const combobox = (label?: string) =>
    new Anchored(new Pressable(text('Lisbon'), () => {}, label ?? null), column(), 'bottomStart', null, 4, false, null, false, false, 'listbox');

  it('names a combobox by the part beside it', () => {
    const tree = lower(column(new LabelPart(line(text('City'))), combobox()));
    expect(referenced(withRole(tree, 'combobox'), tree, 'aria-labelledby')).toBe('City');
  });

  it('leaves a combobox that names itself to its label, so a dialog title names the dialog', () => {
    const tree = lower(new Overlay(column(new LabelPart(text('Book a slot')), combobox('Arrival'))));
    expect(withRole(tree, 'combobox').attributes['aria-labelledby']).toBeUndefined();
    expect(referenced(withRole(tree, 'dialog'), tree, 'aria-labelledby')).toBe('Book a slot');
  });

  it('refuses a part beside a combobox and a field, in the words every producer uses', () => {
    expect(() => lower(column(new LabelPart(text('When')), combobox(), new TextEntry('', null)))).toThrow(
      /A LabelPart reaches a column holding 2 controls it could name/,
    );
  });

  it('refuses a part beside two fields it could name, in the words every producer uses', () => {
    expect(() =>
      lower(column(new LabelPart(text('Email')), new TextEntry('', null), new TextEntry('', null))),
    ).toThrow(/A LabelPart reaches a column holding 2 controls it could name/);
  });
  // A name and a description are two channels (#1609; C# twin: NamingPartsDescribeASelfNamedControlTests).
  it('describes a field that names itself by the description beside it in its own node', () => {
    const tree = lower(
      column(new TextEntry('', null, 'Name'), new DescriptionPart(text('Letters and digits.'))),
    );
    const entry = input(tree);
    expect(entry.attributes['aria-label']).toBe('Name');
    expect(entry.attributes['aria-labelledby']).toBeUndefined();
    expect(referenced(entry, tree, 'aria-describedby')).toBe('Letters and digits.');
  });

  it("moves a dialog's description standing in the one node with a field that names itself onto the field", () => {
    const tree = lower(
      new Overlay(
        column(
          new LabelPart(text('Rename file')),
          new DescriptionPart(text('The name is shared.')),
          new TextEntry('', null, 'Name'),
        ),
      ),
    );
    expect(referenced(input(tree), tree, 'aria-describedby')).toBe('The name is shared.');
    expect(withRole(tree, 'dialog').attributes['aria-describedby']).toBeUndefined();
    expect(referenced(withRole(tree, 'dialog'), tree, 'aria-labelledby')).toBe('Rename file');
  });

  it("keeps a dialog's description that stands beside the field's own node", () => {
    const tree = lower(
      new Overlay(
        column(
          new LabelPart(text('Rename file')),
          new DescriptionPart(text('The name is shared.')),
          column(new LabelPart(text('Name')), new TextEntry('', null)),
        ),
      ),
    );
    expect(input(tree).attributes['aria-describedby']).toBeUndefined();
    expect(referenced(withRole(tree, 'dialog'), tree, 'aria-describedby')).toBe('The name is shared.');
  });

  it('leaves a description beside two fields that name themselves to the dialog, refusing nothing', () => {
    const tree = lower(
      new Overlay(
        column(
          new DescriptionPart(text('Both are required.')),
          new TextEntry('', null, 'First'),
          new TextEntry('', null, 'Last'),
        ),
      ),
    );
    expect(referenced(withRole(tree, 'dialog'), tree, 'aria-describedby')).toBe('Both are required.');
    for (const field of [...walk(tree)].filter((node) => node.tag === 'input'))
      expect(field.attributes['aria-describedby']).toBeUndefined();
  });
});

/**
 * A part that names its container only (`namesContainer`, C# `LabelPart.NamesContainer`): a dialog's title names the
 * dialog and no field beside it, labelled or not, and two fields make no refusal (C# twin:
 * NamingPartsNameAContainerOnlyTests).
 */
describe('the part that names only its container, on the web', () => {
  const dialog = (namesContainer: boolean, entries: number) =>
    new Overlay(
      column(
        new LabelPart(text('Rename file'), namesContainer),
        ...Array.from({ length: entries }, () => new TextEntry('', null)),
      ),
    );

  it('names the dialog, and an unlabelled entry takes nothing', () => {
    const tree = lower(dialog(true, 1));
    expect(referenced(withRole(tree, 'dialog'), tree, 'aria-labelledby')).toBe('Rename file');
    expect(input(tree).attributes['aria-labelledby']).toBeUndefined();
  });

  it('names the dialog beside two unlabelled entries, and refuses nothing', () => {
    const tree = lower(dialog(true, 2));
    expect(referenced(withRole(tree, 'dialog'), tree, 'aria-labelledby')).toBe('Rename file');
    for (const field of [...walk(tree)].filter((node) => node.tag === 'input'))
      expect(field.attributes['aria-labelledby']).toBeUndefined();
  });

  it('names the entry when it is not flagged, as it always did', () => {
    const tree = lower(dialog(false, 1));
    expect(referenced(input(tree), tree, 'aria-labelledby')).toBe('Rename file');
    expect(withRole(tree, 'dialog').attributes['aria-labelledby']).toBeUndefined();
  });
});

describe('a component a part writes into from above', () => {
  const host = (): HtmlNode => ({ tag: 'div', attributes: {}, events: {}, children: [] });
  const position = (parent: Position | null = null) =>
    ({ parent, configuration: { nodeKind: 'component' } }) as unknown as Position;

  /** A page whose dialog is named by a title its own component lowers, as a layer's title of the app's own is. */
  function titledPage(page: Position, title: Position, titleInside: boolean) {
    inPartsWalk(() =>
      lowerRecorded(page, null, () => {
        const dialog = host();
        const mark = beginParts();
        const titleRoot = lowerRecorded(title, null, () => {
          const titleMark = beginParts();
          const part = host();
          partLowered(beginParts(), false, part, 'eq-label-r-0', false);
          if (!titleInside) return part;
          const own = host();
          own.children.push(part);
          containerLowered(titleMark, own);
          return own;
        });
        dialog.children.push(titleRoot!);
        containerLowered(mark, dialog);
        return dialog;
      }),
    );
  }

  it('is marked reached into, so it draws again with the page rather than alone and losing the id', () => {
    const page = position();
    const title = position(page);
    titledPage(page, title, false);
    expect(recordOf(title)!.reachedInto).toBe(true);
    expect(recordOf(page)!.reachedInto).toBe(false);
    expect(patchableAt(title)).toBe(recordOf(page));
  });

  it('is marked reached into when the page part names a field the component lowers', () => {
    const page = position();
    const field = position(page);
    const entry = host();
    inPartsWalk(() =>
      lowerRecorded(page, null, () => {
        const lines = host();
        const mark = beginParts();
        const part = host();
        partLowered(beginParts(), false, part, 'eq-label-r-0', false);
        lines.children.push(part);
        lines.children.push(
          lowerRecorded(field, null, () => {
            controlLowered(beginParts(), entry, false);
            return entry;
          })!,
        );
        otherLowered(mark, 'column');
        return lines;
      }),
    );
    expect(entry.attributes['aria-labelledby']).toBe('eq-label-r-0');
    expect(recordOf(field)!.reachedInto).toBe(true);
    expect(recordOf(page)!.reachedInto).toBe(false);
    expect(patchableAt(field)).toBe(recordOf(page));
  });

  it('stays its own when its part names a nameable inside it', () => {
    const page = position();
    const title = position(page);
    titledPage(page, title, true);
    expect(recordOf(title)!.reachedInto).toBe(false);
    expect(patchableAt(title)).toBe(recordOf(title));
  });

  it('gives a part that reaches nothing no id', () => {
    const part = inPartsWalk(() => {
      const lowered = host();
      partLowered(beginParts(), false, lowered, 'eq-label-r-0', false);
      return lowered;
    });
    expect(part.attributes['id']).toBeUndefined();
  });
});

describe('a label inside its field', () => {
  const inside = () => {
    const stack = new Stack();
    stack.add(new Positioned(new LabelPart(text('Email')), 0, null, null, 0));
    stack.add(new TextEntry('', () => {}));
    return column(line(stack, new Pressable(text('x'), () => {}, 'Clear')), new DescriptionPart(text('We never share it')));
  };

  it('inside a control, the line under the field still describes the entry the label named', () => {
    const tree = lower(new Control(inside()));
    const entry = input(tree);
    expect(referenced(entry, tree, 'aria-labelledby')).toBe('Email');
    expect(referenced(entry, tree, 'aria-describedby')).toBe('We never share it');
  });

  it('outside a control the rule stays: the claimed entry takes no description from further up', () => {
    const tree = lower(inside());
    const entry = input(tree);
    expect(referenced(entry, tree, 'aria-labelledby')).toBe('Email');
    expect(referenced(entry, tree, 'aria-describedby')).toBeNull();
  });
});
