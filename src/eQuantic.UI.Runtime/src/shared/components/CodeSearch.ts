import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { CodeSearchPattern } from "./CodeSearchPattern";

export class CodeSearch { declare text: string; declare matchCase: boolean; declare wholeWord: boolean; declare isRegex: boolean; constructor(text: any = null, matchCase: any = false, wholeWord: any = false, isRegex: any = false) {this.text = text;this.matchCase = matchCase;this.wholeWord = wholeWord;this.isRegex = isRegex;} equals(o: unknown) { return o instanceof CodeSearch && o.constructor === this.constructor && $eq$equals(this.text, o.text) && $eq$equals(this.matchCase, o.matchCase) && $eq$equals(this.wholeWord, o.wholeWord) && $eq$equals(this.isRegex, o.isRegex); } with(patch: any): CodeSearch { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.text, this.matchCase, this.wholeWord, this.isRegex); } get error() {return new CodeSearchPattern(this).error;} toString() { return $eq$text$record(this, 'CodeSearch', ['Text', 'MatchCase', 'WholeWord', 'IsRegex', 'Error']); } }
