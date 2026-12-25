/**
 * A subtree the page drew, kept so that a later drawing of it ALONE can stand in its place (#2751).
 *
 * What stands around a subtree acts on it once it is lowered: a control lifts the first box it holds, an excluded
 * reading takes its Tab stops, a merged one numbers and hides its parts, a label's id is written where a field reads
 * it. A subtree lowered alone carries none of that. So the page's own drawing is kept twice: each node as the
 * subtree's own lowering left it, and the node itself, which what stands around went on to change. The difference is
 * done again to each node of the new drawing (`replay`, lowered-records.ts).
 *
 * That holds while what stands around would do the same again, which it decides by the kind of thing it finds there and
 * never by its look: which elements stand where, what each one says it is, whether it says anything, and whether the
 * box it hands its parent fills. While those are what they were, the drawing carries over, whatever moved in it. When
 * one is not, only a lowering of what stands around can say what it does now, and that holds for a subtree nothing wrote
 * on as well: a scroll view that found a button inside took no Tab stop of its own, and wrote nothing.
 */

import type { HtmlNode } from '../core/types';
import { drawsNoBox } from './lowering/containers';
import {
  replay,
  rulesOn,
  snapshotOf,
  unchanged,
  type RootRule,
  type RootSnapshot,
} from './lowered-records';
import { partOf } from './naming-parts';
import { atomicDeclaration } from './style-atomizer';

/** A node of the subtree, and whether only elements that draw no box stand between it and what is around. */
interface Place {
  readonly node: HtmlNode;
  readonly outermost: boolean;
}

/** A node as the subtree's own lowering left it, and the rules what stands around went on to write on it by. */
interface Own {
  readonly kind: string;
  readonly snapshot: RootSnapshot;
  readonly rules: readonly RootRule[];
}

/** The attributes whose VALUE says what an element is. Of any other, that it is there and whether it says anything. */
const KINDS: ReadonlySet<string> = new Set([
  'role',
  'type',
  'tabindex',
  'aria-hidden',
  'aria-disabled',
  'contenteditable',
]);

/** What only styles an element. */
const LOOKS: ReadonlySet<string> = new Set(['class', 'style']);

export class DrawnSubtree {
  private readonly places: readonly Place[];
  private readonly own: readonly Own[];
  /** The places what stands around acted on: read once what draws the page is done with it. */
  private touched: readonly number[] | null = null;

  /** Taken of `root` as its own lowering returns, before anything above has acted on it. */
  constructor(root: HtmlNode | null) {
    this.places = placesOf(root);
    this.own = this.places.map((place) => ({
      kind: kindOf(place),
      snapshot: snapshotOf(place.node),
      rules: rulesOn(place.node),
    }));
  }

  /**
   * Does to `next`, the subtree lowered alone, what stands around did to this one. False when what it would do now
   * cannot be said from here.
   */
  carryTo(next: HtmlNode | null): boolean {
    const touched = (this.touched ??= this.whereTouched());
    const places = placesOf(next);
    if (places.length !== this.own.length) return false;
    if (!places.every((place, i) => kindOf(place) === this.own[i].kind)) return false;
    return touched.every((i) => {
      const { snapshot, rules } = this.own[i];
      return replay({ root: this.places[i].node, snapshot, rules }, places[i].node) !== undefined;
    });
  }

  private whereTouched(): readonly number[] {
    const { places, own } = this;
    // A rule that found nothing to change here may find something in the next drawing.
    return [...places.keys()].filter(
      (i) => own[i].rules.length > 0 || !unchanged(places[i].node, own[i].snapshot),
    );
  }
}

/** The nodes of a subtree in reading order. A picture is one of them, whatever it is drawn with. */
function placesOf(root: HtmlNode | null): readonly Place[] {
  const places: Place[] = [];
  const walk = (node: HtmlNode, outermost: boolean): void => {
    places.push({ node, outermost });
    if (node.tag === 'svg') return;
    const through = outermost && drawsNoBox(node);
    for (const child of node.children) walk(child, through);
  };
  if (root) walk(root, true);
  return places;
}

/** Everything about a node that what stands around it decides by. */
function kindOf({ node, outermost }: Place): string {
  const says = Object.keys(node.attributes)
    .filter((name) => node.attributes[name] !== undefined && !LOOKS.has(name))
    .sort()
    .map((name) => {
      const value = String(node.attributes[name]);
      if (KINDS.has(name)) return `${name}=${value}`;
      return value.trim() ? name : `${name}=`;
    });
  const inside = node.tag === 'svg' ? 0 : node.children.length;
  const text = !node.textContent?.trim();
  const room = outermost ? roomOf(node) : '';
  return [node.tag, partOf(node), inside, text, ...says, room].join(' ');
}

/** What a box asks its parent for, where a parent can read it: all of an axis, a length of its own, or neither. */
function roomOf(node: HtmlNode): string {
  const extent = (prop: string): string => {
    const value = atomicDeclaration(node, prop)?.trim();
    if (value === undefined || value === '100%') return value ?? '';
    return /(px|vh|vw)$|^calc\(/.test(value) ? 'length' : value;
  };
  return [
    drawsNoBox(node),
    atomicDeclaration(node, 'display'),
    extent('width'),
    extent('height'),
    atomicDeclaration(node, 'max-width'),
  ].join();
}
