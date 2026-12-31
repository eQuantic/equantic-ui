import { CodeEditorController } from "./CodeEditorController";
import { CodeFormatting$Answer } from "./CodeFormatting$Answer";
import { CodeFormattingRequest } from "./CodeFormattingRequest";
import { CodeNarrowing$of } from "./CodeNarrowing$of";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeTextEdit } from "./CodeTextEdit";
import { ProviderQuestion } from "./ProviderQuestion";
import { count as $eq$collections$count } from "../../utils/collections";
import { timeSpan as $eq$time$timeSpan } from "../../utils/datetime";
import { combineDelegate as $eq$delegates$combine } from "../../utils/delegates";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { removeRange as $eq$collections$listRemoveRange, listSortBy as $eq$collections$listSortBy } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listSet as $eq$collections$listSet, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { unwrap as $eq$nullable$value } from "../../utils/nullable";
import * as $eq$query from "../../utils/query";

export class CodeFormatting {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._question = null!;
        this.providers = [];
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        this._question = new ProviderQuestion((error) => this.failed?.(error));
        editor.changed = $eq$delegates$combine(editor.changed, (_) => this.drop());
    }

    _editor!: CodeEditorController;
    _question!: ProviderQuestion;
    providers!: any[];
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;

    get isFormatting(): boolean {
        return this._question.isOut;
    }

    get canFormat(): boolean {
        return !this._editor.readOnly && $eq$collections$count(this.providers) > 0;
    }

    format() {
        return this.start([null]);
    }

    formatSelection() {
        return this.start(this.selected());
    }

    start(ranges: (CodeRange | null)[]) {
        if (!this.canFormat) return false;
        if (!(this._editor.composition == null)) this._editor.setComposition('');
        this.drop();
        this._question.start($eq$time$timeSpan.zero, (number: number) => {
            this.changed?.();
            this.ask(number, [...this.providers], [...ranges], []);
        });
        return true;
    }

    selected() {
        let ranges: CodeRange[] = [];
        for (const selection of $eq$collections$sequenceWalk(this._editor.selections)) {
            let line = selection.focus.line;
            $eq$collections$listAdd(ranges, selection.isEmpty ? new CodeRange(new CodePosition(line, 0), new CodePosition(line, this._editor.document.line(line).length)) : new CodeRange(selection.start, selection.end));
        }
        $eq$collections$listSortBy(ranges, (a, b) => a.start.compareTo(b.start), 'System.Comparison`1[eQuantic.UI.Code.CodeRange]');
        let apart: (CodeRange | null)[] = [];
        let last: CodeRange | null = null;
        for (const range of $eq$collections$listWalk(ranges)) {
            let before: any; 
            if ((before = last) != null && CodePosition.opLessOrEqual(range.start, before.end)) {
                last = new CodeRange(before.start, CodePosition.opGreaterThan(range.end, before.end) ? range.end : before.end);
                $eq$collections$listSet(apart, apart.length - 1, last);
                continue;
            }
            last = range;
            $eq$collections$listAdd(apart, range);
        }
        return apart;
    }

    ask(number: number, providers: any[], ranges: (CodeRange | null)[], answers: CodeFormatting$Answer[]) {
        let rules = this._editor.rules;
        let answered = true;
        while (answered) {
            answered = false;
            let asking = true;
            let asked = new CodeFormattingRequest(this._editor.document, ranges[answers.length], rules.indentWidth, rules.insertSpaces);
            this._question.first(number, providers, (provider, cancellation) => provider.formatAsync(asked, cancellation), (answer, _: number) => {
                CodeFormatting.take(answer ?? [], ranges, answers);
                if (answers.length === ranges.length) this.write([...$eq$query.selectMany(answers, (one) => one.edits)]); else if (asking) answered = true; else this.ask(number, providers, ranges, answers);
            });
            asking = false;
        }
    }

    static take(edits: CodeTextEdit[], ranges: (CodeRange | null)[], answers: CodeFormatting$Answer[]) {
        let at = answers.length;
        let reach = at === 0 ? CodePosition.start : answers[at - 1 | 0].reach;
        let met = $eq$query.any(edits, (edit) => CodePosition.opLessOrEqual(edit.range.start, reach)) ? answers.findIndex((before) => CodeFormatting.meet(before.edits, edits)) : -1;
        if (met < 0) {
            for (const edit of $eq$collections$sequenceWalk(edits)) if (CodePosition.opGreaterThan(edit.range.end, reach)) reach = edit.range.end;
            $eq$collections$listAdd(answers, new CodeFormatting$Answer(edits, reach));
            return;
        }
        $eq$collections$listSet(ranges, met, new CodeRange($eq$nullable$value(ranges[met]!).start, $eq$nullable$value(ranges[at]!).end));
        $eq$collections$listRemoveRange(ranges, met + 1 | 0, at - met | 0);
        $eq$collections$listRemoveRange(answers, met, at - met | 0);
    }

    static meet(before: CodeTextEdit[], after: CodeTextEdit[]) {
        for (const one of $eq$collections$sequenceWalk(before)) for (const other of $eq$collections$sequenceWalk(after)) if (CodePosition.opLessOrEqual(one.range.start, other.range.end) && CodePosition.opLessOrEqual(other.range.start, one.range.end)) return true;
        return false;
    }

    write(edits: CodeTextEdit[]) {
        this._question.over();
        let ordered: any; 
        if (!((ordered = CodeTextEdit.inOrder(edits, this._editor.document)) != null)) this.failed?.($eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A formatter answered edits that overlap, or that stand outside the document.')); else { let narrowed: any; if ((($0) => (($0 != null && $eq$collections$count($0) > 0) && (narrowed = $0, true)))(CodeNarrowing$of(ordered, this._editor.document))) this._editor.holdingTheCaretsLine(() => this._editor.rewrite(narrowed, true)); }
        this.changed?.();
    }

    drop() {
        if (!this._question.isOut) return;
        this._question.drop();
        this.changed?.();
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeFormatting';
    }
}

