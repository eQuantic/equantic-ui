import { CellRef } from "./CellRef";
import { SheetRange } from "./SheetRange";
import { count as $eq$collections$count, item as $eq$collections$item, sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { held as $eq$held } from "../../utils/marks";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class SheetSelection { declare ranges: SheetRange[]; declare active: CellRef; constructor(ranges: any = null, active: any = CellRef.$zero()) {if (arguments.length === 1) {let $c0: any, $c1: any;{let range: any = arguments[0];$c0 = $eq$held([range], '<>z__ReadOnlySingleElementList`1[eQuantic.UI.Sheet.SheetRange]');$c1 = range.anchor;}ranges = $c0;active = $c1;}this.ranges = ranges;this.active = active;} equals(o: unknown) { return o instanceof SheetSelection && o.constructor === this.constructor && $eq$collections$sameItem(this.ranges, o.ranges) && $eq$equals(this.active, o.active); } with(patch: any): SheetSelection { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.ranges, this.active); } static get $hydration() { return { ranges: [SheetRange], active: CellRef }; } get range() {return $eq$collections$item(this.ranges, $eq$collections$count(this.ranges) - 1 | 0);} toString() { return $eq$text$record(this, 'SheetSelection', [['Ranges', $eq$text$collection], 'Active', 'Range']); } }
