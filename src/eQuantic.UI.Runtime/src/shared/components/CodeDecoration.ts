import { $CodeDecorationKindValue, ColorToken } from "../runtime-exports";
import { CodeRange } from "./CodeRange";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeDecoration { declare range: CodeRange; declare kind: $CodeDecorationKindValue; declare color: ColorToken | null; declare ink: ColorToken | null; constructor(range: any = CodeRange.$zero(), kind: any = 'highlight') {this.range = range;this.kind = kind;this.color = null;this.ink = null;} equals(o: unknown) { return o instanceof CodeDecoration && o.constructor === this.constructor && $eq$equals(this.range, o.range) && $eq$equals(this.kind, o.kind) && $eq$equals(this.color, o.color) && $eq$equals(this.ink, o.ink); } with(patch: any): CodeDecoration { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.range, this.kind, this.color, this.ink); } static get $hydration() { return { range: CodeRange, kind: $eq$hydrate$enum, color: { of: ColorToken, members: {} }, ink: { of: ColorToken, members: {} } }; } toString() { return $eq$text$record(this, 'CodeDecoration', ['Range', ['Kind', ($v: any) => $eq$enums$text($v, { names: ['Highlight', 'Squiggle', 'Outline', 'Strike', 'Underline', 'Line', 'Dots'], keys: ['highlight', 'squiggle', 'outline', 'strike', 'underline', 'line', 'dots'], values: [0, 1, 2, 3, 4, 5, 6], flags: false, digits: 2, unsigned: true })], 'Color', 'Ink']); } }
