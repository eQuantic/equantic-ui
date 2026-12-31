import { HeroFlight } from "./HeroFlight";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class HeroCommit { declare started: HeroFlight[]; declare ended: HeroFlight[]; constructor(started: any = null, ended: any = null) {this.started = started;this.ended = ended;} equals(o: unknown) { return o instanceof HeroCommit && o.constructor === this.constructor && $eq$collections$sameItem(this.started, o.started) && $eq$collections$sameItem(this.ended, o.ended); } with(patch: any): HeroCommit { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.started, this.ended); } toString() { return $eq$text$record(this, 'HeroCommit', [['Started', $eq$text$collection], ['Ended', $eq$text$collection]]); } }
