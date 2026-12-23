import { $eq } from "../runtime-exports";
import { CodeAction } from "./CodeAction";

export class CodeActionOffer { declare action: CodeAction; declare provider: any; constructor(action: any = null, provider: any = null) {this.action = action;this.provider = provider;} equals(o: unknown) { return o instanceof CodeActionOffer && o.constructor === this.constructor && $eq.equals(this.action, o.action) && $eq.collections.sameItem(this.provider, o.provider); } with(patch: any): CodeActionOffer { return $eq.withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq.hash.combine(this.action, this.provider); } static get $hydration() { return { action: CodeAction }; } toString() { return $eq.text.record(this, 'CodeActionOffer', ['Action', 'Provider']); } }
