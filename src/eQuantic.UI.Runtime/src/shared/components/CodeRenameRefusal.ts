import { $eq } from "../runtime-exports";
import { CodePosition } from "./CodePosition";

export class CodeRenameRefusal { declare at: CodePosition; declare reason: string | null; constructor(at: any = CodePosition.$zero(), reason: any = null) {this.at = at;this.reason = reason;} equals(o: unknown) { return o instanceof CodeRenameRefusal && o.constructor === this.constructor && $eq.equals(this.at, o.at) && $eq.equals(this.reason, o.reason); } with(patch: any): CodeRenameRefusal { return $eq.withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq.hash.combine(this.at, this.reason); } static get $hydration() { return { at: CodePosition }; } toString() { return $eq.text.record(this, 'CodeRenameRefusal', ['At', 'Reason']); } }
