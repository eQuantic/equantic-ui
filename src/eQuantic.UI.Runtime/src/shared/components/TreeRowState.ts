import { TreeNode } from "./TreeNode";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class TreeRowState { declare node: TreeNode; declare level: number; declare expanded: boolean | null; declare selected: boolean; declare busy: boolean; constructor(node: any = null, level: any = 0, expanded: any = null, selected: any = false, busy: any = false) {this.node = node;this.level = level;this.expanded = expanded;this.selected = selected;this.busy = busy;} equals(o: unknown) { return o instanceof TreeRowState && o.constructor === this.constructor && $eq$equals(this.node, o.node) && $eq$equals(this.level, o.level) && $eq$equals(this.expanded, o.expanded) && $eq$equals(this.selected, o.selected) && $eq$equals(this.busy, o.busy); } with(patch: any): TreeRowState { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.node, this.level, this.expanded, this.selected, this.busy); } static get $hydration() { return { node: TreeNode }; } toString() { return $eq$text$record(this, 'TreeRowState', ['Node', ['Level', 'int32'], 'Expanded', 'Selected', 'Busy']); } }
