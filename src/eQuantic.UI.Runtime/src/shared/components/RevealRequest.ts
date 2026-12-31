import { $ScrollAlignmentValue } from "../runtime-exports";
import { GlobalKey } from "./GlobalKey";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class RevealRequest { declare key: GlobalKey; declare vertical: $ScrollAlignmentValue; declare horizontal: $ScrollAlignmentValue; declare animated: boolean; declare order: number; constructor(key: any = null, vertical: any = 'nearest', horizontal: any = 'nearest', animated: any = false, order: any = 0) {this.key = key;this.vertical = vertical;this.horizontal = horizontal;this.animated = animated;this.order = order;} equals(o: unknown) { return o instanceof RevealRequest && o.constructor === this.constructor && $eq$collections$sameItem(this.key, o.key) && $eq$equals(this.vertical, o.vertical) && $eq$equals(this.horizontal, o.horizontal) && $eq$equals(this.animated, o.animated) && $eq$equals(this.order, o.order); } with(patch: any): RevealRequest { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.key, this.vertical, this.horizontal, this.animated, this.order); } static get $hydration() { return { vertical: $eq$hydrate$enum, horizontal: $eq$hydrate$enum }; } toString() { return $eq$text$record(this, 'RevealRequest', ['Key', ['Vertical', ($v: any) => $eq$enums$text($v, { names: ['Nearest', 'Start', 'Center', 'End'], keys: ['nearest', 'start', 'center', 'end'], values: [0, 1, 2, 3], flags: false, digits: 2, unsigned: true })], ['Horizontal', ($v: any) => $eq$enums$text($v, { names: ['Nearest', 'Start', 'Center', 'End'], keys: ['nearest', 'start', 'center', 'end'], values: [0, 1, 2, 3], flags: false, digits: 2, unsigned: true })], 'Animated', ['Order', 'int32']]); } }
