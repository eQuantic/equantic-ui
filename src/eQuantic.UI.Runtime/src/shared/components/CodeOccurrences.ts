import { CodeChange } from "./CodeChange";
import { CodeDocument } from "./CodeDocument";
import { CodeEditorController } from "./CodeEditorController";
import { CodeOccurrence } from "./CodeOccurrence";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeWordOccurrenceProvider } from "./CodeWordOccurrenceProvider";
import { ProviderQuestion } from "./ProviderQuestion";
import { count as $eq$collections$count } from "../../utils/collections";
import { timeSpan as $eq$time$timeSpan, TimeSpan } from "../../utils/datetime";
import { boundDelegate as $eq$delegates$bound, combineDelegate as $eq$delegates$combine } from "../../utils/delegates";
import { equals as $eq$equals } from "../../utils/equals";
import { listCopy as $eq$collections$listCopy, listSortBy as $eq$collections$listSortBy } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export class CodeOccurrences {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._text = new CodeWordOccurrenceProvider();
        this._question = null!;
        this._items = [];
        this._name = null;
        this._seen = null!;
        this._enabled = false;
        this.providers = [];
        this.delay = $eq$time$timeSpan.fromMilliseconds(50n);
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        this._question = new ProviderQuestion((error) => this.failed?.(error));
        this._seen = editor.document;
        editor.changed = $eq$delegates$combine(editor.changed, $eq$delegates$bound(this, this.edited));
        editor.selectionChanged = $eq$delegates$combine(editor.selectionChanged, $eq$delegates$bound(this, this.selected));
    }

    _editor!: CodeEditorController;
    _text!: CodeWordOccurrenceProvider;
    _question!: ProviderQuestion;
    _items!: CodeOccurrence[];
    _name!: CodeRange | null;
    _seen!: CodeDocument;
    _enabled!: boolean;
    providers!: any[];
    delay!: TimeSpan;
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;

    get enabled(): boolean {
        return this._enabled;
    }

    set enabled(value: boolean) {
        this._enabled = value;
        if (!value) this.drop();
    }

    get items(): CodeOccurrence[] {
        return this._items;
    }

    check() {
        let name: any; 
        if ((name = this._name) != null) this.ask(name, $eq$time$timeSpan.zero);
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
        if ((asked = this._name) != null && $eq$equals(asked, name) || this.isShown(name)) return;
        this.drop();
        this.ask(name, this.delay);
    }

    nameOf(selection: CodeRange) {
        let name: any; 
        return (name = this._editor.document.nameAt(selection.start)) != null && CodePosition.opLessOrEqual(name.start, selection.start) && CodePosition.opLessOrEqual(selection.end, name.end) ? name : null;
    }

    isShown(name: CodeRange) {
        for (const item of $eq$collections$sequenceWalk(this._items)) if (CodePosition.opLessOrEqual(item.range.start, name.start) && CodePosition.opLessOrEqual(name.end, item.range.end)) return true;
        return false;
    }

    drop() {
        this._question.drop();
        this._name = null;
        this.show([]);
    }

    show(items: CodeOccurrence[]) {
        if ($eq$collections$count(items) === 0 && $eq$collections$count(this._items) === 0) return;
        this._items = items;
        this.changed?.();
    }

    ask(name: CodeRange, pause: TimeSpan) {
        this._name = name;
        this._question.start(pause, (number: number) => {
            let document = this._editor.document;
            this._question.first(number, [...this.providers, this._text], (provider, cancellation) => provider.occurrencesAsync(document, name.start, cancellation), (answer, _: number) => {
                this._question.over();
                this.show(CodeOccurrences.inOrder(answer ?? [], document));
            });
        });
    }

    static inOrder(answer: CodeOccurrence[], document: CodeDocument) {
        let sorted: CodeOccurrence[] = $eq$collections$listCopy(answer);
        $eq$collections$listSortBy(sorted, (a, b) => {
            let place = CodeRange.byPlace(a.range, b.range);
            return place !== 0 ? place : Math.sign((($0) => (({ 'text': 0, 'read': 1, 'write': 2 } as Record<string, number>)[$0] ?? $0))(b.kind) - (($0) => (({ 'text': 0, 'read': 1, 'write': 2 } as Record<string, number>)[$0] ?? $0))(a.kind));
        }, 'System.Comparison`1[eQuantic.UI.Code.CodeOccurrence]');
        let ordered: CodeOccurrence[] = [];
        for (const item of $eq$collections$listWalk(sorted)) {
            let range = item.range;
            if (range.isEmpty || !$eq$equals(document.clamp(range.start), range.start) || !$eq$equals(document.clamp(range.end), range.end)) continue;
            if (ordered.length > 0 && CodePosition.opLessThan(range.start, ordered[ordered.length - 1].range.end)) continue;
            $eq$collections$listAdd(ordered, item);
        }
        return ordered;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeOccurrences';
    }
}

