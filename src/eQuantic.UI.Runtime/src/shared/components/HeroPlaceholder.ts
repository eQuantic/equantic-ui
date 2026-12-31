import { Size, VisualNode } from "../runtime-exports";
import { GlobalKey } from "./GlobalKey";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum, singleRestorer as $eq$hydrate$single } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class HeroPlaceholder { declare size: Size; declare child: VisualNode; constructor(size: any = new Size(), child: any = null) {this.size = size;this.child = child;} equals(o: unknown) { return o instanceof HeroPlaceholder && o.constructor === this.constructor && $eq$equals(this.size, o.size) && $eq$collections$sameItem(this.child, o.child); } with(patch: any): HeroPlaceholder { return $eq$withPatch(this, patch); } static $record = true; static $zero(): HeroPlaceholder { const $self: any = Object.create(HeroPlaceholder.prototype); $self.size = new Size(); $self.child = null; return $self; } getHashCode(): number { return $eq$hash$combine(this.size, this.child); } static get $hydration() { return { size: { of: Size, members: { width: $eq$hydrate$single, height: $eq$hydrate$single } }, child: { of: VisualNode, members: { globalKey: { of: GlobalKey, members: {} }, alignSelf: $eq$hydrate$enum } } }; } toString() { return $eq$text$record(this, 'HeroPlaceholder', ['Size', 'Child']); } }
