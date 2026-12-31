import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class OptionGroup { declare label: string; declare options: string[]; constructor(label: any = null, options: any = null) {this.label = label;this.options = options;} equals(o: unknown) { return o instanceof OptionGroup && o.constructor === this.constructor && $eq$equals(this.label, o.label) && $eq$collections$sameItem(this.options, o.options); } with(patch: any): OptionGroup { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.label, this.options); } toString() { return $eq$text$record(this, 'OptionGroup', ['Label', ['Options', $eq$text$collection]]); } }
