import { FocusAttachment } from "./FocusAttachment";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { sameKey as $eq$collections$sameKey } from "../../utils/key-equality";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class TraversalStop { declare position: any; declare chain: FocusAttachment[]; declare takesText: boolean; declare skipTraversal: boolean; constructor(position: any = null, chain: any = null, takesText: any = false, skipTraversal: any = false) {this.position = position;this.chain = chain;this.takesText = takesText;this.skipTraversal = skipTraversal;} equals(o: unknown) { return o instanceof TraversalStop && o.constructor === this.constructor && $eq$collections$sameKey(this.position, o.position) && $eq$collections$sameItem(this.chain, o.chain) && $eq$equals(this.takesText, o.takesText) && $eq$equals(this.skipTraversal, o.skipTraversal); } with(patch: any): TraversalStop { return $eq$withPatch(this, patch); } static $record = true; static $zero(): TraversalStop { const $self: any = Object.create(TraversalStop.prototype); $self.position = null; $self.chain = null; $self.takesText = false; $self.skipTraversal = false; return $self; } getHashCode(): number { return $eq$hash$combine(this.position, this.chain, this.takesText, this.skipTraversal); } static get $hydration() { return { chain: [FocusAttachment] }; } toString() { return $eq$text$record(this, 'TraversalStop', ['Position', ['Chain', $eq$text$collection], 'TakesText', 'SkipTraversal']); } }
