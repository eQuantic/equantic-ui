import { $SheetEntryProblemValue } from "../runtime-exports";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class SheetEntryReading { declare input: string; declare problem: $SheetEntryProblemValue; constructor(input: any = null, problem: any = 'none') {this.input = input;this.problem = problem;} equals(o: unknown) { return o instanceof SheetEntryReading && o.constructor === this.constructor && $eq$equals(this.input, o.input) && $eq$equals(this.problem, o.problem); } with(patch: any): SheetEntryReading { return $eq$withPatch(this, patch); } static $record = true; static $zero(): SheetEntryReading { const $self: any = Object.create(SheetEntryReading.prototype); $self.input = null; $self.problem = 'none'; return $self; } getHashCode(): number { return $eq$hash$combine(this.input, this.problem); } static get $hydration() { return { problem: $eq$hydrate$enum }; } toString() { return $eq$text$record(this, 'SheetEntryReading', ['Input', ['Problem', ($v: any) => $eq$enums$text($v, { names: ['None', 'Misplaced', 'Parentheses', 'Text', 'Size'], keys: ['none', 'misplaced', 'parentheses', 'text', 'size'], values: [0, 1, 2, 3, 4], flags: false, digits: 8 })]]); } }
