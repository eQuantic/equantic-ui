import { CodeChange } from "./CodeChange";
import { CodeDocument } from "./CodeDocument";
import { CodeEdit } from "./CodeEdit";
import { CodeEditorController } from "./CodeEditorController";
import { CodeInlayHint } from "./CodeInlayHint";
import { CodeLineCells } from "./CodeLineCells";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeShift } from "./CodeShift";
import { ProviderQuestion } from "./ProviderQuestion";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { timeSpan as $eq$time$timeSpan, TimeSpan } from "../../utils/datetime";
import { boundDelegate as $eq$delegates$bound, delegateOfStatic as $eq$delegates$ofStatic } from "../../utils/delegates";
import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { equals as $eq$equals } from "../../utils/equals";
import { listCapacity as $eq$collections$listCapacity, order as $eq$collections$order } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { mapGet as $eq$mapGet, mapSet as $eq$mapSet, substring as $eq$text$substring } from "../../utils/overflow";
import * as $eq$query from "../../utils/query";
import { hasNonWhiteSpace as $eq$text$hasNonWhiteSpace, isWhiteSpace as $eq$text$isWhiteSpace } from "../../utils/white-space";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeInlayHints {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._question = null!;
        this._items = [];
        this._lines = null;
        this._first = 0;
        this._last = -1;
        this._enabled = false;
        this._typed = false;
        this.providers = [];
        this.delay = $eq$time$timeSpan.fromMilliseconds(300n);
        this.viewDelay = $eq$time$timeSpan.fromMilliseconds(50n);
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        this._question = ProviderQuestion.aboutText(editor, $eq$delegates$bound(this, this.edited), $eq$delegates$bound(this, this.check), (error) => this.failed?.(error));
    }

    _editor!: CodeEditorController;
    _question!: ProviderQuestion;
    _items!: CodeInlayHint[];
    _lines!: any;
    _first!: number;
    _last!: number;
    _enabled!: boolean;
    _typed!: boolean;
    providers!: any[];
    delay!: TimeSpan;
    viewDelay!: TimeSpan;
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;
    static leastAround: number = 30;

    get enabled(): boolean {
        return this._enabled;
    }

    set enabled(value: boolean) {
        if (value === this._enabled) return;
        this._enabled = value;
        this.check();
    }

    get items(): CodeInlayHint[] {
        return this._items;
    }

    check() {
        this._question.drop();
        this._typed = false;
        this._last = -1;
        if (this._enabled && $eq$collections$count(this.providers) > 0) this._question.start(this.viewDelay, $eq$delegates$bound(this, this.ask)); else this.show([]);
    }

    on(line: number) {
        if ($eq$collections$count(this._items) === 0) return [];
        if (this._lines == null) {
            this._lines = $eq$collections$dictionary<number, any>();
            for (const hint of $eq$collections$sequenceWalk(this._items)) {
                if (!this._lines.has(hint.position.line)) $eq$mapSet(this._lines, hint.position.line, []);
                $eq$collections$listAdd($eq$mapGet(this._lines, hint.position.line), hint);
            }
        }
        let hints!: CodeInlayHint[]; 
        return (($0) => ($0.has(line) ? ((hints = $0.get(line)), true) : ((hints = null!), false)))(this._lines) ? hints : [];
    }

    widest(widths: number[]) {
        let widest = 0;
        let line = -1;
        let width = 0;
        for (const hint of $eq$collections$sequenceWalk(this._items)) {
            if (hint.position.line !== line) {
                line = hint.position.line;
                width = $eq$collections$item(widths, line);
            }
            width = width + hint.cells | 0;
            widest = Math.max(widest, width);
        }
        return widest;
    }

    viewed() {
        if (!this._enabled || this._typed || $eq$collections$count(this.providers) === 0) return;
        let [first, last] = this.inView();
        if (first < this._first || last > this._last) this._question.start(this.viewDelay, $eq$delegates$bound(this, this.ask));
    }

    forget() {
        return this.hold([]);
    }

    carry(edit: CodeEdit) {
        if ($eq$collections$count(this._items) === 0) return;
        let shift = new CodeShift(edit);
        let moved: CodeInlayHint[] = ($eq$collections$listCapacity($eq$collections$count(this._items)), []);
        for (const hint of $eq$collections$sequenceWalk(this._items)) {
            let at = hint.position;
            if (CodePosition.opGreaterThan(at, edit.range.start) && CodePosition.opLessThan(at, edit.range.end)) continue;
            let to = edit.range.isEmpty && $eq$equals(at, edit.range.start) && !this.goesAfter(hint, edit) ? at : shift.carry(new CodeRange(at)).start;
            $eq$collections$listAdd(moved, $eq$equals(to, at) ? hint : $eq$withPatch(hint, { position: to }));
        }
        this.hold(moved);
    }

    goesAfter(hint: CodeInlayHint, edit: CodeEdit) {
        let from = hint.position;
        let to = edit.insertedRange.end;
        let line = this._editor.document.line(to.line);
        let before = from.column > 0 ? this._editor.document.line(from.line)[from.column - 1 | 0] : ' ';
        let after = to.column < line.length ? line[to.column] : ' ';
        return hint.isAboutWhatFollows(before, after) ? $eq$query.all(edit.insertedText, $eq$delegates$ofStatic('bool char.IsWhiteSpace(char)', (c: string) => $eq$text$isWhiteSpace(c))) : $eq$query.all(edit.insertedText, CodeDocument.isWordChar);
    }

    edited(change: CodeChange) {
        if (change.replaced) {
            this.check();
            return;
        }
        this._typed = this._enabled && $eq$collections$count(this.providers) > 0;
        if (this._typed) this._question.start(this.delay, $eq$delegates$bound(this, this.ask)); else this._question.drop();
    }

    inView(): [number, number] {
        let view = this._editor.view;
        let end = this._editor.document.lineCount - 1 | 0;
        if (view.height <= 0) return [0, end];
        let first = $eq$num$clamp(this._editor.grid.lineAt(view.y), 0, end, 'int32');
        return [first, $eq$num$clamp(this._editor.grid.lineAt(Math.fround(view.y + view.height)), first, end, 'int32')];
    }

    ask(number: number) {
        this._typed = false;
        let document = this._editor.document;
        let [first, last] = this.inView();
        let around = Math.max(CodeInlayHints.leastAround, (last - first | 0) + 1 | 0);
        this._first = Math.max(0, first - around | 0);
        this._last = Math.min(document.lineCount - 1 | 0, last + around | 0);
        let range = new CodeRange(new CodePosition(this._first, 0), new CodePosition(this._last, document.line(this._last).length));
        this._question.every(number, [...this.providers], (provider, cancellation) => provider.hintsAsync(document, range, cancellation), (answers) => this.answered(answers, range));
    }

    answered(answers: (CodeInlayHint[] | null)[], range: CodeRange) {
        this._question.over();
        if (this._question.threw && $eq$query.all(answers, (answer) => answer == null)) return;
        let hints: CodeInlayHint[] = [];
        for (const answer of $eq$collections$sequenceWalk(answers)) {
            for (const hint of $eq$collections$sequenceWalk(answer ?? [])) {
                let at = hint.position;
                if (CodePosition.opLessThan(at, range.start) || CodePosition.opGreaterThan(at, range.end) || !$eq$equals(this._editor.document.clamp(at), at)) continue;
                let label: any; 
                if ((label = CodeInlayHints.labelOf(hint)) != null) $eq$collections$listAdd(hints, $eq$withPatch(hint, { label: label }));
            }
        }
        this.show([...$eq$query.thenBy($eq$query.orderBy(hints, (hint) => hint.position.line, $eq$collections$order('value', 'comparable')), (hint) => hint.position.column, $eq$collections$order('value', 'comparable'))]);
    }

    static labelOf(hint: CodeInlayHint) {
        let label = hint.label.replaceAll('\n', ' ').replaceAll('\r', ' ').replaceAll('\t', ' ');
        if ((!$eq$text$hasNonWhiteSpace(label))) return null;
        if (label.length <= 43) return label;
        let cells = new CodeLineCells(label, 1);
        return $eq$text$substring(label, 0, cells.elementAt(cells.indexOf(43 - 1)).start) + '…';
    }

    show(items: CodeInlayHint[]) {
        if (CodeInlayHints.same(items, this._items)) return;
        this.hold(items);
        this.changed?.();
    }

    hold(items: CodeInlayHint[]) {
        this._items = items;
        this._lines = null;
    }

    static same(some: CodeInlayHint[], others: CodeInlayHint[]) {
        if ($eq$collections$count(some) !== $eq$collections$count(others)) return false;
        for (let i = 0; i < $eq$collections$count(some); i = i + 1 | 0) if (!$eq$equals($eq$collections$item(some, i), $eq$collections$item(others, i))) return false;
        return true;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeInlayHints';
    }
}

