import { TimeOnly } from "../runtime-exports";
import { dateTime as $eq$time$dateTime, timeOnly as $eq$time$timeOnly, timeSpan as $eq$time$timeSpan } from "../../utils/datetime";
import { dateTimeFormatInfo as $eq$text$dateTimeFormat } from "../../utils/format-culture";
import { listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { substring as $eq$text$substring } from "../../utils/overflow";
import { endsWith as $eq$text$endsWith, indexOf as $eq$text$indexOf } from "../../utils/string-search";
import { isWhiteSpace as $eq$text$isWhiteSpace, trim as $eq$text$trim, trimEnd as $eq$text$trimEnd } from "../../utils/white-space";
import { SheetCalendarNames } from "./SheetCalendarNames";
import { SheetClock } from "./SheetClock";
import { SheetDateParts } from "./SheetDateParts";
import { SheetValue } from "./SheetValue";

export class SheetMomentReader {
    constructor() {
        this._held = null;
    }

    _held!: SheetCalendarNames | null;
    static lastCenturyFrom: number = 30;
    static leapDayOf1900: number = 60;

    tryRead(text: string, serial: { v: number }) {
        serial.v = 0;
        text = $eq$text$trim(SheetDateParts.plain(text));
        let names = SheetCalendarNames.of(this._held);
        this._held = names;
        let clock: any; 
        if (!((clock = SheetClock.in(text, names)) != null)) return SheetMomentReader.tryCulturesClock(text, names, serial) || SheetMomentReader.tryDay(text, names, serial);
        if (!clock.isRead) return false;
        let before = $eq$text$substring(text, 0, clock.start);
        let after = $eq$text$substring(text, clock.end);
        serial.v = clock.days;
        if (before.length === 0 && after.length === 0) return true;
        if (before.length > 0 && after.length > 0) return false;
        if (before.length > 0 && !$eq$text$isWhiteSpace(before[before.length - 1 | 0])) return false;
        if (after.length > 0 && !$eq$text$isWhiteSpace(after[0])) return false;
        let day: any; 
        if (!SheetMomentReader.tryDay($eq$text$trim((before + after)), names, { get v() { return day; }, set v($v) { day = $v; } })) return false;
        serial.v = day + clock.days;
        return true;
    }

    static tryCulturesClock(text: string, names: SheetCalendarNames, serial: { v: number }) {
        serial.v = 0;
        let mark = $eq$text$dateTimeFormat(false).timeSeparator;
        if (mark === ':' || $eq$text$indexOf(text, mark, 'ordinal') < 0) return false;
        if (SheetMomentReader.tryTime(text, mark, serial)) return true;
        for (let at = text.length - 1 | 0; at > 0; at = at - 1 | 0) {
            if (!$eq$text$isWhiteSpace(text[at])) continue;
            let before = $eq$text$trimEnd($eq$text$substring(text, 0, at));
            let after = $eq$text$substring(text, at + 1 | 0);
            let time: any; let day: any; 
            if (SheetMomentReader.tryTime(after, mark, { get v() { return time; }, set v($v) { time = $v; } }) && SheetMomentReader.tryDay(before, names, { get v() { return day; }, set v($v) { day = $v; } }) || SheetMomentReader.tryTime(before, mark, { get v() { return time; }, set v($v) { time = $v; } }) && SheetMomentReader.tryDay(after, names, { get v() { return day; }, set v($v) { day = $v; } })) {
                serial.v = day + time;
                return true;
            }
        }
        return false;
    }

    static tryTime(text: string, mark: string, days: { v: number }) {
        days.v = 0;
        let at = $eq$text$indexOf(text, mark, 'ordinal');
        let next = at + mark.length | 0;
        if (at < 1 || next >= text.length || !SheetClock.isDigit(text[at - 1 | 0]) || !SheetClock.isDigit(text[next])) return false;
        if ($eq$text$endsWith(text, mark, 'ordinal')) return false;
        let time!: TimeOnly; 
        if (!((time = ($eq$time$timeOnly.tryParse(text))!) !== undefined || ((time = $eq$time$timeOnly.minValue()), false))) return false;
        days.v = time.toTimeSpan().totalDays;
        return true;
    }

    static tryDay(text: string, names: SheetCalendarNames, serial: { v: number }) {
        serial.v = 0;
        let format = $eq$text$dateTimeFormat(false);
        let parts = SheetDateParts.of(text);
        if (parts.words.length === 0) {
            if (!parts.areMarked(format.dateSeparator)) return false;
            if (names.order.length === 0 || parts.numbers.length > 3) return SheetMomentReader.tryDotNet(text, serial);
            return parts.tail.length === 0 || parts.tail === names.tail ? SheetMomentReader.tryNumbers(parts.numbers, names, text, serial) : false;
        }
        let month = parts.words.length === 1 ? names.month(parts.words[0]) : 0;
        if (month > 0 && names.order.length > 0 && !names.isYearFirst) return SheetMomentReader.tryNamed(text, parts, month, names, format.dateSeparator, serial);
        if (parts.tail.endsWith(',')) return false;
        for (const word of $eq$collections$listWalk(parts.words)) if (names.isNoDates(word) || parts.numbers.length < 2 && SheetCalendarNames.isEastAsian(word)) return false;
        return SheetMomentReader.tryDotNet(text, serial);
    }

    static tryNumbers(numbers: string[], names: SheetCalendarNames, text: string, serial: { v: number }) {
        serial.v = 0;
        if (numbers.length < 2) return false;
        let first = numbers[0];
        let last = numbers[numbers.length - 1 | 0];
        if (numbers.length === 3) {
            if (first.length > 2) return SheetMomentReader.tryDate(SheetMomentReader.year(first), SheetMomentReader.day(numbers[1]), SheetMomentReader.day(last), serial);
            if (names.isYearFirst && last.length > 2) return SheetMomentReader.tryDotNet(text, serial);
            return SheetMomentReader.tryDate(SheetMomentReader.year(numbers[names.order.indexOf('y')]), SheetMomentReader.day(numbers[names.order.indexOf('m')]), SheetMomentReader.day(numbers[names.order.indexOf('d')]), serial);
        }
        if (first.length > 2) return names.isYearFirst && SheetMomentReader.tryDate(SheetMomentReader.year(first), SheetMomentReader.day(last), 1, serial);
        if (last.length <= 2) {
            let month = names.isMonthFirst ? first : last;
            if (SheetMomentReader.tryDate($eq$time$dateTime.today().year, SheetMomentReader.day(month), SheetMomentReader.day(names.isMonthFirst ? last : first), serial)) return true;
        }
        return SheetMomentReader.tryDate(SheetMomentReader.year(last), SheetMomentReader.day(first), 1, serial);
    }

    static tryNamed(text: string, parts: SheetDateParts, month: number, names: SheetCalendarNames, separator: string, serial: { v: number }) {
        serial.v = 0;
        if (parts.numbers.length === 1 && SheetCalendarNames.isAMonthAndItsYear(text, SheetMomentReader.year(parts.numbers[0]), month)) return SheetMomentReader.tryDate(SheetMomentReader.year(parts.numbers[0]), month, 1, serial);
        let at = parts.wordAt;
        let after = parts.markAfter(at);
        if (names.endsWithAPoint(month) && after.startsWith('.')) after = $eq$text$substring(after, 1);
        if (parts.hasLead || parts.numbers.length === 0 || parts.numbers.length > 2) return false;
        if (at === parts.numbers.length) {
            return at === 1 && after.length === 0 && SheetMomentReader.joins(parts.markAfter(0), separator) && SheetMomentReader.tryDate($eq$time$dateTime.today().year, month, SheetMomentReader.day(parts.numbers[0]), serial);
        }
        if (parts.tail.length > 0 && parts.tail !== names.tail || !SheetMomentReader.joins(after, separator)) return false;
        if (at === 1) return SheetMomentReader.joins(parts.markAfter(0), separator) && SheetMomentReader.tryDate(SheetMomentReader.year(parts.numbers[1]), month, SheetMomentReader.day(parts.numbers[0]), serial);
        if (parts.numbers.length === 2) {
            let comma = parts.markAfter(1);
            return $eq$text$trim(comma) === ',' && $eq$text$isWhiteSpace(comma[comma.length - 1 | 0]) && SheetMomentReader.tryDate(SheetMomentReader.year(parts.numbers[1]), month, SheetMomentReader.day(parts.numbers[0]), serial);
        }
        if (SheetCalendarNames.takesADayAfterAName() && SheetMomentReader.tryDate($eq$time$dateTime.today().year, month, SheetMomentReader.day(parts.numbers[0]), serial)) return true;
        return SheetMomentReader.tryDate(SheetMomentReader.year(parts.numbers[0]), month, 1, serial);
    }

    static joins(between: string, separator: string) {
        let mark = $eq$text$trim(between);
        return mark.length === 0 || SheetDateParts.isMark(mark, separator);
    }

    static day(digits: string) {
        return digits.length > 2 ? -1 : SheetClock.number(digits);
    }

    static year(digits: string) {
        if (digits.length === 4) return SheetClock.number(digits);
        if (digits.length > 2) return -1;
        let year = SheetClock.number(digits);
        return year < SheetMomentReader.lastCenturyFrom ? 2000 + year | 0 : 1900 + year | 0;
    }

    static tryDate(year: number, month: number, day: number, serial: { v: number }) {
        serial.v = 0;
        if (year < 1900 || month < 1 || month > 12 || day < 1) return false;
        if (year === 1900 && month === 2 && day === 29) {
            serial.v = SheetMomentReader.leapDayOf1900;
            return true;
        }
        if (day > $eq$time$dateTime.daysInMonth(year, month)) return false;
        serial.v = SheetValue.fromDate($eq$time$dateTime.of(year, month, day)).number;
        return true;
    }

    static tryDotNet(text: string, serial: { v: number }) {
        serial.v = 0;
        let date: any; 
        if (!((date = ($eq$time$dateTime.tryParse(text))!) !== undefined || ((date = $eq$time$dateTime.minValue()), false)) || date.year < 1900 || !date.timeOfDay.equals($eq$time$timeSpan.zero)) return false;
        serial.v = SheetValue.fromDate(date).number;
        return true;
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetMomentReader';
    }
}

