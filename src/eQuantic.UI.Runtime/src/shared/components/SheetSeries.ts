import { toLower as $eq$text$toLower, toUpper as $eq$text$toUpper } from "../../utils/casing";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { dateTime as $eq$time$dateTime } from "../../utils/datetime";
import { format as $eq$text$format } from "../../utils/format";
import { listCopy as $eq$collections$listCopy } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { realParse as $eq$num$realParse } from "../../utils/number-parse";
import { intRem as $eq$num$intRem, saturate as $eq$num$saturate, saturateLong as $eq$num$saturateLong, substring as $eq$text$substring } from "../../utils/overflow";
import { round as $eq$math$round } from "../../utils/rounding";
import { equals as $eq$text$equals } from "../../utils/string-statics";
import { trim as $eq$text$trim } from "../../utils/white-space";
import { SheetValue } from "./SheetValue";
import { SheetValueReader } from "./SheetValueReader";

export class SheetSeries {
    constructor(inputs: string[], values: SheetValue[], reader: SheetValueReader, series: boolean = true) {
        this._inputs = null!;
        this._reader = null!;
        this._kind = 0;
        this._start = 0;
        this._step = 0;
        this._names = null;
        this._prefix = '';
        this._digits = 0;
        this._case = '';
        this._dotless = false;
        this._percent = false;
        this._time = false;
        this._inputs = $eq$collections$listCopy(inputs);
        this._kind = SheetSeries.copyLine;
        this._reader = reader;
        let count = $eq$collections$count(values);
        if (count === 0) return;
        let numbers = true;
        let dates = true;
        for (const value of $eq$collections$sequenceWalk(values)) {
            if (value.kind !== 'number') numbers = false;
            if (value.kind !== 'date') dates = false;
        }
        if (numbers || dates) {
            let counts = count > 1 || dates;
            if (counts !== series) return;
            let points: number[] = [];
            for (const value of $eq$collections$sequenceWalk(values)) $eq$collections$listAdd(points, value.number);
            let time = dates;
            for (const value of $eq$collections$sequenceWalk(values)) time = time && value.number >= 0 && value.number < 1;
            this._time = time;
            [this._start, this._step] = SheetSeries.trend(points, this._time ? 1.0 / 24 : 1);
            this._kind = numbers ? SheetSeries.numberLine : SheetSeries.dateLine;
            let percent = numbers;
            for (const input of $eq$collections$sequenceWalk(inputs)) percent = percent && $eq$text$trim(input).endsWith('%');
            this._percent = percent;
            return;
        }
        if (!series) return;
        for (const picture of ['dddd', 'ddd', 'MMMM', 'MMM']) {
            let names = SheetSeries.names(picture);
            let at: number[] = [];
            for (const input of $eq$collections$sequenceWalk(inputs)) {
                let index = SheetSeries.indexOf(names, $eq$text$trim(input));
                if (index < 0) break;
                $eq$collections$listAdd(at, index);
            }
            if (at.length !== count) continue;
            let step = count > 1 ? SheetSeries.mod(at[1] - at[0] | 0, names.length) : 1;
            for (let i = 2; i < count; i = i + 1 | 0) if (SheetSeries.mod(at[i] - at[i - 1 | 0] | 0, names.length) !== step) return;
            this._names = names;
            this._kind = SheetSeries.nameLine;
            this._start = at[0];
            this._step = step;
            this._case = SheetSeries.caseOf(inputs);
            let dotless = true;
            for (const input of $eq$collections$sequenceWalk(inputs)) dotless = dotless && !$eq$text$trim(input).endsWith('.');
            this._dotless = dotless;
            return;
        }
        let prefix = '';
        let found: number[] = [];
        for (let i = 0; i < count; i = i + 1 | 0) {
            let head: any; let tail: any; 
            if ($eq$collections$item(values, i).kind !== 'text' || !SheetSeries.splitNumber($eq$collections$item(inputs, i), { get v() { return head; }, set v($v) { head = $v; } }, { get v() { return tail; }, set v($v) { tail = $v; } })) return;
            if (i === 0) prefix = head; else if (head !== prefix) return;
            if (i === 0 && tail.length > 1 && tail[0] === '0') this._digits = tail.length;
            $eq$collections$listAdd(found, $eq$num$realParse(tail, 'double', undefined, true));
        }
        [this._start, this._step] = SheetSeries.trend(found, 1);
        this._step = $eq$math$round(this._step);
        this._prefix = prefix;
        this._kind = SheetSeries.numberedLine;
    }

    _inputs!: string[];
    _reader!: SheetValueReader;
    _kind!: number;
    _start!: number;
    _step!: number;
    _names!: string[] | null;
    _prefix!: string;
    _digits!: number;
    _case!: string;
    _dotless!: boolean;
    _percent!: boolean;
    _time!: boolean;
    static copyLine: number = 0;
    static numberLine: number = 1;
    static dateLine: number = 2;
    static nameLine: number = 3;
    static numberedLine: number = 4;

    at(position: number) {
        switch (this._kind) {
            case SheetSeries.numberLine:
                {
                    let number = this._start + this._step * position;
                    return this._percent ? $eq$text$format((number * 100), 'G15', undefined, undefined, 'double') + '%' : this._reader.write(SheetValue.fromNumber(number));
                }
            case SheetSeries.dateLine:
                {
                    let serial = this._start + this._step * position;
                    if (this._time) {
                        serial -= Math.floor(serial);
                        if (serial >= 1) serial = 0;
                    }
                    let date = SheetValue.fromSerial(serial);
                    return this._reader.write(date.isInCalendar && (this._time || serial >= 1) ? date : SheetValue.fromNumber(serial));
                }
            case SheetSeries.nameLine:
                {
                    let names = this._names!;
                    let name = names[SheetSeries.mod($eq$num$saturate((this._start + this._step * position)), names.length)];
                    if (this._dotless && name.endsWith('.')) name = $eq$text$substring(name, 0, name.length - 1 | 0);
                    return this._case === 'upper' ? $eq$text$toUpper(name) : this._case === 'lower' ? $eq$text$toLower(name) : name;
                }
            case SheetSeries.numberedLine:
                {
                    let number = $eq$num$saturateLong(Math.abs($eq$math$round(this._start + this._step * position)));
                    return this._prefix + String(number).padStart(this._digits, '0');
                }
            default:
                return this._inputs.length === 0 ? '' : this._inputs[SheetSeries.mod(position, this._inputs.length)];
        }
    }

    static trend(points: number[], single: number): [number, number] {
        let count = points.length;
        if (count === 1) return [points[0], single];
        let meanX = (count - 1 | 0) / 2.0;
        let meanY = 0.0;
        for (const point of $eq$collections$listWalk(points)) meanY += point;
        meanY /= count;
        let across = 0.0;
        let spread = 0.0;
        for (let i = 0; i < count; i = i + 1 | 0) {
            across += (i - meanX) * (points[i] - meanY);
            spread += (i - meanX) * (i - meanX);
        }
        let step = across / spread;
        return [meanY - step * meanX, step];
    }

    static names(picture: string) {
        let names: string[] = [];
        let days = picture.startsWith('d');
        for (let i = 0; i < (days ? 7 : 12); i = i + 1 | 0) {
            let date = days ? $eq$time$dateTime.of(2023, 1, 1 + i | 0) : $eq$time$dateTime.of(2023, 1 + i | 0, 1);
            $eq$collections$listAdd(names, $eq$text$format(date, picture));
        }
        return names.slice();
    }

    static indexOf(names: string[], text: string) {
        for (let i = 0; i < names.length; i = i + 1 | 0) {
            let name = names[i];
            if ($eq$text$equals(name, text, 'currentCultureIgnoreCase')) return i;
            if (name.endsWith('.') && $eq$text$equals($eq$text$substring(name, 0, name.length - 1 | 0), text, 'currentCultureIgnoreCase')) return i;
        }
        return -1;
    }

    static caseOf(inputs: string[]) {
        let upper = true;
        let lower = true;
        for (const input of $eq$collections$sequenceWalk(inputs)) {
            if (input !== $eq$text$toUpper(input)) upper = false;
            if (input !== $eq$text$toLower(input)) lower = false;
        }
        return upper ? 'upper' : lower ? 'lower' : '';
    }

    static splitNumber(input: string, head: { v: string }, tail: { v: string }) {
        let end = input.length;
        let start = end;
        while (start > 0 && input[start - 1 | 0] >= '0' && input[start - 1 | 0] <= '9') start = start - 1 | 0;
        head.v = $eq$text$substring(input, 0, start);
        tail.v = $eq$text$substring(input, start);
        return tail.v.length > 0 && tail.v.length <= 15 && head.v.length > 0;
    }

    static mod(value: number, size: number) {
        return $eq$num$intRem($eq$num$intRem(value, size) + size | 0, size);
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetSeries';
    }
}

