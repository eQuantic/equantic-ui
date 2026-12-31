import { count as $eq$collections$count, item as $eq$collections$item, sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class ChartSeries { declare name: string; declare values: number[]; declare slot: number; constructor(name: any = null, values: any = null, slot: any = -1) {this.name = name;this.values = values;this.slot = slot;} equals(o: unknown) { return o instanceof ChartSeries && o.constructor === this.constructor && $eq$equals(this.name, o.name) && $eq$collections$sameItem(this.values, o.values) && $eq$equals(this.slot, o.slot); } with(patch: any): ChartSeries { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.name, this.values, this.slot); } slotAt(position: number) {return this.slot >= 0 ? this.slot : position;} at(category: number) {return category < $eq$collections$count(this.values) ? $eq$collections$item(this.values, category) : 0;} toString() { return $eq$text$record(this, 'ChartSeries', ['Name', ['Values', $eq$text$collection], ['Slot', 'int32']]); } }
