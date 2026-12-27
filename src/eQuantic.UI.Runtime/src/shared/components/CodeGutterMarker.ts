import { $CodeGutterKindValue } from "../runtime-exports";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeGutterMarker { declare line: number; declare kind: $CodeGutterKindValue; declare tooltip: string | null; constructor(line: any = 0, kind: any = 'none') {this.line = line;this.kind = kind;this.tooltip = null;} equals(o: unknown) { return o instanceof CodeGutterMarker && o.constructor === this.constructor && $eq$equals(this.line, o.line) && $eq$equals(this.kind, o.kind) && $eq$equals(this.tooltip, o.tooltip); } with(patch: any): CodeGutterMarker { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.line, this.kind, this.tooltip); } static get $hydration() { return { kind: $eq$hydrate$enum }; } toString() { return $eq$text$record(this, 'CodeGutterMarker', [['Line', 'int32'], ['Kind', ($v: any) => $eq$enums$text($v, { names: ['None', 'Breakpoint', 'BreakpointDisabled', 'Error', 'Warning', 'Added', 'Modified', 'Removed', 'CurrentStatement'], keys: ['none', 'breakpoint', 'breakpointDisabled', 'error', 'warning', 'added', 'modified', 'removed', 'currentStatement'], values: [0, 1, 2, 3, 4, 5, 6, 7, 8], flags: false, digits: 2, unsigned: true })], 'Tooltip']); } }
