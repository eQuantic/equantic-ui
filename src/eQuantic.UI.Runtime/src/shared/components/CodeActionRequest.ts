import { $CodeActionTriggerValue } from "../runtime-exports";
import { CodeDiagnostic } from "./CodeDiagnostic";
import { CodeDocument } from "./CodeDocument";
import { CodeRange } from "./CodeRange";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeActionRequest { declare document: CodeDocument; declare range: CodeRange; declare problems: CodeDiagnostic[]; declare trigger: $CodeActionTriggerValue; constructor(document: any = null, range: any = CodeRange.$zero(), problems: any = null, trigger: any = 'invoked') {this.document = document;this.range = range;this.problems = problems;this.trigger = trigger;} equals(o: unknown) { return o instanceof CodeActionRequest && o.constructor === this.constructor && $eq$collections$sameItem(this.document, o.document) && $eq$equals(this.range, o.range) && $eq$collections$sameItem(this.problems, o.problems) && $eq$equals(this.trigger, o.trigger); } with(patch: any): CodeActionRequest { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.document, this.range, this.problems, this.trigger); } static get $hydration() { return { range: CodeRange, problems: [CodeDiagnostic], trigger: $eq$hydrate$enum }; } toString() { return $eq$text$record(this, 'CodeActionRequest', ['Document', 'Range', ['Problems', $eq$text$collection], ['Trigger', ($v: any) => $eq$enums$text($v, { names: ['Invoked', 'Automatic'], keys: ['invoked', 'automatic'], values: [0, 1], flags: false, digits: 2, unsigned: true })]]); } }
