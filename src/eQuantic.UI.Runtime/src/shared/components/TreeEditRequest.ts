import { IconGlyph } from "../runtime-exports";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum, singleRestorer as $eq$hydrate$single } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class TreeEditRequest { declare version: number; declare key: string; declare creates: boolean; declare icon: IconGlyph | null; constructor(version: any = 0, key: any = null) {this.version = version;this.key = key;this.creates = false;this.icon = null;} equals(o: unknown) { return o instanceof TreeEditRequest && o.constructor === this.constructor && $eq$equals(this.version, o.version) && $eq$equals(this.key, o.key) && $eq$equals(this.creates, o.creates) && $eq$equals(this.icon, o.icon); } with(patch: any): TreeEditRequest { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.version, this.key, this.creates, this.icon); } static get $hydration() { return { icon: { of: IconGlyph, members: { style: $eq$hydrate$enum, strokeWidth: $eq$hydrate$single } } }; } toString() { return $eq$text$record(this, 'TreeEditRequest', [['Version', 'int32'], 'Key', 'Creates', 'Icon']); } }
