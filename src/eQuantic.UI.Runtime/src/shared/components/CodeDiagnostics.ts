import { CancellationToken, CancellationTokenSource, TimeSpan } from "../runtime-exports";
import { cancellationSource as $eq$cancellation$source, delay as $eq$task$delay } from "../../utils/cancellation";
import { count as $eq$collections$count } from "../../utils/collections";
import { timeSpan as $eq$time$timeSpan } from "../../utils/datetime";
import { boundDelegate as $eq$delegates$bound, combineDelegate as $eq$delegates$combine } from "../../utils/delegates";
import { equalsInstance as $eq$equalsInstance } from "../../utils/equals";
import { filter as $eq$exceptions$filter, is as $eq$exceptions$is } from "../../utils/exceptions";
import { toArray as $eq$linq$toArray } from "../../utils/linq";
import { removeAt as $eq$collections$listRemoveAt } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listClear as $eq$collections$listClear, listSet as $eq$collections$listSet, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import * as $eq$query from "../../utils/query";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { CodeChange } from "./CodeChange";
import { CodeDiagnostic } from "./CodeDiagnostic";
import { CodeDocument } from "./CodeDocument";
import { CodeEdit } from "./CodeEdit";
import { CodeEditorController } from "./CodeEditorController";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeShift } from "./CodeShift";
import { ProviderRequest$cancel } from "./ProviderRequest$cancel";
import { UiThread$run } from "./UiThread$run";

export class CodeDiagnostics {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._reported = [];
        this._answered = [];
        this._items = [];
        this._generation = 0;
        this._request = null;
        this._waiting = 0;
        this.providers = [];
        this.delay = $eq$time$timeSpan.fromMilliseconds(500n);
        this.changed = null;
        this.failed = null;
        this._moved = false;
        this._editor = editor;
        editor.changed = $eq$delegates$combine(editor.changed, $eq$delegates$bound(this, this.edited));
    }

    _editor!: CodeEditorController;
    _reported!: CodeDiagnostic[];
    _answered!: [any, CodeDiagnostic[]][];
    _items!: CodeDiagnostic[];
    _generation!: number;
    _request!: CancellationTokenSource | null;
    _waiting!: number;
    providers!: any[];
    delay!: TimeSpan;
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;
    _moved!: boolean;

    get items(): CodeDiagnostic[] {
        return this._items;
    }

    get isChecking(): boolean {
        return this._waiting > 0;
    }

    report(problems: CodeDiagnostic[]) {
        this._reported = this.placed(problems);
        this.gather();
    }

    check() {
        return this.ask(false);
    }

    at(position: CodePosition) {
        return $eq$linq$toArray($eq$query.defer(($src) => [...$src].sort(($a, $b) => { { const $k: ($element: typeof $a) => any = ((problem) => (($0) => (({ 'hint': 0, 'information': 1, 'warning': 2, 'error': 3 } as Record<string, number>)[$0] ?? $0))(problem.severity)); const $x = $k($a), $y = $k($b); if ($x < $y) return 1; if ($x > $y) return -1; } { const $k: ($element: typeof $a) => any = ((problem) => problem.range.start.line); const $x = $k($a), $y = $k($b); if ($x < $y) return -1; if ($x > $y) return 1; } { const $k: ($element: typeof $a) => any = ((problem) => problem.range.start.column); const $x = $k($a), $y = $k($b); if ($x < $y) return -1; if ($x > $y) return 1; } return 0; }), $eq$query.where(this._items, (problem) => CodePosition.opLessOrEqual(problem.range.start, position) && CodePosition.opLessOrEqual(position, problem.range.end))));
    }

    next(backward: boolean = false) {
        if (this._items.length === 0) return null;
        let caret = this._editor.caret;
        let next = backward ? (this._items.filter((problem) => CodePosition.opLessThan(problem.range.start, caret)).pop() ?? null) ?? this._items[this._items.length - 1 | 0] : (this._items.find((problem) => CodePosition.opGreaterThan(problem.range.start, caret)) ?? null) ?? this._items[0];
        this._editor.selection = new CodeRange(next.range.start);
        this._editor.hover.showProblems(next.range.start);
        return next;
    }

    carry(edit: CodeEdit) {
        let shift = new CodeShift(edit);
        this._reported = CodeDiagnostics.carried(this._reported, shift);
        for (let i = 0; i < this._answered.length; i = i + 1 | 0) {
            let [provider, problems] = this._answered[i];
            $eq$collections$listSet(this._answered, i, [provider, CodeDiagnostics.carried(problems, shift)]);
        }
        let items = CodeDiagnostics.carried(this._items, shift);
        if (CodeDiagnostics.same(items, this._items)) return;
        this._items = items;
        this._moved = true;
    }

    reset() {
        this._reported = [];
        $eq$collections$listClear(this._answered);
        if (this._items.length === 0) return;
        this._items = [];
        this._moved = true;
    }

    edited(change: CodeChange) {
        this.gather();
        this.ask(!change.replaced);
    }

    static carried(problems: CodeDiagnostic[], shift: CodeShift) {
        return $eq$linq$toArray($eq$query.select(problems, (problem) => $eq$withPatch(problem, { range: shift.carryProblem(problem.range) })));
    }

    async ask(wait: boolean) {
        let generation = this._generation = this._generation + 1 | 0;
        ProviderRequest$cancel(this._request, this.failed);
        this._request = null;
        if ($eq$collections$count(this.providers) === 0) {
            this.gather();
            return;
        }
        let request = $eq$cancellation$source();
        this._request = request;
        if (wait && (this.delay.compareTo($eq$time$timeSpan.zero) > 0)) {
            this._waiting = this._waiting + 1 | 0;
            let waited = true;
            try {
                await $eq$task$delay(this.delay, request.token);
            } catch ($e: any) {
                if ($eq$exceptions$is($e, 'System.OperationCanceledException')) {
                    waited = false;
                } else {
                    throw $e;
                }
            }
            UiThread$run(() => {
                this._waiting = this._waiting - 1 | 0;
                if (waited && generation === this._generation) this.askEvery(generation, request.token);
            });
            return;
        }
        this.askEvery(generation, request.token);
    }

    askEvery(generation: number, cancellation: CancellationToken) {
        let document = this._editor.document;
        for (const provider of $eq$collections$listWalk(this.providers.slice())) this.askOne(provider, document, generation, cancellation);
    }

    async askOne(provider: any, document: CodeDocument, generation: number, cancellation: CancellationToken) {
        this._waiting = this._waiting + 1 | 0;
        let answer: any = null;
        let failure: Error | null = null;
        try {
            answer = await provider.diagnoseAsync(document, cancellation);
        } catch ($e: any) {
            let error = $e;
            if ($eq$exceptions$is($e, 'System.OperationCanceledException') && $eq$exceptions$filter(() => cancellation.isCancellationRequested)) {} else {
                failure = error;
            }
        }
        UiThread$run(() => {
            this._waiting = this._waiting - 1 | 0;
            if (!(failure == null)) {
                this.failed?.(failure);
                return;
            }
            if (answer == null || generation !== this._generation) return;
            let problems = this.placed(answer);
            let at = -1;
            for (let i = 0; i < this._answered.length; i = i + 1 | 0) if ((this._answered[i][0] === provider)) at = i;
            if (at >= 0) $eq$collections$listSet(this._answered, at, [provider, problems]); else $eq$collections$listAdd(this._answered, [provider, problems]);
            this.gather();
        });
    }

    placed(problems: CodeDiagnostic[]) {
        let document = this._editor.document;
        return $eq$linq$toArray($eq$query.select(problems, (problem) => $eq$withPatch(problem, { range: new CodeRange(document.clamp(problem.range.start), document.clamp(problem.range.end)) })));
    }

    gather() {
        for (let i = this._answered.length - 1 | 0; i >= 0; i = i - 1 | 0) {
            let provider = this._answered[i][0];
            if (!$eq$query.any(this.providers, (held) => (held === provider))) $eq$collections$listRemoveAt(this._answered, i);
        }
        let items = $eq$linq$toArray($eq$query.defer(($src) => [...$src].sort(($a, $b) => { { const $k: ($element: typeof $a) => any = ((problem) => problem.range.start.line); const $x = $k($a), $y = $k($b); if ($x < $y) return -1; if ($x > $y) return 1; } { const $k: ($element: typeof $a) => any = ((problem) => problem.range.start.column); const $x = $k($a), $y = $k($b); if ($x < $y) return -1; if ($x > $y) return 1; } { const $k: ($element: typeof $a) => any = ((problem) => (($0) => (({ 'hint': 0, 'information': 1, 'warning': 2, 'error': 3 } as Record<string, number>)[$0] ?? $0))(problem.severity)); const $x = $k($a), $y = $k($b); if ($x < $y) return 1; if ($x > $y) return -1; } { const $k: ($element: typeof $a) => any = ((problem) => problem.range.end.line); const $x = $k($a), $y = $k($b); if ($x < $y) return -1; if ($x > $y) return 1; } { const $k: ($element: typeof $a) => any = ((problem) => problem.range.end.column); const $x = $k($a), $y = $k($b); if ($x < $y) return -1; if ($x > $y) return 1; } return 0; }), $eq$query.concat(this._reported, $eq$query.selectMany(this._answered, (entry) => entry[1]))));
        if (CodeDiagnostics.same(items, this._items) && !this._moved) return;
        this._items = items;
        this._moved = false;
        this.changed?.();
    }

    static same(one: CodeDiagnostic[], other: CodeDiagnostic[]) {
        if (one.length !== other.length) return false;
        for (let i = 0; i < one.length; i = i + 1 | 0) if (!$eq$equalsInstance(one[i], other[i])) return false;
        return true;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeDiagnostics';
    }
}

