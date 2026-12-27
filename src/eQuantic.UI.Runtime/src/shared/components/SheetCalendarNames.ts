import { DateTime } from "../runtime-exports";
import { toLower as $eq$text$toLower } from "../../utils/casing";
import { dateTime as $eq$time$dateTime } from "../../utils/datetime";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { format as $eq$text$format } from "../../utils/format";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { substring as $eq$text$substring } from "../../utils/overflow";
import { indexOf as $eq$text$indexOf, startsWith as $eq$text$startsWith } from "../../utils/string-search";
import { equals as $eq$text$equals } from "../../utils/string-statics";
import { trim as $eq$text$trim } from "../../utils/white-space";
import { SheetClock } from "./SheetClock";
import { SheetDateParts } from "./SheetDateParts";

export class SheetCalendarNames {
    constructor(key: string) {
        this._key = null!;
        this._months = [];
        this._shortMonths = [];
        this._days = [];
        this._longDate = null!;
        this.morning = null!;
        this.afternoon = null!;
        this.writesAfternoon = false;
        this.afternoonFirst = false;
        this.order = '';
        this.tail = '';
        this._key = key;
        for (let month = 1; month <= 12; month = month + 1 | 0) {
            let first = $eq$time$dateTime.of(2023, month, 1);
            $eq$collections$listAdd(this._months, $eq$text$toLower(SheetCalendarNames.written(first, 'MMMM')));
            $eq$collections$listAdd(this._shortMonths, $eq$text$toLower(SheetCalendarNames.written(first, 'MMM')));
        }
        for (let day = 1; day <= 7; day = day + 1 | 0) {
            let date = $eq$time$dateTime.of(2023, 10, day);
            $eq$collections$listAdd(this._days, $eq$text$toLower(SheetCalendarNames.firstWord(SheetCalendarNames.written(date, 'dddd'))));
            $eq$collections$listAdd(this._days, $eq$text$toLower(SheetCalendarNames.firstWord(SheetCalendarNames.written(date, 'ddd'))));
        }
        this._longDate = SheetCalendarNames.written(SheetCalendarNames.sample, 'D');
        this.morning = SheetCalendarNames.written(SheetCalendarNames.early, 'tt');
        this.afternoon = SheetCalendarNames.written(SheetCalendarNames.sample, 'tt');
        let clock = SheetCalendarNames.written(SheetCalendarNames.sample, 't');
        this.writesAfternoon = this.afternoon.length > 0 && $eq$text$indexOf(clock, this.afternoon, 'ordinal') >= 0;
        this.afternoonFirst = this.writesAfternoon ? $eq$text$startsWith(clock, this.afternoon, 'ordinal') : SheetCalendarNames.isEastAsian(this.afternoon);
        this.readOrder(SheetCalendarNames.written(SheetCalendarNames.sample, 'd'));
    }

    _key!: string;
    _months!: string[];
    _shortMonths!: string[];
    _days!: string[];
    _longDate!: string;
    morning!: string;
    afternoon!: string;
    writesAfternoon!: boolean;
    afternoonFirst!: boolean;
    order!: string;
    tail!: string;

    get isYearFirst(): boolean {
        return $eq$text$startsWith(this.order, 'y', 'ordinal');
    }

    get isMonthFirst(): boolean {
        return this.order.indexOf('m') < this.order.indexOf('d');
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (SheetCalendarNames.$slots === null) {
            if (SheetCalendarNames.$failure !== null) throw SheetCalendarNames.$failure;
            let $slots: any = SheetCalendarNames.$slots = {};
            try {
                $slots.sample = $eq$time$dateTime.minValue();
                $slots.early = $eq$time$dateTime.minValue();
                $slots.otherMonth = $eq$time$dateTime.minValue();
                $slots.besideADate = null;
                $slots.sample = $eq$time$dateTime.of(2023, 10, 31, 13, 0, 0);
                $slots.early = $eq$time$dateTime.of(2023, 10, 31, 1, 0, 0);
                $slots.otherMonth = $eq$time$dateTime.of(2023, 8, 31, 13, 0, 0);
                $slots.besideADate = ['Z', 'GMT', 'UTC', 'A', 'AD'];
            } catch ($error) {
                SheetCalendarNames.$slots = null;
                throw SheetCalendarNames.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Sheet.SheetCalendarNames', $error);
            }
        }
        return SheetCalendarNames.$slots;
    }

    static get sample(): DateTime {
        return SheetCalendarNames.$init().sample;
    }

    static set sample(value: DateTime) {
        SheetCalendarNames.$init().sample = value;
    }

    static get early(): DateTime {
        return SheetCalendarNames.$init().early;
    }

    static set early(value: DateTime) {
        SheetCalendarNames.$init().early = value;
    }

    static get otherMonth(): DateTime {
        return SheetCalendarNames.$init().otherMonth;
    }

    static set otherMonth(value: DateTime) {
        SheetCalendarNames.$init().otherMonth = value;
    }

    static get besideADate(): string[] {
        return SheetCalendarNames.$init().besideADate;
    }

    static set besideADate(value: string[]) {
        SheetCalendarNames.$init().besideADate = value;
    }

    static of(held: SheetCalendarNames | null) {
        let key = SheetCalendarNames.written(SheetCalendarNames.sample, 'dddd ddd MMMM MMM tt') + '|' + SheetCalendarNames.written(SheetCalendarNames.early, 'g') + '|' + SheetCalendarNames.written(SheetCalendarNames.early, 'tt');
        return !(held == null) && held._key === key ? held : new SheetCalendarNames(key);
    }

    month(word: string) {
        word = $eq$text$toLower(word);
        for (let i = 0; i < 12; i = i + 1 | 0) if (word === this._months[i] || word === this._shortMonths[i] || word + '.' === this._shortMonths[i]) return i + 1 | 0;
        if (word.length < 3) return 0;
        let found = 0;
        for (let i = 0; i < 12; i = i + 1 | 0) {
            if (!$eq$text$startsWith(this._months[i], word, 'ordinal')) continue;
            if (found !== 0) return 0;
            found = i + 1 | 0;
        }
        return found;
    }

    endsWithAPoint(month: number) {
        return this._shortMonths[month - 1 | 0].endsWith('.');
    }

    static takesADayAfterAName() {
        return SheetCalendarNames.writesTheMonthBefore('m', '31') || !SheetCalendarNames.writesTheMonthBefore('y', '23');
    }

    static isAMonthAndItsYear(text: string, year: number, month: number) {
        return year >= 1900 && SheetCalendarNames.same(text, SheetCalendarNames.written($eq$time$dateTime.of(year, month, 1), 'y'));
    }

    static writesTheMonthBefore(format: string, number: string) {
        let written = SheetCalendarNames.written(SheetCalendarNames.sample, format);
        let other = SheetCalendarNames.written(SheetCalendarNames.otherMonth, format);
        let at = 0;
        while (at < written.length && at < other.length && written[at] === other[at]) at = at + 1 | 0;
        return at < $eq$text$indexOf(written, number, 'ordinal');
    }

    isNoDates(word: string) {
        if (SheetCalendarNames.isEastAsian(word) && $eq$text$indexOf(this._longDate, word, 'ordinal') < 0) return true;
        let lower = $eq$text$toLower(word);
        for (const day of $eq$collections$listWalk(this._days)) if (day.length > 1 && lower === day) return true;
        for (const beside of SheetCalendarNames.besideADate) if (SheetCalendarNames.same(word, beside)) return true;
        return SheetCalendarNames.same(word, 'AM') || SheetCalendarNames.same(word, 'PM') || SheetCalendarNames.same(word, this.morning) || SheetCalendarNames.same(word, this.afternoon);
    }

    static written(date: DateTime, format: string) {
        return SheetDateParts.plain($eq$text$format(date, format));
    }

    static isEastAsian(word: string) {
        return word.length > 0 && word[0] >= '぀' && word[0] <= '힣';
    }

    readOrder(written: string) {
        let order = '';
        let at = 0;
        while (at < written.length) {
            if (!SheetClock.isDigit(written[at])) {
                at = at + 1 | 0;
                continue;
            }
            let digits = SheetClock.digits(written, at);
            at = at + digits.length | 0;
            this.tail = $eq$text$trim($eq$text$substring(written, at));
            if (digits === '31') order += 'd'; else if (digits === '10') order += 'm'; else if (digits === '2023' || digits === '23') order += 'y';
        }
        if (order.length === 3) this.order = order;
    }

    static firstWord(text: string) {
        let end = 0;
        while (end < text.length && SheetDateParts.isOfAWord(text[end])) end = end + 1 | 0;
        return $eq$text$substring(text, 0, end);
    }

    static same(a: string, b: string) {
        return $eq$text$equals(a, b, 'ordinalIgnoreCase');
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetCalendarNames';
    }
}

