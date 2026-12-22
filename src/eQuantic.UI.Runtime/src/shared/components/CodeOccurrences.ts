import { $eq, CancellationToken, CancellationTokenSource, TimeSpan } from "../runtime-exports";
import { CodeChange } from "./CodeChange";
import { CodeDocument } from "./CodeDocument";
import { CodeEditorController } from "./CodeEditorController";
import { CodeOccurrence } from "./CodeOccurrence";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeWordOccurrenceProvider } from "./CodeWordOccurrenceProvider";
import { ProviderRequest$cancel } from "./ProviderRequest$cancel";
import { UiThread$run } from "./UiThread$run";

export class CodeOccurrences {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._text = new CodeWordOccurrenceProvider();
        this._items = [];
        this._name = null;
        this._seen = null!;
        this._enabled = false;
        this._generation = 0;
        this._request = null;
        this.providers = [];
        this.delay = $eq.time.timeSpan.fromMilliseconds(50n);
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        this._seen = editor.document;
        editor.changed = $eq.delegates.combine(editor.changed, $eq.delegates.bound(this, this.edited));
        editor.selectionChanged = $eq.delegates.combine(editor.selectionChanged, $eq.delegates.bound(this, this.selected));
    }

    _editor!: CodeEditorController;
    _text!: CodeWordOccurrenceProvider;
    _items!: CodeOccurrence[];
    _name!: CodeRange | null;
    _seen!: CodeDocument;
    _enabled!: boolean;
    _generation!: number;
    _request!: CancellationTokenSource | null;
    providers!: any[];
    delay!: TimeSpan;
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;

    get enabled(): boolean {
        return this._enabled;
    }

    set enabled(value: boolean) {
        if (this._enabled === value) return;
        this._enabled = value;
        if (!value) this.drop();
    }

    get items(): CodeOccurrence[] {
        return this._items;
    }

    check() {
        let name: any; 
        if ((name = this._name) != null) this.ask(name, false);
    }

    edited(change: CodeChange) {
        if (change.replaced) this._seen = this._editor.document;
        this.drop();
    }

    selected(selection: CodeRange) {
        let written = this._editor.document !== this._seen;
        this._seen = this._editor.document;
        if (!this._enabled) return;
        let name: any; 
        if (written || !((name = this.nameOf(selection)) != null)) {
            this.drop();
            return;
        }
        let asked: any; 
        if ((asked = this._name) != null && $eq.equals(asked, name) || this.isShown(name)) return;
        this.drop();
        this.ask(name, true);
    }

    nameOf(selection: CodeRange) {
        let name: any; 
        return (name = this._editor.document.nameAt(selection.start)) != null && CodePosition.opLessOrEqual(name.start, selection.start) && CodePosition.opLessOrEqual(selection.end, name.end) ? name : null;
    }

    isShown(name: CodeRange) {
        for (const item of $eq.collections.sequenceWalk(this._items)) if (CodePosition.opLessOrEqual(item.range.start, name.start) && CodePosition.opLessOrEqual(name.end, item.range.end)) return true;
        return false;
    }

    drop() {
        this._generation = this._generation + 1 | 0;
        ProviderRequest$cancel(this._request, this.failed);
        this._request = null;
        this._name = null;
        this.show([]);
    }

    show(items: CodeOccurrence[]) {
        if ($eq.collections.count(items) === 0 && $eq.collections.count(this._items) === 0) return;
        this._items = items;
        this.changed?.();
    }

    async ask(name: CodeRange, wait: boolean) {
        let generation = this._generation = this._generation + 1 | 0;
        ProviderRequest$cancel(this._request, this.failed);
        let request = $eq.cancellation.source();
        this._request = request;
        this._name = name;
        if (wait && (this.delay.compareTo($eq.time.timeSpan.zero) > 0)) {
            try {
                await $eq.task.delay(this.delay, request.token);
            } catch ($e: any) {
                if ($eq.exceptions.is($e, 'System.OperationCanceledException')) {
                    return;
                } else {
                    throw $e;
                }
            }
        }
        UiThread$run(() => {
            if (generation !== this._generation) return;
            this.askOne([...this.providers, this._text], 0, name, generation, request.token);
        });
    }

    async askOne(providers: any[], at: number, name: CodeRange, generation: number, cancellation: CancellationToken) {
        let document = this._editor.document;
        let answer: any = null;
        try {
            answer = await $eq.collections.item(providers, at).occurrencesAsync(document, name.start, cancellation);
        } catch ($e: any) {
            let error = $e;
            if ($eq.exceptions.is($e, 'System.OperationCanceledException') && $eq.exceptions.filter(() => cancellation.isCancellationRequested)) {
                return;
            } else {
                UiThread$run(() => this.failed?.(error));
            }
        }
        UiThread$run(() => {
            if (generation !== this._generation) return;
            if (answer == null && (at + 1 | 0) < $eq.collections.count(providers)) {
                this.askOne(providers, at + 1 | 0, name, generation, cancellation);
                return;
            }
            this._request = null;
            this.show(CodeOccurrences.inOrder(answer ?? [], document));
        });
    }

    static inOrder(answer: CodeOccurrence[], document: CodeDocument) {
        let sorted: CodeOccurrence[] = $eq.collections.listCopy(answer);
        $eq.collections.listSortBy(sorted, (a, b) => {
            let start = a.range.start.compareTo(b.range.start);
            if (start !== 0) return start;
            let end = a.range.end.compareTo(b.range.end);
            return end !== 0 ? end : Math.sign((($0) => (({ 'text': 0, 'read': 1, 'write': 2 } as Record<string, number>)[$0] ?? $0))(b.kind) - (($0) => (({ 'text': 0, 'read': 1, 'write': 2 } as Record<string, number>)[$0] ?? $0))(a.kind));
        }, 'System.Comparison`1[eQuantic.UI.Code.CodeOccurrence]');
        let ordered: CodeOccurrence[] = [];
        for (const item of $eq.collections.listWalk(sorted)) {
            let range = item.range;
            if (range.isEmpty || !$eq.equals(document.clamp(range.start), range.start) || !$eq.equals(document.clamp(range.end), range.end)) continue;
            if (ordered.length > 0 && CodePosition.opLessThan(range.start, ordered[ordered.length - 1].range.end)) continue;
            $eq.collections.listAdd(ordered, item);
        }
        return ordered;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeOccurrences';
    }
}

