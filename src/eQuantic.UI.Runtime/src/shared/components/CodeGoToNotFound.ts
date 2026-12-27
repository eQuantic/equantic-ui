import { $CodeDefinitionKindValue, $CodeGoToModeValue } from "../runtime-exports";
import { CodePosition } from "./CodePosition";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeGoToNotFound { declare mode: $CodeGoToModeValue; declare kind: $CodeDefinitionKindValue; declare at: CodePosition; declare word: string; constructor(mode: any = 'none', kind: any = 'definition', at: any = CodePosition.$zero(), word: any = null) {this.mode = mode;this.kind = kind;this.at = at;this.word = word;} equals(o: unknown) { return o instanceof CodeGoToNotFound && o.constructor === this.constructor && $eq$equals(this.mode, o.mode) && $eq$equals(this.kind, o.kind) && $eq$equals(this.at, o.at) && $eq$equals(this.word, o.word); } with(patch: any): CodeGoToNotFound { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.mode, this.kind, this.at, this.word); } static get $hydration() { return { mode: $eq$hydrate$enum, kind: $eq$hydrate$enum, at: CodePosition }; } toString() { return $eq$text$record(this, 'CodeGoToNotFound', [['Mode', ($v: any) => $eq$enums$text($v, { names: ['None', 'Line', 'Symbol', 'Definitions', 'References'], keys: ['none', 'line', 'symbol', 'definitions', 'references'], values: [0, 1, 2, 3, 4], flags: false, digits: 2, unsigned: true })], ['Kind', ($v: any) => $eq$enums$text($v, { names: ['Definition', 'Declaration', 'TypeDefinition', 'Implementation'], keys: ['definition', 'declaration', 'typeDefinition', 'implementation'], values: [0, 1, 2, 3], flags: false, digits: 2, unsigned: true })], 'At', 'Word']); } }
