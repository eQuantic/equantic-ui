import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class TreeReloadRequest { declare version: number; declare keys: string[]; constructor(version: any = 0, keys: any = null) {this.version = version;this.keys = keys;} equals(o: unknown) { return o instanceof TreeReloadRequest && o.constructor === this.constructor && $eq$equals(this.version, o.version) && $eq$collections$sameItem(this.keys, o.keys); } with(patch: any): TreeReloadRequest { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.version, this.keys); } toString() { return $eq$text$record(this, 'TreeReloadRequest', [['Version', 'int32'], ['Keys', $eq$text$collection]]); } }
