import { $CodeOccurrenceKindValue } from "../runtime-exports";
import { CodeRange } from "./CodeRange";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeOccurrence { declare range: CodeRange; declare kind: $CodeOccurrenceKindValue; constructor(range: any = CodeRange.$zero(), kind: any = 'text') {this.range = range;this.kind = kind;} equals(o: unknown) { return o instanceof CodeOccurrence && o.constructor === this.constructor && $eq$equals(this.range, o.range) && $eq$equals(this.kind, o.kind); } with(patch: any): CodeOccurrence { return $eq$withPatch(this, patch); } static $record = true; static $zero(): CodeOccurrence { const $self: any = Object.create(CodeOccurrence.prototype); $self.range = CodeRange.$zero(); $self.kind = 'text'; return $self; } getHashCode(): number { return $eq$hash$combine(this.range, this.kind); } static get $hydration() { return { range: CodeRange, kind: $eq$hydrate$enum }; } toString() { return $eq$text$record(this, 'CodeOccurrence', ['Range', ['Kind', ($v: any) => $eq$enums$text($v, { names: ['Text', 'Read', 'Write'], keys: ['text', 'read', 'write'], values: [0, 1, 2], flags: false, digits: 8 })]]); } }
