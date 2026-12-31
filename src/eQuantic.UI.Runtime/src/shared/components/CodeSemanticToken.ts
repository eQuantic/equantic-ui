import { $CodeTokenKindValue } from "../runtime-exports";
import { CodeRange } from "./CodeRange";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeSemanticToken { declare range: CodeRange; declare kind: $CodeTokenKindValue; constructor(range: any = CodeRange.$zero(), kind: any = 'plain') {this.range = range;this.kind = kind;} equals(o: unknown) { return o instanceof CodeSemanticToken && o.constructor === this.constructor && $eq$equals(this.range, o.range) && $eq$equals(this.kind, o.kind); } with(patch: any): CodeSemanticToken { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.range, this.kind); } static get $hydration() { return { range: CodeRange, kind: $eq$hydrate$enum }; } toString() { return $eq$text$record(this, 'CodeSemanticToken', ['Range', ['Kind', ($v: any) => $eq$enums$text($v, { names: ['Plain', 'Keyword', 'Type', 'String', 'Number', 'Comment', 'Operator', 'Punctuation', 'Function', 'Attribute', 'Property', 'Constant', 'Parameter'], keys: ['plain', 'keyword', 'type', 'string', 'number', 'comment', 'operator', 'punctuation', 'function', 'attribute', 'property', 'constant', 'parameter'], values: [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12], flags: false, digits: 2, unsigned: true })]]); } }
