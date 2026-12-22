import { $CodeActionTriggerValue, $eq, CancellationToken, CancellationTokenSource, TimeSpan } from "../runtime-exports";
import { CodeAction } from "./CodeAction";
import { CodeActionOffer } from "./CodeActionOffer";
import { CodeActionRequest } from "./CodeActionRequest";
import { CodeEditorController } from "./CodeEditorController";
import { CodeEditSet } from "./CodeEditSet";
import { CodeKeymap } from "./CodeKeymap";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { ProviderRequest$cancel } from "./ProviderRequest$cancel";
import { UiThread$run } from "./UiThread$run";

export class CodeActions {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._offers = [];
        this._items = [];
        this._line = 0;
        this._enabled = false;
        this._focused = false;
        this._invoked = false;
        this._generation = 0;
        this._request = null;
        this._completing = null;
        this.providers = [];
        this.delay = $eq.time.timeSpan.fromMilliseconds(250n);
        this.isOpen = false;
        this.selected = -1;
        this.nothingAt = null;
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        editor.changed = $eq.delegates.combine(editor.changed, (_) => this.edited());
        editor.selectionChanged = $eq.delegates.combine(editor.selectionChanged, (_) => this.moved());
        editor.diagnostics.changed = $eq.delegates.combine(editor.diagnostics.changed, $eq.delegates.bound(this, this.askSoon));
    }

    _editor!: CodeEditorController;
    _offers!: CodeActionOffer[];
    _items!: CodeAction[];
    _line!: number;
    _enabled!: boolean;
    _focused!: boolean;
    _invoked!: boolean;
    _generation!: number;
    _request!: CancellationTokenSource | null;
    _completing!: CancellationTokenSource | null;
    providers!: any[];
    delay!: TimeSpan;
    isOpen!: boolean;
    selected!: number;
    nothingAt!: CodePosition | null;
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;

    get enabled(): boolean {
        return this._enabled;
    }

    set enabled(value: boolean) {
        if (this._enabled === value) return;
        this._enabled = value;
        if (value) this.askSoon(); else this.dismiss();
    }

    get items(): CodeAction[] {
        return this._items;
    }

    get isOffering(): boolean {
        return $eq.query.any(this._items, (action) => action.disabledReason == null);
    }

    get canShow(): boolean {
        return this._enabled && !this._editor.readOnly && $eq.collections.count(this.providers) > 0;
    }

    show() {
        if (!this.canShow) return false;
        this.close();
        this.unsay();
        this._editor.goTo.dismiss();
        this._editor.completion.dismiss();
        this._editor.hover.dismiss();
        if (!(this._editor.composition == null)) this._editor.setComposition('');
        this.ask('invoked', false);
        return true;
    }

    open() {
        if (!this.canShow || $eq.collections.count(this._items) === 0) return false;
        this.forget();
        this.list();
        return true;
    }

    move(delta: number) {
        if (!this.isOpen) return false;
        let step = delta < 0 ? -1 : 1;
        let left = $eq.num.abs(delta, 32);
        for (let at = this.selected + step | 0; left > 0 && at >= 0 && at < $eq.collections.count(this._items); at = at + step | 0) {
            if (!($eq.collections.item(this._items, at).disabledReason == null)) continue;
            this.selected = at;
            left = left - 1 | 0;
        }
        this.changed?.();
        return true;
    }

    select(index: number) {
        if (!this.isOpen || index < 0 || index >= $eq.collections.count(this._items) || !($eq.collections.item(this._items, index).disabledReason == null)) return false;
        this.selected = index;
        this.changed?.();
        return true;
    }

    accept() {
        if (!this.isOpen || this.selected < 0 || this._editor.readOnly) return false;
        let chosen = $eq.collections.item(this._offers, this.selected);
        this.offer([]);
        if ($eq.collections.count(chosen.action.edits) > 0 || !(chosen.action.run == null)) this.apply(chosen.action); else {
            let request = $eq.cancellation.source();
            this._completing = request;
            this.complete(chosen, request);
        }
        return true;
    }

    close() {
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
        if (this.isOpen && modifiers === 0) {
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
        ProviderRequest$cancel(this._completing, this.failed);
        this._completing = null;
        this.unsay();
        this.dismiss();
        this.askSoon();
    }

    moved() {
        this.unsay();
        this.close();
        this.forget();
        if (this._editor.caret.line !== this._line) this.offer([]);
        this.askSoon();
    }

    forget() {
        this._generation = this._generation + 1 | 0;
        ProviderRequest$cancel(this._request, this.failed);
        this._request = null;
        this._invoked = false;
    }

    askSoon() {
        if (!this.canShow || !this._focused || this.isOpen || this._invoked) return;
        this.ask('automatic', true);
    }

    async ask(trigger: $CodeActionTriggerValue, wait: boolean) {
        this.forget();
        let generation = this._generation;
        let request = $eq.cancellation.source();
        this._request = request;
        this._invoked = trigger === 'invoked';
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
            if (generation === this._generation) this.askEvery(trigger, generation, request.token);
        });
    }

    askEvery(trigger: $CodeActionTriggerValue, generation: number, cancellation: CancellationToken) {
        let selection = this._editor.selection;
        let range = new CodeRange(selection.start, selection.end);
        let asked = new CodeActionRequest(this._editor.document, range, this._editor.diagnostics.over(range), trigger);
        let providers = [...this.providers];
        let answers: any[] = [];
        for (let i = 0; i < providers.length; i = i + 1 | 0) $eq.collections.listAdd(answers, []);
        let owed = providers.length;
        if (owed === 0) this.answered(trigger, providers, answers);
        for (let i = 0; i < providers.length; i = i + 1 | 0) {
            let at = i;
            this.askOne(providers[at], asked, cancellation, (answer) => {
                if (generation !== this._generation) return;
                $eq.collections.listSet(answers, at, answer);
                owed = owed - 1 | 0;
                if (owed === 0) this.answered(trigger, providers, answers);
            });
        }
    }

    async askOne(provider: any, asked: CodeActionRequest, cancellation: CancellationToken, answered: (value: CodeAction[]) => void) {
        let answer: CodeAction[] = [];
        try {
            answer = await provider.actionsAsync(asked, cancellation);
        } catch ($e: any) {
            let error = $e;
            if ($eq.exceptions.is($e, 'System.OperationCanceledException') && $eq.exceptions.filter(() => cancellation.isCancellationRequested)) {
                return;
            } else {
                UiThread$run(() => this.failed?.(error));
            }
        }
        UiThread$run(() => answered(answer));
    }

    answered(trigger: $CodeActionTriggerValue, providers: any[], answers: CodeAction[][]) {
        this._request = null;
        this._invoked = false;
        let offers: CodeActionOffer[] = [];
        for (let i = 0; i < $eq.collections.count(providers); i = i + 1 | 0) for (const action of $eq.collections.sequenceWalk($eq.collections.item(answers, i))) $eq.collections.listAdd(offers, new CodeActionOffer(action, $eq.collections.item(providers, i)));
        this.offer($eq.linq.toArray($eq.query.defer(($src) => [...$src].sort(($a, $b) => { { const $k: ($element: typeof $a) => any = ((offer) => offer.action.kind === 'quickFix' ? 0 : 1); const $x = $k($a), $y = $k($b); if ($x < $y) return -1; if ($x > $y) return 1; } { const $k: ($element: typeof $a) => any = ((offer) => offer.action.isPreferred ? 0 : 1); const $x = $k($a), $y = $k($b); if ($x < $y) return -1; if ($x > $y) return 1; } { const $k: ($element: typeof $a) => any = ((offer) => (($0) => (({ 'quickFix': 0, 'extract': 1, 'inline': 2, 'rewrite': 3, 'move': 4, 'surround': 5, 'source': 6, 'other': 7 } as Record<string, number>)[$0] ?? $0))(offer.action.kind)); const $x = $k($a), $y = $k($b); if ($x < $y) return -1; if ($x > $y) return 1; } return 0; }), offers)));
        if (trigger !== 'invoked') return;
        if (offers.length > 0) this.list(); else {
            this.nothingAt = this._editor.caret;
            this.changed?.();
        }
    }

    offer(offers: CodeActionOffer[]) {
        this._line = this._editor.caret.line;
        if ($eq.collections.count(offers) === 0 && $eq.collections.count(this._offers) === 0) return;
        this._offers = offers;
        this._items = $eq.linq.toArray($eq.query.select(offers, (offer) => offer.action));
        this.isOpen = false;
        this.selected = -1;
        this.changed?.();
    }

    list() {
        this._editor.completion.dismiss();
        this._editor.hover.dismiss();
        this.isOpen = true;
        this.selected = -1;
        for (let i = 0; i < $eq.collections.count(this._items) && this.selected < 0; i = i + 1 | 0) if ($eq.collections.item(this._items, i).disabledReason == null) this.selected = i;
        this.changed?.();
    }

    async complete(chosen: CodeActionOffer, request: CancellationTokenSource) {
        let action = null;
        try {
            action = await chosen.provider.resolveAsync(chosen.action, request.token);
        } catch ($e: any) {
            let error = $e;
            if ($eq.exceptions.is($e, 'System.OperationCanceledException') && $eq.exceptions.filter(() => request.isCancellationRequested)) {
                return;
            } else {
                UiThread$run(() => this.failed?.(error));
                return;
            }
        }
        UiThread$run(() => {
            if (!(this._completing === request)) return;
            this._completing = null;
            this.apply(action);
        });
    }

    apply(action: CodeAction) {
        let edits: any; 
        if (!((edits = CodeEditSet.of(action.edits, this._editor.document)) != null)) {
            this.failed?.($eq.exceptions.create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A code action answered edits that overlap, or that stand outside the document.'));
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

