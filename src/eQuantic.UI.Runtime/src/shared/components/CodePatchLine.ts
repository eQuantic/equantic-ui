import { $CodePatchLineKindValue } from "../runtime-exports";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodePatchLine { declare kind: $CodePatchLineKindValue; declare text: string; constructor(kind: any = 'context', text: any = null) {this.kind = kind;this.text = text;} equals(o: unknown) { return o instanceof CodePatchLine && o.constructor === this.constructor && $eq$equals(this.kind, o.kind) && $eq$equals(this.text, o.text); } with(patch: any): CodePatchLine { return $eq$withPatch(this, patch); } static $record = true; static $zero(): CodePatchLine { const $self: any = Object.create(CodePatchLine.prototype); $self.kind = 'context'; $self.text = null; return $self; } getHashCode(): number { return $eq$hash$combine(this.kind, this.text); } static get $hydration() { return { kind: $eq$hydrate$enum }; } toString() { return $eq$text$record(this, 'CodePatchLine', [['Kind', ($v: any) => $eq$enums$text($v, { names: ['Context', 'Removed', 'Added'], keys: ['context', 'removed', 'added'], values: [0, 1, 2], flags: false, digits: 8 })], 'Text']); } }
