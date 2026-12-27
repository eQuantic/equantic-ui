import { SheetCalendarNames } from "./SheetCalendarNames";
import { numberFormatInfo as $eq$text$numberFormat } from "../../utils/format-culture";
import { substring as $eq$text$substring } from "../../utils/overflow";
import { endsWith as $eq$text$endsWith, startsWith as $eq$text$startsWith } from "../../utils/string-search";
import { equals as $eq$text$equals } from "../../utils/string-statics";
import { isWhiteSpace as $eq$text$isWhiteSpace, trimEnd as $eq$text$trimEnd } from "../../utils/white-space";

export class SheetClock {
    constructor(text: string, names: SheetCalendarNames, start: number) {
        this._text = null!;
        this._names = null!;
        this._afternoon = null;
        this.start = 0;
        this.end = 0;
        this.isRead = false;
        this.days = 0;
        this._text = text;
        this._names = names;
        this.start = start;
        this.end = start;
    }

    _text!: string;
    _names!: SheetCalendarNames;
    _afternoon!: boolean | null;
    start!: number;
    end!: number;
    isRead!: boolean;
    days!: number;
    static millisecondsInADay: number = 86400000;

    static in(text: string, names: SheetCalendarNames) {
        let colon = text.indexOf(':');
        if (colon < 0) return SheetClock.anHour(text, names);
        let start = SheetClock.back(text, colon);
        while (start > 0 && SheetClock.isDigit(text[start - 1 | 0])) start = start - 1 | 0;
        let clock = new SheetClock(text, names, start);
        clock.takeTheWordBefore();
        clock.read(start, colon);
        return clock;
    }

    static anHour(text: string, names: SheetCalendarNames) {
        for (let at = 0; at < text.length; at = at + 1 | 0) {
            if (!SheetClock.isDigit(text[at]) || at > 0 && !$eq$text$isWhiteSpace(text[at - 1 | 0])) continue;
            let hour = SheetClock.digits(text, at);
            let $n0: SheetClock; 
            let clock = ($n0 = new SheetClock(text, names, at), $n0.end = at + hour.length | 0, $n0);
            if (hour.length > 2 || !clock.takeTheWordAfter()) continue;
            clock.hold(SheetClock.number(hour), 0, 0, 0);
            return clock;
        }
        return null;
    }

    static isDigit(c: string) {
        return c >= '0' && c <= '9';
    }

    static digits(text: string, at: number) {
        let end = at;
        while (end < text.length && SheetClock.isDigit(text[end])) end = end + 1 | 0;
        return $eq$text$substring(text, at, end - at | 0);
    }

    static number(digits: string) {
        let number = 0;
        for (const c of digits.split('')) number = Math.imul(number, 10) + (c.charCodeAt(0) - 48 | 0) | 0;
        return number;
    }

    static back(text: string, at: number) {
        while (at > 0 && $eq$text$isWhiteSpace(text[at - 1 | 0])) at = at - 1 | 0;
        return at;
    }

    forward(at: number) {
        while (at < this._text.length && $eq$text$isWhiteSpace(this._text[at])) at = at + 1 | 0;
        return at;
    }

    read(hour: number, colon: number) {
        let first = SheetClock.digits(this._text, hour);
        let second = this.part(colon + 1 | 0);
        let third = '';
        let seconds = false;
        let next = this.forward(this.end);
        if (second.length > 0 && next < this._text.length && this._text[next] === ':') {
            seconds = true;
            third = this.part(next + 1 | 0);
        }
        let fraction = '';
        let point = $eq$text$numberFormat(false).numberDecimalSeparator;
        if ($eq$text$startsWith($eq$text$substring(this._text, this.end), point, 'ordinal')) {
            fraction = SheetClock.digits(this._text, this.end + point.length | 0);
            this.end = this.end + (point.length + fraction.length | 0) | 0;
        }
        this.takeTheWordAfter();
        let ended = seconds ? third.length > 0 : second.length > 0;
        if (!ended && (!(this._afternoon == null) || fraction.length > 0)) return;
        if (!SheetClock.isPart(first) || second.length > 0 && !SheetClock.isPart(second) || third.length > 0 && !SheetClock.isPart(third)) return;
        if (fraction.length > 0 && !seconds) this.hold(0, SheetClock.number(first), SheetClock.number(second), SheetClock.thousandths(fraction)); else this.hold(SheetClock.number(first), SheetClock.number(second), SheetClock.number(third), SheetClock.thousandths(fraction));
    }

    part(at: number) {
        let from = this.forward(at);
        let digits = SheetClock.digits(this._text, from);
        this.end = digits.length > 0 ? from + digits.length | 0 : at;
        return digits;
    }

    static isPart(digits: string) {
        return digits.length > 0 && digits.length <= 4 && (digits.length <= 2 || digits[0] !== '0');
    }

    static thousandths(fraction: string) {
        let thousandths = SheetClock.number($eq$text$substring((fraction + '000'), 0, 3));
        return fraction.length > 3 && fraction[3] >= '5' ? thousandths + 1 | 0 : thousandths;
    }

    hold(hour: number, minute: number, second: number, millisecond: number) {
        let past = ((hour > 23 ? 1 : 0) + (minute > 59 ? 1 : 0) | 0) + (second > 59 ? 1 : 0) | 0;
        let afternoon: any; 
        if ((afternoon = this._afternoon) != null) {
            if (hour > 12 || past > 0) return;
            hour = hour % 12 + (afternoon ? 12 : 0) | 0;
        } else if (past > 1) return;
        this.days = (((hour * 60 + minute) * 60 + second) * 1000 + millisecond) / SheetClock.millisecondsInADay;
        this.isRead = true;
    }

    takeTheWordAfter() {
        let at = this.forward(this.end);
        if (at === this.end || at === this._text.length) return false;
        return this.take(at, this._names.afternoon, true) || this.take(at, this._names.morning, false) || this.take(at, 'PM', true) || this.take(at, 'AM', false) || this._names.writesAfternoon && (this.take(at, 'P', true) || this.take(at, 'A', false));
    }

    take(at: number, word: string, afternoon: boolean) {
        let end = at + word.length | 0;
        if (word.length === 0 || end > this._text.length) return false;
        if (end < this._text.length && !$eq$text$isWhiteSpace(this._text[end])) return false;
        if (!$eq$text$equals($eq$text$substring(this._text, at, word.length), word, 'ordinalIgnoreCase')) return false;
        this._afternoon = afternoon;
        this.end = end;
        return true;
    }

    takeTheWordBefore() {
        if (!this._names.afternoonFirst) return;
        let before = $eq$text$trimEnd($eq$text$substring(this._text, 0, this.start));
        for (const word of [this._names.morning, this._names.afternoon]) {
            if (word.length === 0 || !$eq$text$endsWith(before, word, 'ordinalIgnoreCase')) continue;
            this._afternoon = word === this._names.afternoon;
            this.start = before.length - word.length | 0;
            return;
        }
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetClock';
    }
}

