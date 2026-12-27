import { Rect } from "../runtime-exports";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { singleRestorer as $eq$hydrate$single } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class BarRect { declare category: number; declare series: number; declare box: Rect; declare negative: boolean; declare dataEnd: boolean; constructor(category: any = 0, series: any = 0, box: any = new Rect(), negative: any = false, dataEnd: any = false) {this.category = category;this.series = series;this.box = box;this.negative = negative;this.dataEnd = dataEnd;} equals(o: unknown) { return o instanceof BarRect && o.constructor === this.constructor && $eq$equals(this.category, o.category) && $eq$equals(this.series, o.series) && $eq$equals(this.box, o.box) && $eq$equals(this.negative, o.negative) && $eq$equals(this.dataEnd, o.dataEnd); } with(patch: any): BarRect { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.category, this.series, this.box, this.negative, this.dataEnd); } static get $hydration() { return { box: { of: Rect, members: { x: $eq$hydrate$single, y: $eq$hydrate$single, width: $eq$hydrate$single, height: $eq$hydrate$single } } }; } toString() { return $eq$text$record(this, 'BarRect', [['Category', 'int32'], ['Series', 'int32'], 'Box', 'Negative', 'DataEnd']); } }
