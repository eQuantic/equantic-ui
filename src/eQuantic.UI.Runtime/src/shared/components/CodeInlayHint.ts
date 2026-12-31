import { $CodeInlayHintKindValue } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeLineCells } from "./CodeLineCells";
import { CodePosition } from "./CodePosition";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { saturate as $eq$num$saturate } from "../../utils/overflow";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { isWhiteSpace as $eq$text$isWhiteSpace } from "../../utils/white-space";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeInlayHint { declare position: CodePosition; declare label: string; declare kind: $CodeInlayHintKindValue; declare spaceBefore: boolean; declare spaceAfter: boolean; constructor(position: any = CodePosition.$zero(), label: any = null, kind: any = 'type') {this.position = position;this.label = label;this.kind = kind;this.spaceBefore = false;this.spaceAfter = false;} equals(o: unknown) { return o instanceof CodeInlayHint && o.constructor === this.constructor && $eq$equals(this.position, o.position) && $eq$equals(this.label, o.label) && $eq$equals(this.kind, o.kind) && $eq$equals(this.spaceBefore, o.spaceBefore) && $eq$equals(this.spaceAfter, o.spaceAfter); } with(patch: any): CodeInlayHint { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.position, this.label, this.kind, this.spaceBefore, this.spaceAfter); } static get $hydration() { return { position: CodePosition, kind: $eq$hydrate$enum }; } isAboutWhatFollows(before: string, after: string) {return this.kind === 'parameter' || $eq$text$isWhiteSpace(before) || !CodeDocument.isWordChar(before) && CodeDocument.isWordChar(after);} static longestLabel = 43; static textScale = 0.8999999761581421; get cells() {return (($eq$num$saturate(Math.ceil(Math.fround(Math.fround(CodeLineCells.widthOf(this.label, 1)) * CodeInlayHint.textScale))) + 1 | 0) + (this.spaceBefore ? 1 : 0) | 0) + (this.spaceAfter ? 1 : 0) | 0;} toString() { return $eq$text$record(this, 'CodeInlayHint', ['Position', 'Label', ['Kind', ($v: any) => $eq$enums$text($v, { names: ['Type', 'Parameter'], keys: ['type', 'parameter'], values: [0, 1], flags: false, digits: 8 })], 'SpaceBefore', 'SpaceAfter', ['Cells', 'int32']]); } }
