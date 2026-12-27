import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { TreeNode } from "./TreeNode";

export class TreeMove { declare node: TreeNode; declare parent: TreeNode | null; declare after: TreeNode | null; constructor(node: any = null, parent: any = null, after: any = null) {this.node = node;this.parent = parent;this.after = after;} equals(o: unknown) { return o instanceof TreeMove && o.constructor === this.constructor && $eq$equals(this.node, o.node) && $eq$equals(this.parent, o.parent) && $eq$equals(this.after, o.after); } with(patch: any): TreeMove { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.node, this.parent, this.after); } static get $hydration() { return { node: TreeNode, parent: TreeNode, after: TreeNode }; } toString() { return $eq$text$record(this, 'TreeMove', ['Node', 'Parent', 'After']); } }
