import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { sameKey as $eq$collections$sameKey } from "../../utils/key-equality";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { FocusAttachment } from "./FocusAttachment";

export class TraversalStop { declare position: any; declare chain: FocusAttachment[]; constructor(position: any = null, chain: any = null) {this.position = position;this.chain = chain;} equals(o: unknown) { return o instanceof TraversalStop && o.constructor === this.constructor && $eq$collections$sameKey(this.position, o.position) && $eq$collections$sameItem(this.chain, o.chain); } with(patch: any): TraversalStop { return $eq$withPatch(this, patch); } static $record = true; static $zero(): TraversalStop { const $self: any = Object.create(TraversalStop.prototype); $self.position = null; $self.chain = null; return $self; } getHashCode(): number { return $eq$hash$combine(this.position, this.chain); } static get $hydration() { return { chain: [FocusAttachment] }; } toString() { return $eq$text$record(this, 'TraversalStop', ['Position', 'Chain']); } }
