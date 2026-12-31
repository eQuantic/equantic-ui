import { CodeCompletionItem } from "./CodeCompletionItem";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeCompletionMatch { declare item: CodeCompletionItem; declare score: number; declare highlights: number[]; constructor(item: any = null, score: any = 0, highlights: any = null) {this.item = item;this.score = score;this.highlights = highlights;} equals(o: unknown) { return o instanceof CodeCompletionMatch && o.constructor === this.constructor && $eq$equals(this.item, o.item) && $eq$equals(this.score, o.score) && $eq$collections$sameItem(this.highlights, o.highlights); } with(patch: any): CodeCompletionMatch { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.item, this.score, this.highlights); } static get $hydration() { return { item: CodeCompletionItem }; } toString() { return $eq$text$record(this, 'CodeCompletionMatch', ['Item', ['Score', 'int32'], ['Highlights', $eq$text$collection]]); } }
