import { $SheetErrorValue } from "../runtime-exports";
import { SheetMomentReader } from "./SheetMomentReader";
import { SheetValue } from "./SheetValue";
import { timeSpan as $eq$time$timeSpan } from "../../utils/datetime";
import { pow as $eq$math$pow } from "../../utils/dotnet-math";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { format as $eq$text$format } from "../../utils/format";
import { dateTimeFormatInfo as $eq$text$dateTimeFormat, numberFormatInfo as $eq$text$numberFormat } from "../../utils/format-culture";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { realTryParse as $eq$num$realTryParse } from "../../utils/number-parse";
import { substring as $eq$text$substring } from "../../utils/overflow";
import { indexOf as $eq$text$indexOf, startsWith as $eq$text$startsWith } from "../../utils/string-search";
import { equals as $eq$text$equals } from "../../utils/string-statics";
import { trim as $eq$text$trim, trimEnd as $eq$text$trimEnd } from "../../utils/white-space";

export class SheetValueReader {
    constructor(trueWord: string = 'TRUE', falseWord: string = 'FALSE') {
        this._moments = new SheetMomentReader();
        this.trueWord = null!;
        this.falseWord = null!;
        this.trueWord = trueWord;
        this.falseWord = falseWord;
    }

    _moments!: SheetMomentReader;
    trueWord!: string;
    falseWord!: string;
    static numberStyle: number = 231;
    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (SheetValueReader.$slots === null) {
            if (SheetValueReader.$failure !== null) throw SheetValueReader.$failure;
            let $slots: any = SheetValueReader.$slots = {};
            try {
                $slots.default = null;
                $slots.default = new SheetValueReader();
            } catch ($error) {
                SheetValueReader.$slots = null;
                throw SheetValueReader.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Sheet.SheetValueReader', $error);
            }
        }
        return SheetValueReader.$slots;
    }

    static get default(): SheetValueReader {
        return SheetValueReader.$init().default;
    }

    static set default(value: SheetValueReader) {
        SheetValueReader.$init().default = value;
    }

    read(input: string) {
        if (input.length === 0) return SheetValue.empty;
        let text = $eq$text$trim(input);
        if (text.length === 0) return SheetValue.fromText(input);
        let error: $SheetErrorValue = SheetValue.errorOf(text);
        if (error !== 'none') return SheetValue.fromError(error);
        if ($eq$text$equals(text, this.trueWord, 'ordinalIgnoreCase')) return SheetValue.fromBoolean(true);
        if ($eq$text$equals(text, this.falseWord, 'ordinalIgnoreCase')) return SheetValue.fromBoolean(false);
        let misgrouped = false;
        if (SheetValueReader.hasDigit(text)) {
            let body = text;
            let percent = body.endsWith('%');
            if (percent) body = $eq$text$trimEnd($eq$text$substring(body, 0, body.length - 1 | 0));
            let number: any; 
            if (((number = $eq$num$realTryParse(body, 'double', SheetValueReader.numberStyle)) !== undefined || ((number = 0), false)) && !(Math.abs(number) === Infinity)) {
                if (SheetValueReader.groupedAsTheCultureWrites(body)) return SheetValue.fromNumber(percent ? number / 100 : number);
                misgrouped = true;
            }
            if (percent) return SheetValue.fromText(input);
        }
        if (misgrouped && !SheetValueReader.isAMomentsMark($eq$text$numberFormat(false).numberGroupSeparator)) return SheetValue.fromText(input);
        let serial: any; 
        return SheetValueReader.hasDigit(text) && this._moments.tryRead(text, { get v() { return serial; }, set v($v) { serial = $v; } }) ? SheetValue.fromSerial(serial) : SheetValue.fromText(input);
    }

    write(value: SheetValue) {
        switch (value.kind) {
            case 'number':
                return $eq$text$format(value.number, 'G15', undefined, undefined, 'double');
            case 'date':
                if (!value.isInCalendar) return '####';
                let date = value.date;
                if (value.number < 1) return $eq$text$format(date, 't');
                return date.timeOfDay.equals($eq$time$timeSpan.zero) ? $eq$text$format(date, 'd') : $eq$text$format(date, 'g');
            case 'boolean':
                return value.isTrue ? this.trueWord : this.falseWord;
            case 'error':
                return SheetValue.codeOf(value.error);
            case 'text':
                return value.text;
            default:
                return '';
        }
    }

    static isAMomentsMark(mark: string) {
        return mark === $eq$text$dateTimeFormat(false).dateSeparator || mark === $eq$text$dateTimeFormat(false).timeSeparator;
    }

    static hasDigit(text: string) {
        for (const c of text.split('')) if (c >= '0' && c <= '9') return true;
        return false;
    }

    static groupedAsTheCultureWrites(body: string) {
        let format = $eq$text$numberFormat(false);
        let start = 0;
        if ($eq$text$startsWith(body, format.negativeSign, 'ordinal')) start = format.negativeSign.length; else if ($eq$text$startsWith(body, format.positiveSign, 'ordinal')) start = format.positiveSign.length;
        let end = $eq$text$indexOf(body, format.numberDecimalSeparator, start, 'ordinal');
        if (end < 0) end = body.length;
        for (let i = start; i < end; i = i + 1 | 0) {
            if (body[i] === 'e' || body[i] === 'E') {
                end = i;
                break;
            }
        }
        let whole = $eq$text$trim($eq$text$substring(body, start, end - start | 0));
        for (let i = 0; i < whole.length; i = i + 1 | 0) {
            let digit = whole[i] >= '0' && whole[i] <= '9';
            if (digit) continue;
            if (i === 0 || i === (whole.length - 1 | 0)) return false;
            let before = whole[i - 1 | 0] >= '0' && whole[i - 1 | 0] <= '9';
            if (!before) return false;
        }
        let groups = SheetValueReader.groups(whole);
        if (groups.length < 2) return true;
        let written = SheetValueReader.groups($eq$text$format($eq$math$pow(10, SheetValueReader.significantDigits(whole) - 1 | 0), 'N0', undefined, undefined, 'double'));
        if (written.length !== groups.length) return false;
        for (let i = 1; i < groups.length; i = i + 1 | 0) if (groups[i] !== written[i]) return false;
        return true;
    }

    static significantDigits(whole: string) {
        let digits = 0;
        for (const c of whole.split('')) {
            if (c < '0' || c > '9') continue;
            if (digits === 0 && c === '0') continue;
            digits = digits + 1 | 0;
        }
        return Math.max(digits, 1);
    }

    static groups(text: string) {
        let groups: number[] = [];
        let run = 0;
        for (const c of text.split('')) {
            if (c >= '0' && c <= '9') run = run + 1 | 0; else if (run > 0) {
                $eq$collections$listAdd(groups, run);
                run = 0;
            }
        }
        if (run > 0) $eq$collections$listAdd(groups, run);
        return groups;
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetValueReader';
    }
}

