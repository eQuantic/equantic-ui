import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CategoryAxis { declare categories: string[]; declare title: string | null; constructor(categories: any = null, title: any = null) {this.categories = categories;this.title = title;} equals(o: unknown) { return o instanceof CategoryAxis && o.constructor === this.constructor && $eq$collections$sameItem(this.categories, o.categories) && $eq$equals(this.title, o.title); } with(patch: any): CategoryAxis { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.categories, this.title); } toString() { return $eq$text$record(this, 'CategoryAxis', [['Categories', $eq$text$collection], 'Title']); } }
