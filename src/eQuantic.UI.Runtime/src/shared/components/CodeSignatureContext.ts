import { $CodeSignatureTriggerValue } from "../runtime-exports";
import { CodeSignatureHelp } from "./CodeSignatureHelp";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeSignatureContext { declare trigger: $CodeSignatureTriggerValue; declare character: string | null; declare isRetrigger: boolean; declare active: CodeSignatureHelp | null; constructor(trigger: any = 'invoked') {this.trigger = trigger;this.character = null;this.isRetrigger = false;this.active = null;} equals(o: unknown) { return o instanceof CodeSignatureContext && o.constructor === this.constructor && $eq$equals(this.trigger, o.trigger) && $eq$equals(this.character, o.character) && $eq$equals(this.isRetrigger, o.isRetrigger) && $eq$equals(this.active, o.active); } with(patch: any): CodeSignatureContext { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.trigger, this.character, this.isRetrigger, this.active); } static get $hydration() { return { trigger: $eq$hydrate$enum, active: CodeSignatureHelp }; } toString() { return $eq$text$record(this, 'CodeSignatureContext', [['Trigger', ($v: any) => $eq$enums$text($v, { names: ['Invoked', 'Character', 'ContentChange'], keys: ['invoked', 'character', 'contentChange'], values: [0, 1, 2], flags: false, digits: 8 })], 'Character', 'IsRetrigger', 'Active']); } }
