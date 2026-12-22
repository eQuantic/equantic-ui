import { $eq, CancellationTokenSource } from "../runtime-exports";
import { CodeEditorController } from "./CodeEditorController";
import { CodeFormattingRequest } from "./CodeFormattingRequest";
import { CodeNarrowing$of } from "./CodeNarrowing$of";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeTextEdit } from "./CodeTextEdit";
import { ProviderRequest$cancel } from "./ProviderRequest$cancel";
import { UiThread$run } from "./UiThread$run";

export class CodeFormatting {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._request = null;
        this.providers = [];
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        editor.changed = $eq.delegates.combine(editor.changed, (_) => this.drop());
    }

    _editor!: CodeEditorController;
    _request!: CancellationTokenSource | null;
    providers!: any[];
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;

    get isFormatting(): boolean {
        return !(this._request == null);
    }

    get canFormat(): boolean {
        return !this._editor.readOnly && $eq.collections.count(this.providers) > 0;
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
        let request = $eq.cancellation.source();
        this._request = request;
        this.changed?.();
        this.ask([...this.providers], ranges, 0, 0, [], request);
        return true;
    }

    selected() {
        let ranges: CodeRange[] = [];
        for (const selection of $eq.collections.sequenceWalk(this._editor.selections)) {
            let line = selection.focus.line;
            $eq.collections.listAdd(ranges, selection.isEmpty ? new CodeRange(new CodePosition(line, 0), new CodePosition(line, this._editor.document.line(line).length)) : new CodeRange(selection.start, selection.end));
        }
        $eq.collections.listSortBy(ranges, (a, b) => a.start.compareTo(b.start), 'System.Comparison`1[eQuantic.UI.Code.CodeRange]');
        let apart: (CodeRange | null)[] = [];
        let last: CodeRange | null = null;
        for (const range of $eq.collections.listWalk(ranges)) {
            let before: any; 
            if ((before = last) != null && CodePosition.opLessOrEqual(range.start, before.end)) {
                last = new CodeRange(before.start, CodePosition.opGreaterThan(range.end, before.end) ? range.end : before.end);
                $eq.collections.listSet(apart, apart.length - 1, last);
                continue;
            }
            last = range;
            $eq.collections.listAdd(apart, range);
        }
        return apart;
    }

    async ask(providers: any[], ranges: (CodeRange | null)[], at: number, by: number, edits: CodeTextEdit[], request: CancellationTokenSource) {
        let rules = this._editor.rules;
        let answer: any = null;
        try {
            answer = await $eq.collections.item(providers, by).formatAsync(new CodeFormattingRequest(this._editor.document, $eq.collections.item(ranges, at), rules.indentWidth, rules.insertSpaces), request.token);
        } catch ($e: any) {
            let error = $e;
            if ($eq.exceptions.is($e, 'System.OperationCanceledException') && $eq.exceptions.filter(() => request.isCancellationRequested)) {
                return;
            } else {
                UiThread$run(() => this.failed?.(error));
            }
        }
        UiThread$run(() => {
            if (!(this._request === request)) return;
            if (answer == null && (by + 1 | 0) < $eq.collections.count(providers)) {
                this.ask(providers, ranges, at, by + 1 | 0, edits, request);
                return;
            }
            if (!(answer == null)) $eq.collections.addRange(edits, answer);
            if ((at + 1 | 0) < $eq.collections.count(ranges)) this.ask(providers, ranges, at + 1 | 0, 0, edits, request); else this.write(edits);
        });
    }

    write(edits: CodeTextEdit[]) {
        this._request = null;
        let ordered: any; 
        if (!((ordered = CodeTextEdit.inOrder(edits, this._editor.document)) != null)) this.failed?.($eq.exceptions.create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A formatter answered edits that overlap, or that stand outside the document.')); else { let narrowed: any; if ((($0) => (($0 != null && $eq.collections.count($0) > 0) && (narrowed = $0, true)))(CodeNarrowing$of(ordered, this._editor.document))) this._editor.holdingTheCaretsLine(() => this._editor.rewrite(narrowed, true)); }
        this.changed?.();
    }

    drop() {
        let request: any; 
        if (!((request = this._request) != null)) return;
        this._request = null;
        ProviderRequest$cancel(request, this.failed);
        this.changed?.();
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeFormatting';
    }
}

