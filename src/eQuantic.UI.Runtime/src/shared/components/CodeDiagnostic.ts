import { $CodeDiagnosticSeverityValue } from "../runtime-exports";
import { CodeRange } from "./CodeRange";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeDiagnostic { declare range: CodeRange; declare message: string; declare severity: $CodeDiagnosticSeverityValue; declare code: string | null; declare source: string | null; constructor(range: any = CodeRange.$zero(), message: any = null, severity: any = 'error') {this.range = range;this.message = message;this.severity = severity;this.code = null;this.source = null;} equals(o: unknown) { return o instanceof CodeDiagnostic && o.constructor === this.constructor && $eq$equals(this.range, o.range) && $eq$equals(this.message, o.message) && $eq$equals(this.severity, o.severity) && $eq$equals(this.code, o.code) && $eq$equals(this.source, o.source); } with(patch: any): CodeDiagnostic { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.range, this.message, this.severity, this.code, this.source); } static get $hydration() { return { range: CodeRange, severity: $eq$hydrate$enum }; } toString() { return $eq$text$record(this, 'CodeDiagnostic', ['Range', 'Message', ['Severity', ($v: any) => $eq$enums$text($v, { names: ['Hint', 'Information', 'Warning', 'Error'], keys: ['hint', 'information', 'warning', 'error'], values: [0, 1, 2, 3], flags: false, digits: 2, unsigned: true })], 'Code', 'Source']); } }
