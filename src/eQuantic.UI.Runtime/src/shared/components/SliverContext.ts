import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class SliverContext { declare theme: any; constructor(theme: any = null) {this.theme = theme;} equals(o: unknown) { return o instanceof SliverContext && o.constructor === this.constructor && $eq$collections$sameItem(this.theme, o.theme); } with(patch: any): SliverContext { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.theme); } toString() { return $eq$text$record(this, 'SliverContext', ['Theme']); } }
