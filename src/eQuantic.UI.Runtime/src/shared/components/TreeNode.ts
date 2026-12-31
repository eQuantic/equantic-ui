import { IconGlyph } from "../runtime-exports";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum, singleRestorer as $eq$hydrate$single } from "../../utils/hydrate-scalars";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class TreeNode { declare key: string; declare label: string; declare icon: IconGlyph | null; declare isLeaf: boolean; declare children: TreeNode[] | null; constructor(key: any = null, label: any = null) {this.key = key;this.label = label;this.icon = null;this.isLeaf = false;this.children = null;} equals(o: unknown) { return o instanceof TreeNode && o.constructor === this.constructor && $eq$equals(this.key, o.key) && $eq$equals(this.label, o.label) && $eq$equals(this.icon, o.icon) && $eq$equals(this.isLeaf, o.isLeaf) && $eq$collections$sameItem(this.children, o.children); } with(patch: any): TreeNode { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.key, this.label, this.icon, this.isLeaf, this.children); } static get $hydration() { return { icon: { of: IconGlyph, members: { style: $eq$hydrate$enum, strokeWidth: $eq$hydrate$single } }, children: [TreeNode] }; } toString() { return $eq$text$record(this, 'TreeNode', ['Key', 'Label', 'Icon', 'IsLeaf', ['Children', $eq$text$collection]]); } }
