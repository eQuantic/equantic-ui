import { CodeCompletionItem } from "./CodeCompletionItem";
import { CodeSnippet } from "./CodeSnippet";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeListedEntry { declare item: CodeCompletionItem; declare snippet: string | null; constructor(item: any = null, snippet: any = null) {this.item = item;this.snippet = snippet;} equals(o: unknown) { return o instanceof CodeListedEntry && o.constructor === this.constructor && $eq$equals(this.item, o.item) && $eq$equals(this.snippet, o.snippet); } with(patch: any): CodeListedEntry { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.item, this.snippet); } static get $hydration() { return { item: CodeCompletionItem }; } whole() {return this.snippet == null ? this.item : $eq$withPatch(this.item, { snippet: CodeSnippet.parse(this.snippet) });} toString() { return $eq$text$record(this, 'CodeListedEntry', ['Item', 'Snippet']); } }
