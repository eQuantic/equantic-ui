import { CodeCompletionItem } from "./CodeCompletionItem";
import { CodeCompletionList } from "./CodeCompletionList";
import { CodeListedEntry } from "./CodeListedEntry";
import { count as $eq$collections$count, item as $eq$collections$item, sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeListing { declare labels: string[]; declare shape: number[]; declare shapes: CodeListedEntry[]; declare isIncomplete: boolean; constructor(labels: any = null, shape: any = null, shapes: any = null, isIncomplete: any = false) {this.labels = labels;this.shape = shape;this.shapes = shapes;this.isIncomplete = isIncomplete;} equals(o: unknown) { return o instanceof CodeListing && o.constructor === this.constructor && $eq$collections$sameItem(this.labels, o.labels) && $eq$collections$sameItem(this.shape, o.shape) && $eq$collections$sameItem(this.shapes, o.shapes) && $eq$equals(this.isIncomplete, o.isIncomplete); } with(patch: any): CodeListing { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.labels, this.shape, this.shapes, this.isIncomplete); } static get $hydration() { return { shapes: [CodeListedEntry] }; } whole() {let items: CodeCompletionItem[] = [];for (let i = 0; i < $eq$collections$count(this.labels); i = i + 1 | 0) $eq$collections$listAdd(items, $eq$withPatch($eq$collections$item(this.shapes, $eq$collections$item(this.shape, i)).whole(), { label: $eq$collections$item(this.labels, i) }));return new CodeCompletionList($eq$held(items, 'System.Collections.Generic.List`1[eQuantic.UI.Code.CodeCompletionItem]'), this.isIncomplete);} toString() { return $eq$text$record(this, 'CodeListing', [['Labels', $eq$text$collection], ['Shape', $eq$text$collection], ['Shapes', $eq$text$collection], 'IsIncomplete']); } }
