import { $eq, DateTime } from "../runtime-exports";
import { SheetClock } from "./SheetClock";

export class SheetCalendarNames {
    constructor(key: string) {
        this._key = null!;
        this._months = [];
        this._shortMonths = [];
        this._days = [];
        this.morning = null!;
        this.afternoon = null!;
        this.writesAfternoon = false;
        this.afternoonFirst = false;
        this.order = '';
        this.tail = '';
        this._key = key;
        for (let month = 1; month <= 12; month = month + 1 | 0) {
            let first = $eq.time.dateTime.of(2023, month, 1);
            $eq.collections.listAdd(this._months, $eq.text.format(first, 'MMMM'));
            $eq.collections.listAdd(this._shortMonths, $eq.text.format(first, 'MMM'));
        }
        for (let day = 1; day <= 7; day = day + 1 | 0) {
            let date = $eq.time.dateTime.of(2023, 10, day);
            $eq.collections.listAdd(this._days, SheetCalendarNames.firstWord($eq.text.format(date, 'dddd')));
            $eq.collections.listAdd(this._days, SheetCalendarNames.firstWord($eq.text.format(date, 'ddd')));
        }
        this.morning = $eq.text.format($eq.time.dateTime.of(2023, 1, 1, 1, 0, 0), 'tt');
        this.afternoon = $eq.text.format(SheetCalendarNames.sample, 'tt');
        let clock = $eq.text.format(SheetCalendarNames.sample, 't');
        this.writesAfternoon = this.afternoon.length > 0 && $eq.text.indexOf(clock, this.afternoon, 'ordinal') >= 0;
        this.afternoonFirst = this.writesAfternoon && $eq.text.startsWith(clock, this.afternoon, 'ordinal');
        this.readOrder($eq.text.format(SheetCalendarNames.sample, 'd'));
    }

    _key!: string;
    _months!: string[];
    _shortMonths!: string[];
    _days!: string[];
    morning!: string;
    afternoon!: string;
    writesAfternoon!: boolean;
    afternoonFirst!: boolean;
    order!: string;
    tail!: string;

    get isYearFirst(): boolean {
        return $eq.text.startsWith(this.order, 'y', 'ordinal');
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (SheetCalendarNames.$slots === null) {
            if (SheetCalendarNames.$failure !== null) throw SheetCalendarNames.$failure;
            let $slots: any = SheetCalendarNames.$slots = {};
            try {
                $slots.sample = $eq.time.dateTime.minValue();
                $slots.zones = null;
                $slots.sample = $eq.time.dateTime.of(2023, 10, 31, 13, 0, 0);
                $slots.zones = ['Z', 'GMT', 'UTC'];
            } catch ($error) {
                SheetCalendarNames.$slots = null;
                throw SheetCalendarNames.$failure = $eq.exceptions.typeInitialization('eQuantic.UI.Sheet.SheetCalendarNames', $error);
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

    static get zones(): string[] {
        return SheetCalendarNames.$init().zones;
    }

    static set zones(value: string[]) {
        SheetCalendarNames.$init().zones = value;
    }

    static of(held: SheetCalendarNames | null) {
        let key = $eq.text.format(SheetCalendarNames.sample, 'F') + '|' + $eq.text.format(SheetCalendarNames.sample, 'd');
        return !(held == null) && held._key === key ? held : new SheetCalendarNames(key);
    }

    month(word: string) {
        for (let i = 0; i < 12; i = i + 1 | 0) if (SheetCalendarNames.same(word, this._months[i]) || SheetCalendarNames.same(word, this._shortMonths[i]) || SheetCalendarNames.same(word + '.', this._shortMonths[i])) return i + 1 | 0;
        if (word.length < 3) return 0;
        let found = 0;
        for (let i = 0; i < 12; i = i + 1 | 0) {
            if (!$eq.text.startsWith(this._months[i], word, 'ordinalIgnoreCase')) continue;
            if (found !== 0) return 0;
            found = i + 1 | 0;
        }
        return found;
    }

    endsWithAPoint(month: number) {
        return this._shortMonths[month - 1 | 0].endsWith('.');
    }

    isNoDates(word: string) {
        for (const day of $eq.collections.listWalk(this._days)) if (SheetCalendarNames.same(word, day)) return true;
        for (const zone of SheetCalendarNames.zones) if (SheetCalendarNames.same(word, zone)) return true;
        return SheetCalendarNames.same(word, 'AM') || SheetCalendarNames.same(word, 'PM') || SheetCalendarNames.same(word, this.morning) || SheetCalendarNames.same(word, this.afternoon);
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
            this.tail = $eq.text.trim($eq.text.substring(written, at));
            if (digits === '31') order += 'd'; else if (digits === '10') order += 'm'; else if (digits === '2023' || digits === '23') order += 'y';
        }
        if (order.length === 3) this.order = order;
    }

    static firstWord(text: string) {
        let end = 0;
        while (end < text.length && (/^\p{L}$/u.test(text[end]))) end = end + 1 | 0;
        return $eq.text.substring(text, 0, end);
    }

    static same(a: string, b: string) {
        return $eq.text.equals(a, b, 'ordinalIgnoreCase');
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetCalendarNames';
    }
}

