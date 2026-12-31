import { CodeChange } from "./CodeChange";
import { CodeEditorController } from "./CodeEditorController";
import { CodeSignature } from "./CodeSignature";
import { CodeSignatureContext } from "./CodeSignatureContext";
import { CodeSignatureHelp } from "./CodeSignatureHelp";
import { ProviderQuestion } from "./ProviderQuestion";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { timeSpan as $eq$time$timeSpan, TimeSpan } from "../../utils/datetime";
import { boundDelegate as $eq$delegates$bound, combineDelegate as $eq$delegates$combine } from "../../utils/delegates";
import { listAdd as $eq$collections$listAdd, listSet as $eq$collections$listSet, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { or as $eq$logic$or } from "../../utils/logic";
import { intRem as $eq$num$intRem } from "../../utils/overflow";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeSignatureHelpSession {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._question = null!;
        this._help = null;
        this._signature = 0;
        this._chosen = false;
        this._answers = [];
        this._owed = 0;
        this.providers = [];
        this.delay = $eq$time$timeSpan.fromMilliseconds(120n);
        this.isDrawn = true;
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        this._question = new ProviderQuestion((error) => this.failed?.(error));
        editor.selectionChanged = $eq$delegates$combine(editor.selectionChanged, (_) => this.moved());
        editor.changed = $eq$delegates$combine(editor.changed, $eq$delegates$bound(this, this.edited));
    }

    _editor!: CodeEditorController;
    _question!: ProviderQuestion;
    _help!: CodeSignatureHelp | null;
    _signature!: number;
    _chosen!: boolean;
    _answers!: (CodeSignatureHelp | null)[];
    _owed!: number;
    providers!: any[];
    delay!: TimeSpan;
    isDrawn!: boolean;
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;

    get isOpen(): boolean {
        return !(this._help == null);
    }

    get takesKeys(): boolean {
        return this.isOpen && this.isDrawn;
    }

    get help(): CodeSignatureHelp | null {
        return this._help;
    }

    get activeSignature(): number {
        return this._signature;
    }

    get signature(): CodeSignature | null {
        let help: any; 
        return (help = this._help) != null && this._signature >= 0 && this._signature < $eq$collections$count(help.signatures) ? $eq$collections$item(help.signatures, this._signature) : null;
    }

    get activeParameter(): number {
        let signature: any; 
        return (signature = this.signature) != null ? signature.activeParameter ?? (this._help!).activeParameter : -1;
    }

    invoke() {
        if ($eq$collections$count(this.providers) === 0) return false;
        let $n1: CodeSignatureContext; 
        this.ask(($n1 = new CodeSignatureContext('invoked'), $n1.isRetrigger = this.isOpen, $n1.active = this.shown(), $n1), $eq$time$timeSpan.zero);
        return true;
    }

    dismiss() {
        this._question.drop();
        this._answers = [];
        this._owed = 0;
        if (this._help == null) return false;
        this._help = null;
        this.isDrawn = true;
        this._signature = 0;
        this._chosen = false;
        this.changed?.();
        return true;
    }

    move(delta: number) {
        let help: any; 
        if (!((help = this._help) != null) || $eq$collections$count(help.signatures) < 2) return false;
        let count = $eq$collections$count(help.signatures);
        this._signature = $eq$num$intRem($eq$num$intRem(this._signature + delta | 0, count) + count | 0, count);
        this._chosen = true;
        this.changed?.();
        return true;
    }

    typed(typed: string) {
        if ($eq$collections$count(this.providers) === 0) return;
        let triggered = false;
        let retriggered = false;
        for (const provider of $eq$collections$sequenceWalk(this.providers)) {
            triggered = $eq$logic$or(triggered, provider.signatureTriggerCharacters.includes(typed));
            retriggered = $eq$logic$or(retriggered, provider.signatureRetriggerCharacters.includes(typed));
        }
        if (!triggered && !(retriggered && this.isOpen)) return;
        let $n4: CodeSignatureContext; 
        this.ask(($n4 = new CodeSignatureContext('character'), $n4.character = typed, $n4.isRetrigger = this.isOpen, $n4.active = this.shown(), $n4), $eq$time$timeSpan.zero);
    }

    moved() {
        if (this._help == null && !this._question.isOut) return;
        let $n5: CodeSignatureContext; 
        this.ask(($n5 = new CodeSignatureContext('contentChange'), $n5.isRetrigger = this.isOpen, $n5.active = this.shown(), $n5), this.delay);
    }

    edited(change: CodeChange) {
        if (change.replaced) this.dismiss();
    }

    shown() {
        let help: any; 
        return (help = this._help) != null ? $eq$withPatch(help, { activeSignature: this._signature }) : null;
    }

    ask(context: CodeSignatureContext, pause: TimeSpan) {
        return this._question.start(pause, (number: number) => this.askEvery(number, context));
    }

    askEvery(number: number, context: CodeSignatureContext) {
        let document = this._editor.document;
        let position = this._editor.caret;
        let providers = this.providers.slice();
        if (providers.length === 0) {
            this._answers = [];
            this._owed = 0;
            this.apply();
            return;
        }
        this._answers = [];
        for (const _ of $eq$collections$listWalk(providers)) $eq$collections$listAdd(this._answers, null);
        this._owed = providers.length;
        this._question.each(number, providers, (provider, cancellation) => provider.signatureHelpAsync(document, position, context, cancellation), (slot: number, answer) => {
            $eq$collections$listSet(this._answers, slot, (answer != null && answer.signatures != null && $eq$collections$count(answer.signatures) > 0) ? answer : null);
            this._owed = this._owed - 1 | 0;
            this.apply();
        });
    }

    apply() {
        let first: CodeSignatureHelp | null = null;
        for (const answer of $eq$collections$listWalk(this._answers)) {
            if (answer == null) continue;
            first = answer;
            break;
        }
        if (first == null) {
            if (this._owed > 0) return;
            this._question.over();
            if (this._help == null) return;
            this._help = null;
            this._signature = 0;
            this._chosen = false;
            this.changed?.();
            return;
        }
        if (this._owed === 0) this._question.over();
        let shown: any; 
        let keep = this._chosen && (shown = this._help) != null && $eq$collections$count(shown.signatures) === $eq$collections$count(first.signatures);
        if (!keep) {
            this._signature = Math.max(0, Math.min($eq$collections$count(first.signatures) - 1 | 0, first.activeSignature));
            this._chosen = false;
        }
        this._help = first;
        this.changed?.();
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeSignatureHelpSession';
    }
}

