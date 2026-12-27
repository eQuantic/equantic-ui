import { SheetClock } from "./SheetClock";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { substring as $eq$text$substring } from "../../utils/overflow";
import { replace as $eq$text$replace } from "../../utils/string-search";
import { unicodeCategory as $eq$text$unicodeCategory } from "../../utils/unicode-category";
import { trim as $eq$text$trim } from "../../utils/white-space";

export class SheetDateParts {
    constructor() {
        this._marks = [];
        this._lead = '';
        this.numbers = [];
        this.words = [];
        this.wordAt = 0;
    }

    _marks!: string[];
    _lead!: string;
    numbers!: string[];
    words!: string[];
    wordAt!: number;

    get hasLead(): boolean {
        return $eq$text$trim(this._lead).length > 0;
    }

    get tail(): string {
        return this._marks.length === 0 ? '' : $eq$text$trim(this._marks[this._marks.length - 1 | 0]);
    }

    static of(text: string) {
        let parts = new SheetDateParts();
        let at = 0;
        while (at < text.length) {
            let from = at;
            if (SheetClock.isDigit(text[at])) {
                let digits = SheetClock.digits(text, at);
                at = at + digits.length | 0;
                $eq$collections$listAdd(parts.numbers, digits);
            } else if (SheetDateParts.isOfAWord(text[at])) {
                while (at < text.length && SheetDateParts.isOfAWord(text[at])) at = at + 1 | 0;
                $eq$collections$listAdd(parts.words, $eq$text$substring(text, from, at - from | 0));
                parts.wordAt = parts.numbers.length;
            }
            from = at;
            while (at < text.length && !SheetClock.isDigit(text[at]) && !SheetDateParts.isOfAWord(text[at])) at = at + 1 | 0;
            let mark = $eq$text$substring(text, from, at - from | 0);
            if ((parts.numbers.length + parts.words.length | 0) === 0) parts._lead = mark; else $eq$collections$listAdd(parts._marks, mark);
        }
        return parts;
    }

    markAfter(index: number) {
        return this._marks[index];
    }

    areMarked(separator: string) {
        if (this.hasLead) return false;
        for (let i = 0; i < (this._marks.length - 1 | 0); i = i + 1 | 0) if (!SheetDateParts.isMark($eq$text$trim(this._marks[i]), separator)) return false;
        return true;
    }

    static isMark(mark: string, separator: string) {
        return mark === '/' || mark === '-' || mark === $eq$text$trim(SheetDateParts.plain(separator));
    }

    static isOfAWord(c: string) {
        return (/^\p{L}$/u.test(c)) || (($0) => ($0 === 'nonSpacingMark' || $0 === 'spacingCombiningMark'))($eq$text$unicodeCategory(c));
    }

    static plain(text: string) {
        return $eq$text$replace($eq$text$replace($eq$text$replace(text, '\u200E', '', 'ordinal'), '\u200F', '', 'ordinal'), '\u061C', '', 'ordinal').replaceAll('\u00A0', ' ').replaceAll('\u202F', ' ');
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetDateParts';
    }
}

