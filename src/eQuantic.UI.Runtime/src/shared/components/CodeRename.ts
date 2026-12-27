import { $eq, CancellationToken } from "../runtime-exports";
import { CodeDocumentEdit } from "./CodeDocumentEdit";
import { CodeEditorController } from "./CodeEditorController";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeRenameEdits } from "./CodeRenameEdits";
import { CodeRenameRefusal } from "./CodeRenameRefusal";
import { CodeRenameTarget } from "./CodeRenameTarget";
import { CodeTextEdit } from "./CodeTextEdit";
import { ProviderQuestion } from "./ProviderQuestion";

export class CodeRename {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._at = CodePosition.$zero();
        this._range = null;
        this._by = 0;
        this._text = '';
        this._focused = false;
        this._held = false;
        this._question = null!;
        this._refused = null;
        this.providers = [];
        this.hasField = false;
        this.isOpen = false;
        this.name = '';
        this.refusal = null;
        this.changed = null;
        this.opened = null;
        this.failed = null;
        this._editor = editor;
        this._question = new ProviderQuestion((error) => this.failed?.(error));
        editor.changed = $eq.delegates.combine(editor.changed, (_) => this.moved(true));
        editor.selectionChanged = $eq.delegates.combine(editor.selectionChanged, (_) => this.moved(false));
    }

    _editor!: CodeEditorController;
    _at!: CodePosition;
    _range!: CodeRange | null;
    _by!: number;
    _text!: string;
    _focused!: boolean;
    _held!: boolean;
    _question!: ProviderQuestion;
    _refused!: string | null;
    providers!: any[];
    hasField!: boolean;
    isOpen!: boolean;
    name!: string;
    refusal!: CodeRenameRefusal | null;
    changed!: (() => void) | null;
    opened!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;

    get range(): CodeRange | null {
        return this._range;
    }

    get text(): string {
        return this._text;
    }

    set text(value: string) {
        if (value === this._text) return;
        this._text = value;
        this.changed?.();
    }

    get canStart(): boolean {
        return this.hasField && !this._editor.readOnly && $eq.collections.count(this.providers) > 0;
    }

    start() {
        if (!this.canStart) return false;
        this.end();
        this.unsay();
        this._editor.goTo.dismiss();
        if (!(this._editor.composition == null)) this._editor.setComposition('');
        this._at = this._editor.selection.focus;
        this._question.start($eq.time.timeSpan.zero, $eq.delegates.bound(this, this.prepare));
        return true;
    }

    accept() {
        if (!this.isOpen) return false;
        if (this._editor.readOnly || this._text === this.name || (!$eq.text.hasNonWhiteSpace(this._text))) return this.close();
        this.isOpen = false;
        this._editor.focusNode.requestFocus();
        let name = this._text;
        this._question.start($eq.time.timeSpan.zero, (number: number) => {
            this.changed?.();
            this.rename(number, name);
        });
        return true;
    }

    close() {
        if (!this.isOpen) return false;
        this.end();
        this._editor.focusNode.requestFocus();
        return true;
    }

    dismiss() {
        if (this.isOpen || this._range == null && this._question.isOut) this.end();
    }

    fieldFocusChanged(focused: boolean) {
        this._focused = focused;
        if (focused) this._held = true;
    }

    codeFocusChanged(focused: boolean) {
        if (focused ? this.isOpen && this._held : !this.isOpen) this.dismiss();
    }

    unsay() {
        if (this.refusal == null) return false;
        this.refusal = null;
        this.changed?.();
        return true;
    }

    moved(edited: boolean) {
        this.unsay();
        if (!this.isOpen && !this._question.isOut) return;
        let selection = this._editor.selection;
        let name: any; 
        if (!edited && (name = this._range) != null && CodePosition.opLessOrEqual(name.start, selection.start) && CodePosition.opLessOrEqual(selection.end, name.end)) return;
        if (!this._focused || !this.close()) this.end();
    }

    end() {
        this._question.drop();
        this._range = null;
        if (!this.isOpen) return;
        this.isOpen = false;
        this.changed?.();
    }

    refuse(reason: string | null) {
        this._question.over();
        this.end();
        this.refusal = new CodeRenameRefusal(this._editor.selection.focus, reason);
        this.changed?.();
    }

    prepare(number: number) {
        return this.ask(number, 0, (provider, cancellation) => provider.prepareAsync(this._editor.document, this._at, cancellation), (target) => target.refusal, $eq.delegates.bound(this, this.place));
    }

    place(target: CodeRenameTarget | null, by: number) {
        if (!(target == null)) this.open(target.range, target.name, by); else { let word: any; if (this._refused == null && (word = this._editor.document.nameAt(this._at)) != null) this.open(word, null, 0); else this.refuse(this._refused); }
    }

    ask<T>(number: number, first: number, ask: (arg1: any, arg2: CancellationToken) => T | null, refusal: (value: T) => string | null, answered: (arg1: T | null, arg2: number) => void) {
        this._refused = null;
        this._question.first(number, [...this.providers], ask, answered, (answer) => {
            let reason = refusal(answer);
            this._refused = CodeRename.said(this._refused, reason);
            return reason == null;
        }, first);
    }

    open(range: CodeRange, name: string | null, by: number) {
        let document = this._editor.document;
        let held = new CodeRange(document.clamp(range.start), document.clamp(range.end));
        this._editor.leaveCode();
        this._question.over();
        this._range = held;
        this._by = by;
        this.name = name ?? document.textIn(held);
        this._text = this.name;
        this._held = this._focused;
        this.isOpen = true;
        this.changed?.();
        this.opened?.();
    }

    rename(number: number, name: string) {
        return this.ask(number, this._by, (provider, cancellation) => provider.renameAsync(this._editor.document, this._at, name, cancellation), (edits) => edits.refusal, (edits, _: number) => {
            if (!(edits == null)) this.write(edits); else this.refuse(this._refused);
        });
    }

    write(edits: CodeRenameEdits) {
        let here: CodeTextEdit[] = [];
        let elsewhere: CodeDocumentEdit[] = [];
        for (const document of $eq.collections.sequenceWalk(edits.documents)) {
            if (document.document == null) $eq.collections.addRange(here, document.edits); else if ($eq.collections.count(document.edits) > 0) $eq.collections.listAdd(elsewhere, document);
        }
        let ordered: any; 
        if (!((ordered = CodeTextEdit.inOrder(here, this._editor.document)) != null)) {
            this.refuse(null);
            this.failed?.($eq.exceptions.create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A rename answered edits that overlap, or that stand outside the document.'));
            return;
        }
        this._question.over();
        this.end();
        if (this._editor.readOnly) return;
        this._editor.rewrite(ordered);
        this.changed?.();
        if (elsewhere.length > 0) this._editor.requestEdits(elsewhere);
    }

    static said(before: string | null, reason: string | null) {
        if (reason == null) return before;
        return (before != null && before.length > 0) ? before + '\n' + reason : reason;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeRename';
    }
}

