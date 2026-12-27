import { $CodeCompletionTriggerValue } from "../runtime-exports";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeCompletionContext { declare trigger: $CodeCompletionTriggerValue; declare language: any; declare character: string | null; constructor(trigger: any = 'invoked', language: any = null) {this.trigger = trigger;this.language = language;this.character = null;} equals(o: unknown) { return o instanceof CodeCompletionContext && o.constructor === this.constructor && $eq$equals(this.trigger, o.trigger) && $eq$collections$sameItem(this.language, o.language) && $eq$equals(this.character, o.character); } with(patch: any): CodeCompletionContext { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.trigger, this.language, this.character); } static get $hydration() { return { trigger: $eq$hydrate$enum }; } toString() { return $eq$text$record(this, 'CodeCompletionContext', [['Trigger', ($v: any) => $eq$enums$text($v, { names: ['Invoked', 'Typing', 'Character', 'Incomplete'], keys: ['invoked', 'typing', 'character', 'incomplete'], values: [0, 1, 2, 3], flags: false, digits: 2, unsigned: true })], 'Language', 'Character']); } }
