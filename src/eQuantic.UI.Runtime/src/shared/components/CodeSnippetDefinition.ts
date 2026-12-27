import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeSnippetDefinition { declare prefix: string; declare body: string; declare description: string | null; constructor(prefix: any = null, body: any = null, description: any = null) {this.prefix = prefix;this.body = body;this.description = description;} equals(o: unknown) { return o instanceof CodeSnippetDefinition && o.constructor === this.constructor && $eq$equals(this.prefix, o.prefix) && $eq$equals(this.body, o.body) && $eq$equals(this.description, o.description); } with(patch: any): CodeSnippetDefinition { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.prefix, this.body, this.description); } toString() { return $eq$text$record(this, 'CodeSnippetDefinition', ['Prefix', 'Body', 'Description']); } }
