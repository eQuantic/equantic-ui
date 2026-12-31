import { $CodeActionTriggerValue } from "../runtime-exports";
import { CodeAction } from "./CodeAction";
import { CodeActionOffer } from "./CodeActionOffer";
import { CodeActionRequest } from "./CodeActionRequest";
import { CodeEditorController } from "./CodeEditorController";
import { CodeEditSet } from "./CodeEditSet";
import { CodeKeymap } from "./CodeKeymap";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { ProviderQuestion } from "./ProviderQuestion";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { timeSpan as $eq$time$timeSpan, TimeSpan } from "../../utils/datetime";
import { boundDelegate as $eq$delegates$bound, combineDelegate as $eq$delegates$combine } from "../../utils/delegates";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { toArray as $eq$linq$toArray } from "../../utils/linq";
import { order as $eq$collections$order } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { abs as $eq$num$abs } from "../../utils/overflow";
import * as $eq$query from "../../utils/query";

export class CodeActions {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._offers = [];
        this._items = [];
        this._line = 0;
        this._enabled = false;
        this._focused = false;
        this._invoked = false;
        this._question = null!;
        this._completing = null!;
        this.providers = [];
        this.delay = $eq$time$timeSpan.fromMilliseconds(250n);
        this.isOpen = false;
        this.isDrawn = true;
        this.selected = -1;
        this.nothingAt = null;
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        this._question = new ProviderQuestion((error) => this.failed?.(error));
        this._completing = new ProviderQuestion((error) => this.failed?.(error));
        editor.changed = $eq$delegates$combine(editor.changed, (_) => this.edited());
        editor.selectionChanged = $eq$delegates$combine(editor.selectionChanged, (_) => this.moved());
        editor.diagnostics.changed = $eq$delegates$combine(editor.diagnostics.changed, $eq$delegates$bound(this, this.askSoon));
    }

    _editor!: CodeEditorController;
    _offers!: CodeActionOffer[];
    _items!: CodeAction[];
    _line!: number;
    _enabled!: boolean;
    _focused!: boolean;
    _invoked!: boolean;
    _question!: ProviderQuestion;
    _completing!: ProviderQuestion;
    providers!: any[];
    delay!: TimeSpan;
    isOpen!: boolean;
    isDrawn!: boolean;
    selected!: number;
    nothingAt!: CodePosition | null;
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;

    get enabled(): boolean {
        return this._enabled;
    }

    set enabled(value: boolean) {
        let changed = this._enabled !== value;
        this._enabled = value;
        if (changed) this.check();
    }

    get items(): CodeAction[] {
        return this._items;
    }

    get isOffering(): boolean {
        return $eq$query.any(this._items, (action) => action.disabledReason == null);
    }

    get takesKeys(): boolean {
        return this.isOpen && this.isDrawn;
    }

    get canShow(): boolean {
        return this._enabled && !this._editor.readOnly && $eq$collections$count(this.providers) > 0;
    }

    show() {
        if (!this.canShow) return false;
        this.hide();
        this.unsay();
        this._editor.goTo.dismiss();
        this._editor.completion.dismiss();
        this._editor.hover.dismiss();
        if (!(this._editor.composition == null)) this._editor.setComposition('');
        this.ask('invoked', $eq$time$timeSpan.zero);
        return true;
    }

    open() {
        if (!this.canShow || $eq$collections$count(this._items) === 0) return false;
        this.forget();
        this.list();
        return true;
    }

    move(delta: number) {
        if (!this.isOpen) return false;
        let step = delta < 0 ? -1 : 1;
        let left = $eq$num$abs(delta, 32);
        for (let at = this.selected + step | 0; left > 0 && at >= 0 && at < $eq$collections$count(this._items); at = at + step | 0) {
            if (!($eq$collections$item(this._items, at).disabledReason == null)) continue;
            this.selected = at;
            left = left - 1 | 0;
        }
        this.changed?.();
        return true;
    }

    select(index: number) {
        if (!this.isOpen || index < 0 || index >= $eq$collections$count(this._items) || !($eq$collections$item(this._items, index).disabledReason == null)) return false;
        this.selected = index;
        this.changed?.();
        return true;
    }

    accept() {
        if (!this.isOpen || this.selected < 0 || this._editor.readOnly) return false;
        let chosen = $eq$collections$item(this._offers, this.selected);
        this.offer([]);
        if ($eq$collections$count(chosen.action.edits) > 0 || !(chosen.action.run == null)) this.apply(chosen.action); else this.complete(chosen);
        return true;
    }

    close() {
        if (!this.hide()) return false;
        this.askSoon();
        return true;
    }

    hide() {
        if (!this.isOpen) return false;
        this.isOpen = false;
        this.selected = -1;
        this.changed?.();
        return true;
    }

    check() {
        this.dismiss();
        this.askSoon();
    }

    leave() {
        this.close();
        if (!this._invoked) return;
        this.forget();
        this.askSoon();
    }

    key(key: string, modifiers: number) {
        if (CodeKeymap.isModifierKey(key)) return false;
        if (this.takesKeys && modifiers === 0) {
            switch (key) {
                case 'ArrowDown':
                    return this.move(1);
                case 'ArrowUp':
                    return this.move(-1);
                case 'Escape':
                    return this.close();
                case 'Enter':
                    this.accept();
                    return true;
            }
        }
        this.leave();
        return false;
    }

    unsay() {
        if (this.nothingAt == null) return false;
        this.nothingAt = null;
        this.changed?.();
        return true;
    }

    codeFocusChanged(focused: boolean) {
        this._focused = focused;
        if (focused) this.askSoon(); else this.dismiss();
    }

    dismiss() {
        this.forget();
        this.offer([]);
    }

    edited() {
        this._completing.drop();
        this.unsay();
        this.dismiss();
        this.askSoon();
    }

    moved() {
        this.unsay();
        this.hide();
        this.forget();
        if (this._editor.caret.line !== this._line) this.offer([]);
        this.askSoon();
    }

    forget() {
        this._question.drop();
        this._invoked = false;
    }

    askSoon() {
        if (!this.canShow || !this._focused || this.isOpen || this._invoked) return;
        this.ask('automatic', this.delay);
    }

    ask(trigger: $CodeActionTriggerValue, pause: TimeSpan) {
        this._invoked = trigger === 'invoked';
        this._question.start(pause, (number: number) => {
            let selection = this._editor.selection;
            let range = new CodeRange(selection.start, selection.end);
            let asked = new CodeActionRequest(this._editor.document, range, this._editor.diagnostics.over(range), trigger);
            let providers = [...this.providers];
            this._question.every(number, providers, (provider, cancellation) => provider.actionsAsync(asked, cancellation)!, (answers) => this.answered(trigger, providers, answers));
        });
    }

    answered(trigger: $CodeActionTriggerValue, providers: any[], answers: (CodeAction[] | null)[]) {
        this._question.over();
        this._invoked = false;
        let offers: CodeActionOffer[] = [];
        for (let i = 0; i < $eq$collections$count(providers); i = i + 1 | 0) for (const action of $eq$collections$sequenceWalk($eq$collections$item(answers, i) ?? [])) $eq$collections$listAdd(offers, new CodeActionOffer(action, $eq$collections$item(providers, i)));
        this.offer($eq$linq$toArray($eq$query.thenBy($eq$query.thenBy($eq$query.orderBy(offers, (offer) => offer.action.kind === 'quickFix' ? 0 : 1, $eq$collections$order('value', 'comparable')), (offer) => offer.action.isPreferred ? 0 : 1, $eq$collections$order('value', 'comparable')), (offer) => (($0) => (({ 'quickFix': 0, 'extract': 1, 'inline': 2, 'rewrite': 3, 'move': 4, 'surround': 5, 'source': 6, 'other': 7 } as Record<string, number>)[$0] ?? $0))(offer.action.kind), $eq$collections$order('value', 'comparable'))));
        if (trigger !== 'invoked') return;
        if (offers.length > 0) this.list(); else {
            this.nothingAt = this._editor.caret;
            this.changed?.();
        }
    }

    offer(offers: CodeActionOffer[]) {
        this._line = this._editor.caret.line;
        if ($eq$collections$count(offers) === 0 && $eq$collections$count(this._offers) === 0) return;
        this._offers = offers;
        this._items = $eq$linq$toArray($eq$query.select(offers, (offer) => offer.action));
        this.isOpen = false;
        this.selected = -1;
        this.changed?.();
    }

    list() {
        this._editor.completion.dismiss();
        this._editor.hover.dismiss();
        this.isOpen = true;
        this.isDrawn = true;
        this.selected = -1;
        for (let i = 0; i < $eq$collections$count(this._items) && this.selected < 0; i = i + 1 | 0) if ($eq$collections$item(this._items, i).disabledReason == null) this.selected = i;
        this.changed?.();
    }

    complete(chosen: CodeActionOffer) {
        return this._completing.start($eq$time$timeSpan.zero, (number: number) => this._completing.first(number, [chosen.provider], (provider, cancellation) => provider.resolveActionAsync(chosen.action, cancellation)!, (action, _: number) => {
            this._completing.over();
            if (!(action == null)) this.apply(action); else this.askSoon();
        }));
    }

    apply(action: CodeAction) {
        let document = this._editor.document;
        this.perform(action);
        if ((this._editor.document === document)) this.askSoon();
    }

    perform(action: CodeAction) {
        let edits: any; 
        if (!((edits = CodeEditSet.of(action.edits, this._editor.document)) != null)) {
            this.failed?.($eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A code action answered edits that overlap, or that stand outside the document.'));
            return;
        }
        if (!this._editor.write(edits, () => this.changed?.())) return;
        try {
            action.run?.();
        } catch (error: any) {
            this.failed?.(error);
        }
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeActions';
    }
}

