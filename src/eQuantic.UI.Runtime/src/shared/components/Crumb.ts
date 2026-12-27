import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class Crumb { declare label: string; declare destination: string | null; constructor(label: any = null, destination: any = null) {this.label = label;this.destination = destination;} equals(o: unknown) { return o instanceof Crumb && o.constructor === this.constructor && $eq$equals(this.label, o.label) && $eq$equals(this.destination, o.destination); } with(patch: any): Crumb { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.label, this.destination); } toString() { return $eq$text$record(this, 'Crumb', ['Label', 'Destination']); } }
