import { CodeCell } from "./CodeCell";
import { CodeInlayHint } from "./CodeInlayHint";
import { arraySet as $eq$collections$arraySet } from "../../utils/array-element";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { intRem as $eq$num$intRem } from "../../utils/overflow";
import { textElementStarts as $eq$text$textElementStarts } from "../../utils/text-elements";
import { unicodeCategory as $eq$text$unicodeCategory } from "../../utils/unicode-category";

export class CodeLineCells {
    constructor(text: string, tabSize: number, hints: CodeInlayHint[] | null = null) {
        this._columns = null!;
        this._cells = null!;
        this._ends = null!;
        this._carets = null!;
        this.text = null!;
        this.tabSize = 0;
        this.hints = null!;
        this.text = text;
        this.tabSize = Math.max(1, tabSize);
        this.hints = hints ?? [];
        let starts = $eq$text$textElementStarts(text);
        let hinted = $eq$collections$count(this.hints) > 0;
        this._columns = new Array(starts.length + 1 | 0).fill(0);
        this._cells = new Array(starts.length + 1 | 0).fill(0);
        this._ends = hinted ? new Array(starts.length + 1 | 0).fill(0) : this._cells;
        this._carets = hinted ? new Array(starts.length + 1 | 0).fill(0) : this._cells;
        let cell = 0;
        let said = 0;
        let next = 0;
        for (let i = 0; i <= starts.length; i = i + 1 | 0) {
            let start = i < starts.length ? starts[i] : text.length;
            $eq$collections$arraySet(this._columns, i, start);
            $eq$collections$arraySet(this._ends, i, cell + said | 0);
            $eq$collections$arraySet(this._carets, i, cell + said | 0);
            while (next < $eq$collections$count(this.hints) && $eq$collections$item(this.hints, next).position.column <= start) {
                said = said + $eq$collections$item(this.hints, next).cells | 0;
                if ($eq$collections$item(this.hints, next).isAboutWhatFollows(start > 0 ? text[start - 1 | 0] : ' ', start < text.length ? text[start] : ' ')) $eq$collections$arraySet(this._carets, i, cell + said | 0);
                next = next + 1 | 0;
            }
            $eq$collections$arraySet(this._cells, i, cell + said | 0);
            if (i < starts.length) cell = cell + this.elementWidth(text, start, (i + 1 | 0) < starts.length ? starts[i + 1 | 0] : text.length, cell) | 0;
        }
    }

    _columns!: number[];
    _cells!: number[];
    _ends!: number[];
    _carets!: number[];
    text!: string;
    tabSize!: number;
    hints!: CodeInlayHint[];

    get withoutHints(): CodeLineCells {
        return $eq$collections$count(this.hints) === 0 ? this : new CodeLineCells(this.text, this.tabSize);
    }

    get width(): number {
        return this._cells[this._cells.length - 1 | 0];
    }

    get count(): number {
        return this._columns.length - 1 | 0;
    }

    elementAt(index: number) {
        return new CodeCell(this._columns[index], this._columns[index + 1 | 0], this._cells[index], this._ends[index + 1 | 0] - this._cells[index] | 0);
    }

    cellOf(column: number) {
        return this.at(this._carets, column);
    }

    startOf(column: number) {
        return this.at(this._cells, column);
    }

    endOf(column: number) {
        return this.at(this._ends, column);
    }

    at(cells: number[], column: number) {
        if (column >= this.text.length) return cells[cells.length - 1 | 0];
        return cells[column <= 0 ? 0 : this.indexOf(column)];
    }

    columnAt(cell: number) {
        if (cell <= 0) return 0;
        for (let i = 0; i < this.count; i = i + 1 | 0) {
            let from = this._cells[i];
            let to = this._ends[i + 1 | 0];
            if (cell < Math.fround(from)) return this._columns[i];
            if (cell < Math.fround(to)) return Math.fround(cell - Math.fround(from)) <= Math.fround(Math.fround(to - from | 0) / 2) ? this._columns[i] : this._columns[i + 1 | 0];
        }
        return this.text.length;
    }

    columnUnder(cell: number) {
        if (cell < 0) return -1;
        for (let i = 0; i < this.count; i = i + 1 | 0) if (cell < Math.fround(this._ends[i + 1 | 0])) return cell < Math.fround(this._cells[i]) ? -1 : this._columns[i];
        return -1;
    }

    next(column: number) {
        if (column >= this.text.length) return this.text.length;
        if (column < 0) return 0;
        return this._columns[this.indexOf(column) + 1 | 0];
    }

    previous(column: number) {
        if (column <= 0) return 0;
        if (column > this.text.length) return this.text.length;
        let index = this.indexOf(column);
        return this._columns[index] === column ? this._columns[Math.max(0, index - 1 | 0)] : this._columns[index];
    }

    static widthOf(text: string, tabSize: number) {
        let stop = Math.max(1, tabSize);
        let cell = 0;
        for (const c of text.split('')) {
            if (c === '\t') cell = cell + (stop - $eq$num$intRem(cell, stop) | 0) | 0; else if (c < String.fromCharCode(0x80)) cell = cell + 1 | 0; else return new CodeLineCells(text, tabSize).width;
        }
        return cell;
    }

    indexOf(column: number) {
        let low = 0;
        let high = this.count;
        while (low < high) {
            let middle = Math.trunc(((low + high | 0) + 1 | 0) / 2);
            if (this._columns[middle] <= column) low = middle; else high = middle - 1 | 0;
        }
        return Math.min(low, this.count - 1 | 0);
    }

    elementWidth(text: string, start: number, end: number, cell: number) {
        let first = text[start];
        if (first === '\t') return this.tabSize - $eq$num$intRem(cell, this.tabSize) | 0;
        let codePoint = (start + 1 | 0) < end && (/^[\uD800-\uDBFF]$/.test(first) && /^[\uDC00-\uDFFF]$/.test(text[start + 1 | 0])) ? Number((first + text[start + 1 | 0]).codePointAt(0)) : first.charCodeAt(0);
        if (codePoint >= 0x0300) {
            let category = $eq$text$unicodeCategory(codePoint);
            if ((category === 'nonSpacingMark' || category === 'enclosingMark')) return 0;
        }
        if (CodeLineCells.isHangul(codePoint)) return Math.imul(2, CodeLineCells.hangulBlocks(text, start, end));
        if (CodeLineCells.isWide(codePoint)) return 2;
        for (let i = start + 1 | 0; i < end; i = i + 1 | 0) {
            let c = text[i];
            if (c === '\uFE0F') return 2;
            if (c === '\uD83C' && (i + 1 | 0) < end && text[i + 1 | 0] >= '\uDFFB' && text[i + 1 | 0] <= '\uDFFF') return 2;
        }
        if (codePoint >= 0x1F1E6 && codePoint <= 0x1F1FF && (end - start | 0) >= 4) return 2;
        return CodeLineCells.isZeroWidth(codePoint) ? 0 : 1;
    }

    static isHangul(codePoint: number) {
        return CodeLineCells.isLeading(codePoint) || CodeLineCells.isVowel(codePoint) || CodeLineCells.isFinal(codePoint) || CodeLineCells.isSyllable(codePoint);
    }

    static isLeading(codePoint: number) {
        return ((codePoint >= 0x1100 && codePoint <= 0x115F) || (codePoint >= 0xA960 && codePoint <= 0xA97C));
    }

    static isVowel(codePoint: number) {
        return ((codePoint >= 0x1160 && codePoint <= 0x11A7) || (codePoint >= 0xD7B0 && codePoint <= 0xD7C6));
    }

    static isFinal(codePoint: number) {
        return ((codePoint >= 0x11A8 && codePoint <= 0x11FF) || (codePoint >= 0xD7CB && codePoint <= 0xD7FB));
    }

    static isSyllable(codePoint: number) {
        return (codePoint >= 0xAC00 && codePoint <= 0xD7A3);
    }

    static hangulBlocks(text: string, start: number, end: number) {
        let blocks = 0;
        let takesVowel = false;
        let takesFinal = false;
        for (let i = start; i < end; i = i + 1 | 0) {
            let c = text[i].charCodeAt(0);
            if (!CodeLineCells.isHangul(c)) continue;
            let joinsAsVowel = takesVowel && CodeLineCells.isVowel(c);
            let joinsAsFinal = takesFinal && CodeLineCells.isFinal(c);
            if (!joinsAsVowel && !joinsAsFinal && c !== 0x1160) blocks = blocks + 1 | 0;
            takesVowel = CodeLineCells.isLeading(c);
            takesFinal = joinsAsVowel || CodeLineCells.isSyllable(c) && (c - 0xAC00 | 0) % 28 === 0;
        }
        return blocks;
    }

    static isWide(codePoint: number) {
        return (((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((((codePoint >= 0x1100 && codePoint <= 0x115F) || (codePoint >= 0x231A && codePoint <= 0x231B)) || (codePoint >= 0x2329 && codePoint <= 0x232A)) || (codePoint >= 0x23E9 && codePoint <= 0x23EC)) || codePoint === 0x23F0) || codePoint === 0x23F3) || (codePoint >= 0x25FD && codePoint <= 0x25FE)) || (codePoint >= 0x2614 && codePoint <= 0x2615)) || (codePoint >= 0x2630 && codePoint <= 0x2637)) || (codePoint >= 0x2648 && codePoint <= 0x2653)) || codePoint === 0x267F) || (codePoint >= 0x268A && codePoint <= 0x268F)) || codePoint === 0x2693) || codePoint === 0x26A1) || (codePoint >= 0x26AA && codePoint <= 0x26AB)) || (codePoint >= 0x26BD && codePoint <= 0x26BE)) || (codePoint >= 0x26C4 && codePoint <= 0x26C5)) || codePoint === 0x26CE) || codePoint === 0x26D4) || codePoint === 0x26EA) || (codePoint >= 0x26F2 && codePoint <= 0x26F3)) || codePoint === 0x26F5) || codePoint === 0x26FA) || codePoint === 0x26FD) || codePoint === 0x2705) || (codePoint >= 0x270A && codePoint <= 0x270B)) || codePoint === 0x2728) || codePoint === 0x274C) || codePoint === 0x274E) || (codePoint >= 0x2753 && codePoint <= 0x2755)) || codePoint === 0x2757) || (codePoint >= 0x2795 && codePoint <= 0x2797)) || codePoint === 0x27B0) || codePoint === 0x27BF) || (codePoint >= 0x2B1B && codePoint <= 0x2B1C)) || codePoint === 0x2B50) || codePoint === 0x2B55) || (codePoint >= 0x2E80 && codePoint <= 0x303E)) || (codePoint >= 0x3041 && codePoint <= 0x31E5)) || (codePoint >= 0x31EF && codePoint <= 0x3247)) || (codePoint >= 0x3250 && codePoint <= 0xA4C6)) || (codePoint >= 0xA960 && codePoint <= 0xA97C)) || (codePoint >= 0xAC00 && codePoint <= 0xD7A3)) || (codePoint >= 0xF900 && codePoint <= 0xFAD9)) || (codePoint >= 0xFE10 && codePoint <= 0xFE6B)) || (codePoint >= 0xFF01 && codePoint <= 0xFF60)) || (codePoint >= 0xFFE0 && codePoint <= 0xFFE6)) || (codePoint >= 0x16FE0 && codePoint <= 0x16FE3)) || (codePoint >= 0x16FF2 && codePoint <= 0x16FF6)) || (codePoint >= 0x17000 && codePoint <= 0x18CD5)) || (codePoint >= 0x18CFF && codePoint <= 0x18D1E)) || (codePoint >= 0x18D80 && codePoint <= 0x18DF2)) || (codePoint >= 0x1AFF0 && codePoint <= 0x1B2FB)) || (codePoint >= 0x1D300 && codePoint <= 0x1D376)) || codePoint === 0x1F004) || codePoint === 0x1F0CF) || codePoint === 0x1F18E) || (codePoint >= 0x1F191 && codePoint <= 0x1F19A)) || (codePoint >= 0x1F200 && codePoint <= 0x1F320)) || (codePoint >= 0x1F32D && codePoint <= 0x1F335)) || (codePoint >= 0x1F337 && codePoint <= 0x1F37C)) || (codePoint >= 0x1F37E && codePoint <= 0x1F393)) || (codePoint >= 0x1F3A0 && codePoint <= 0x1F3CA)) || (codePoint >= 0x1F3CF && codePoint <= 0x1F3D3)) || (codePoint >= 0x1F3E0 && codePoint <= 0x1F3F0)) || codePoint === 0x1F3F4) || (codePoint >= 0x1F3F8 && codePoint <= 0x1F43E)) || codePoint === 0x1F440) || (codePoint >= 0x1F442 && codePoint <= 0x1F4FC)) || (codePoint >= 0x1F4FF && codePoint <= 0x1F53D)) || (codePoint >= 0x1F54B && codePoint <= 0x1F54E)) || (codePoint >= 0x1F550 && codePoint <= 0x1F567)) || codePoint === 0x1F57A) || (codePoint >= 0x1F595 && codePoint <= 0x1F596)) || codePoint === 0x1F5A4) || (codePoint >= 0x1F5FB && codePoint <= 0x1F64F)) || (codePoint >= 0x1F680 && codePoint <= 0x1F6C5)) || codePoint === 0x1F6CC) || (codePoint >= 0x1F6D0 && codePoint <= 0x1F6D2)) || (codePoint >= 0x1F6D5 && codePoint <= 0x1F6D8)) || (codePoint >= 0x1F6DC && codePoint <= 0x1F6DF)) || (codePoint >= 0x1F6EB && codePoint <= 0x1F6EC)) || (codePoint >= 0x1F6F4 && codePoint <= 0x1F6FC)) || (codePoint >= 0x1F7E0 && codePoint <= 0x1F7F0)) || (codePoint >= 0x1F90C && codePoint <= 0x1F93A)) || (codePoint >= 0x1F93C && codePoint <= 0x1F945)) || (codePoint >= 0x1F947 && codePoint <= 0x1F9FF)) || (codePoint >= 0x1FA70 && codePoint <= 0x1FAF8)) || (codePoint >= 0x20000 && codePoint <= 0x33479));
    }

    static isZeroWidth(codePoint: number) {
        return ((((((((((((((codePoint === 0xAD || (codePoint >= 0x600 && codePoint <= 0x605)) || codePoint === 0x61C) || codePoint === 0x6DD) || codePoint === 0x70F) || codePoint === 0x8E2) || codePoint === 0x1160) || codePoint === 0x180E) || (codePoint >= 0x200B && codePoint <= 0x200F)) || (codePoint >= 0x202A && codePoint <= 0x202E)) || (codePoint >= 0x2060 && codePoint <= 0x206F)) || codePoint === 0xFEFF) || (codePoint >= 0x1BCA0 && codePoint <= 0x1BCA3)) || (codePoint >= 0x1D173 && codePoint <= 0x1D17A)) || (codePoint >= 0xE0001 && codePoint <= 0xE007F));
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeLineCells';
    }
}

