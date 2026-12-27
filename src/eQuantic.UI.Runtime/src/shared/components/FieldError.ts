import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class FieldError { declare field: string; declare message: string; constructor(field: any = null, message: any = null) {this.field = field;this.message = message;} equals(o: unknown) { return o instanceof FieldError && o.constructor === this.constructor && $eq$equals(this.field, o.field) && $eq$equals(this.message, o.message); } with(patch: any): FieldError { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.field, this.message); } toString() { return $eq$text$record(this, 'FieldError', ['Field', 'Message']); } }
