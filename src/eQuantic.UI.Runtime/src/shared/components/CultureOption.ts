import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CultureOption { declare name: string; declare label: string; declare short: string | null; declare flag: string | null; constructor(name: any = null, label: any = null) {this.name = name;this.label = label;this.short = null;this.flag = null;} equals(o: unknown) { return o instanceof CultureOption && o.constructor === this.constructor && $eq$equals(this.name, o.name) && $eq$equals(this.label, o.label) && $eq$equals(this.short, o.short) && $eq$equals(this.flag, o.flag); } with(patch: any): CultureOption { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.name, this.label, this.short, this.flag); } toString() { return $eq$text$record(this, 'CultureOption', ['Name', 'Label', 'Short', 'Flag']); } }
