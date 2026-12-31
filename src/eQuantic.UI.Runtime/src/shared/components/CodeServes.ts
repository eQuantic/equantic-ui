import { $CodeAskValue } from "../runtime-exports";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeServes { declare asks: $CodeAskValue[]; declare completes: string[]; declare signs: string[]; declare signsAgain: string[]; constructor(asks: any = null, completes: any = null, signs: any = null, signsAgain: any = null) {this.asks = asks;this.completes = completes;this.signs = signs;this.signsAgain = signsAgain;} equals(o: unknown) { return o instanceof CodeServes && o.constructor === this.constructor && $eq$collections$sameItem(this.asks, o.asks) && $eq$collections$sameItem(this.completes, o.completes) && $eq$collections$sameItem(this.signs, o.signs) && $eq$collections$sameItem(this.signsAgain, o.signsAgain); } with(patch: any): CodeServes { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.asks, this.completes, this.signs, this.signsAgain); } static get $hydration() { return { asks: [$eq$hydrate$enum] }; } toString() { return $eq$text$record(this, 'CodeServes', [['Asks', $eq$text$collection], ['Completes', $eq$text$collection], ['Signs', $eq$text$collection], ['SignsAgain', $eq$text$collection]]); } }
