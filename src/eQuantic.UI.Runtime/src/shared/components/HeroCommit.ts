import { $eq } from "../runtime-exports";
import { HeroFlight } from "./HeroFlight";

export class HeroCommit { declare started: HeroFlight[]; declare ended: HeroFlight[]; constructor(started: any = null, ended: any = null) {this.started = started;this.ended = ended;} equals(o: unknown) { return o instanceof HeroCommit && o.constructor === this.constructor && $eq.collections.sameItem(this.started, o.started) && $eq.collections.sameItem(this.ended, o.ended); } with(patch: any): HeroCommit { return $eq.withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq.hash.combine(this.started, this.ended); } toString() { return $eq.text.record(this, 'HeroCommit', [['Started', $eq.text.collection], ['Ended', $eq.text.collection]]); } }
