import { $eq, TimeOnly } from "../runtime-exports";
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

    tryRead(text: string) {
        let serial: any;
        const $r = (() => {
            serial = 0;
            text = $eq.text.trim(SheetDateParts.plain(text));
            let names = SheetCalendarNames.of(this._held);
            this._held = names;
            let clock: any; 
            if (!((clock = SheetClock.in(text, names)) != null)) return ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryCulturesClock(text, names)) || ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDay(text, names));
            if (!clock.isRead) return false;
            let before = $eq.text.substring(text, 0, clock.start);
            let after = $eq.text.substring(text, clock.end);
            serial = clock.days;
            if (before.length === 0 && after.length === 0) return true;
            if (before.length > 0 && after.length > 0) return false;
            if (before.length > 0 && !$eq.text.isWhiteSpace(before[before.length - 1 | 0])) return false;
            if (after.length > 0 && !$eq.text.isWhiteSpace(after[0])) return false;
            let day: any; 
            if (!($o => (day = $o.serial, $o.$))(SheetMomentReader.tryDay($eq.text.trim((before + after)), names))) return false;
            serial = day + clock.days;
            return true;
        })();
        return { $: $r, serial };
    }

    static tryCulturesClock(text: string, names: SheetCalendarNames) {
        let serial: any;
        const $r = (() => {
            serial = 0;
            let mark = $eq.text.dateTimeFormat(false).timeSeparator;
            if (mark === ':' || $eq.text.indexOf(text, mark, 'ordinal') < 0) return false;
            if (($o => (serial = $o.days, $o.$))(SheetMomentReader.tryTime(text, mark))) return true;
            for (let at = text.length - 1 | 0; at > 0; at = at - 1 | 0) {
                if (!$eq.text.isWhiteSpace(text[at])) continue;
                let before = $eq.text.trimEnd($eq.text.substring(text, 0, at));
                let after = $eq.text.substring(text, at + 1 | 0);
                let time: any; let day: any; 
                if (($o => (time = $o.days, $o.$))(SheetMomentReader.tryTime(after, mark)) && ($o => (day = $o.serial, $o.$))(SheetMomentReader.tryDay(before, names)) || ($o => (time = $o.days, $o.$))(SheetMomentReader.tryTime(before, mark)) && ($o => (day = $o.serial, $o.$))(SheetMomentReader.tryDay(after, names))) {
                    serial = day + time;
                    return true;
                }
            }
            return false;
        })();
        return { $: $r, serial };
    }

    static tryTime(text: string, mark: string) {
        let days: any;
        const $r = (() => {
            days = 0;
            let at = $eq.text.indexOf(text, mark, 'ordinal');
            let next = at + mark.length | 0;
            if (at < 1 || next >= text.length || !SheetClock.isDigit(text[at - 1 | 0]) || !SheetClock.isDigit(text[next])) return false;
            if ($eq.text.endsWith(text, mark, 'ordinal')) return false;
            let time!: TimeOnly; 
            if (!((time = ($eq.time.timeOnly.tryParse(text))!) !== undefined || ((time = $eq.time.timeOnly.minValue()), false))) return false;
            days = time.toTimeSpan().totalDays;
            return true;
        })();
        return { $: $r, days };
    }

    static tryDay(text: string, names: SheetCalendarNames) {
        let serial: any;
        const $r = (() => {
            serial = 0;
            let format = $eq.text.dateTimeFormat(false);
            let parts = SheetDateParts.of(text);
            if (parts.words.length === 0) {
                if (!parts.areMarked(format.dateSeparator)) return false;
                if (names.order.length === 0 || parts.numbers.length > 3) return ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDotNet(text));
                return parts.tail.length === 0 || parts.tail === names.tail ? ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryNumbers(parts.numbers, names, text)) : false;
            }
            let month = parts.words.length === 1 ? names.month(parts.words[0]) : 0;
            if (month > 0 && names.order.length > 0 && !names.isYearFirst) return ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryNamed(text, parts, month, names, format.dateSeparator));
            if (parts.tail.endsWith(',')) return false;
            for (const word of $eq.collections.listWalk(parts.words)) if (names.isNoDates(word) || parts.numbers.length < 2 && SheetCalendarNames.isEastAsian(word)) return false;
            return ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDotNet(text));
        })();
        return { $: $r, serial };
    }

    static tryNumbers(numbers: string[], names: SheetCalendarNames, text: string) {
        let serial: any;
        const $r = (() => {
            serial = 0;
            if (numbers.length < 2) return false;
            let first = numbers[0];
            let last = numbers[numbers.length - 1 | 0];
            if (numbers.length === 3) {
                if (first.length > 2) return ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDate(SheetMomentReader.year(first), SheetMomentReader.day(numbers[1]), SheetMomentReader.day(last)));
                if (names.isYearFirst && last.length > 2) return ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDotNet(text));
                return ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDate(SheetMomentReader.year(numbers[names.order.indexOf('y')]), SheetMomentReader.day(numbers[names.order.indexOf('m')]), SheetMomentReader.day(numbers[names.order.indexOf('d')])));
            }
            if (first.length > 2) return names.isYearFirst && ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDate(SheetMomentReader.year(first), SheetMomentReader.day(last), 1));
            if (last.length <= 2) {
                let month = names.isMonthFirst ? first : last;
                if (($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDate($eq.time.dateTime.today().year, SheetMomentReader.day(month), SheetMomentReader.day(names.isMonthFirst ? last : first)))) return true;
            }
            return ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDate(SheetMomentReader.year(last), SheetMomentReader.day(first), 1));
        })();
        return { $: $r, serial };
    }

    static tryNamed(text: string, parts: SheetDateParts, month: number, names: SheetCalendarNames, separator: string) {
        let serial: any;
        const $r = (() => {
            serial = 0;
            if (parts.numbers.length === 1 && SheetCalendarNames.isAMonthAndItsYear(text, SheetMomentReader.year(parts.numbers[0]), month)) return ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDate(SheetMomentReader.year(parts.numbers[0]), month, 1));
            let at = parts.wordAt;
            let after = parts.markAfter(at);
            if (names.endsWithAPoint(month) && after.startsWith('.')) after = $eq.text.substring(after, 1);
            if (parts.hasLead || parts.numbers.length === 0 || parts.numbers.length > 2) return false;
            if (at === parts.numbers.length) {
                return at === 1 && after.length === 0 && SheetMomentReader.joins(parts.markAfter(0), separator) && ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDate($eq.time.dateTime.today().year, month, SheetMomentReader.day(parts.numbers[0])));
            }
            if (parts.tail.length > 0 && parts.tail !== names.tail || !SheetMomentReader.joins(after, separator)) return false;
            if (at === 1) return SheetMomentReader.joins(parts.markAfter(0), separator) && ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDate(SheetMomentReader.year(parts.numbers[1]), month, SheetMomentReader.day(parts.numbers[0])));
            if (parts.numbers.length === 2) {
                let comma = parts.markAfter(1);
                return $eq.text.trim(comma) === ',' && $eq.text.isWhiteSpace(comma[comma.length - 1 | 0]) && ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDate(SheetMomentReader.year(parts.numbers[1]), month, SheetMomentReader.day(parts.numbers[0])));
            }
            if (SheetCalendarNames.takesADayAfterAName() && ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDate($eq.time.dateTime.today().year, month, SheetMomentReader.day(parts.numbers[0])))) return true;
            return ($o => (serial = $o.serial, $o.$))(SheetMomentReader.tryDate(SheetMomentReader.year(parts.numbers[0]), month, 1));
        })();
        return { $: $r, serial };
    }

    static joins(between: string, separator: string) {
        let mark = $eq.text.trim(between);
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

    static tryDate(year: number, month: number, day: number) {
        let serial: any;
        const $r = (() => {
            serial = 0;
            if (year < 1900 || month < 1 || month > 12 || day < 1) return false;
            if (year === 1900 && month === 2 && day === 29) {
                serial = SheetMomentReader.leapDayOf1900;
                return true;
            }
            if (day > $eq.time.dateTime.daysInMonth(year, month)) return false;
            serial = SheetValue.fromDate($eq.time.dateTime.of(year, month, day)).number;
            return true;
        })();
        return { $: $r, serial };
    }

    static tryDotNet(text: string) {
        let serial: any;
        const $r = (() => {
            serial = 0;
            let date: any; 
            if (!((date = ($eq.time.dateTime.tryParse(text))!) !== undefined || ((date = $eq.time.dateTime.minValue()), false)) || date.year < 1900 || !date.timeOfDay.equals($eq.time.timeSpan.zero)) return false;
            serial = SheetValue.fromDate(date).number;
            return true;
        })();
        return { $: $r, serial };
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetMomentReader';
    }
}

