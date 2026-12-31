import { CodeAction } from "./CodeAction";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeActionOffer { declare action: CodeAction; declare provider: any; constructor(action: any = null, provider: any = null) {this.action = action;this.provider = provider;} equals(o: unknown) { return o instanceof CodeActionOffer && o.constructor === this.constructor && $eq$equals(this.action, o.action) && $eq$collections$sameItem(this.provider, o.provider); } with(patch: any): CodeActionOffer { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.action, this.provider); } static get $hydration() { return { action: CodeAction }; } toString() { return $eq$text$record(this, 'CodeActionOffer', ['Action', 'Provider']); } }
