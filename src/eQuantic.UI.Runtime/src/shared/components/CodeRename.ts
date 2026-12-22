import { $eq, CancellationToken, CancellationTokenSource } from "../runtime-exports";
import { CodeDocumentEdit } from "./CodeDocumentEdit";
import { CodeEditorController } from "./CodeEditorController";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeRenameEdits } from "./CodeRenameEdits";
import { CodeRenameRefusal } from "./CodeRenameRefusal";
import { CodeRenameTarget } from "./CodeRenameTarget";
import { CodeTextEdit } from "./CodeTextEdit";
import { ProviderRequest$cancel } from "./ProviderRequest$cancel";
import { UiThread$run } from "./UiThread$run";

export class CodeRename {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._at = CodePosition.$zero();
        this._range = null;
        this._by = 0;
        this._text = '';
        this._held = false;
        this._generation = 0;
        this._request = null;
        this.providers = [];
        this.hasField = false;
        this.isOpen = false;
        this.name = '';
        this.refusal = null;
        this.changed = null;
        this.opened = null;
        this.failed = null;
        this._editor = editor;
        editor.changed = $eq.delegates.combine(editor.changed, (_) => this.moved(true));
        editor.selectionChanged = $eq.delegates.combine(editor.selectionChanged, (_) => this.moved(false));
    }

    _editor!: CodeEditorController;
    _at!: CodePosition;
    _range!: CodeRange | null;
    _by!: number;
    _text!: string;
    _held!: boolean;
    _generation!: number;
    _request!: CancellationTokenSource | null;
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
        let request = $eq.cancellation.source();
        this._request = request;
        this.prepare([...this.providers], 0, null, this._generation, request.token);
        return true;
    }

    accept() {
        if (!this.isOpen) return false;
        if (this._editor.readOnly || this._text === this.name || (!$eq.text.hasNonWhiteSpace(this._text))) return this.close();
        this.isOpen = false;
        this._editor.requestFocus();
        let request = $eq.cancellation.source();
        this._request = request;
        this.changed?.();
        this.rename([...this.providers], this._by, this._text, null, this._generation, request.token);
        return true;
    }

    close() {
        if (!this.isOpen) return false;
        this.end();
        this._editor.requestFocus();
        return true;
    }

    dismiss() {
        if (this.isOpen || this._range == null && !(this._request == null)) this.end();
    }

    codeFocusChanged(focused: boolean) {
        if (!this.isOpen) {
            if (!focused) this.dismiss();
        } else if (!focused) this._held = true; else if (this._held) this.dismiss();
    }

    unsay() {
        if (this.refusal == null) return false;
        this.refusal = null;
        this.changed?.();
        return true;
    }

    moved(edited: boolean) {
        this.unsay();
        if (!this.isOpen && this._request == null) return;
        let selection = this._editor.selection;
        let name: any; 
        if (!edited && (name = this._range) != null && CodePosition.opLessOrEqual(name.start, selection.start) && CodePosition.opLessOrEqual(selection.end, name.end)) return;
        if (!this.close()) this.end();
    }

    end() {
        this._generation = this._generation + 1 | 0;
        ProviderRequest$cancel(this._request, this.failed);
        this._request = null;
        this._range = null;
        if (!this.isOpen) return;
        this.isOpen = false;
        this.changed?.();
    }

    refuse(reason: string | null) {
        this._request = null;
        this.end();
        this.refusal = new CodeRenameRefusal(this._editor.selection.focus, reason);
        this.changed?.();
    }

    async prepare(providers: any[], at: number, refused: string | null, generation: number, cancellation: CancellationToken) {
        let target: CodeRenameTarget | null = null;
        try {
            target = await $eq.collections.item(providers, at).prepareAsync(this._editor.document, this._at, cancellation);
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
            if ((target != null && target.refusal == null)) {
                this.open(target.range, target.name, at);
                return;
            }
            let said = CodeRename.said(refused, (target?.refusal ?? null));
            if ((at + 1 | 0) < $eq.collections.count(providers)) this.prepare(providers, at + 1 | 0, said, generation, cancellation); else { let word: any; if (said == null && (word = this._editor.document.nameAt(this._at)) != null) this.open(word, null, 0); else this.refuse(said); }
        });
    }

    open(range: CodeRange, name: string | null, by: number) {
        let document = this._editor.document;
        let held = new CodeRange(document.clamp(range.start), document.clamp(range.end));
        this._editor.leaveCode();
        this._request = null;
        this._range = held;
        this._by = by;
        this.name = name ?? document.textIn(held);
        this._text = this.name;
        this._held = false;
        this.isOpen = true;
        this.changed?.();
        this.opened?.();
    }

    async rename(providers: any[], at: number, name: string, refused: string | null, generation: number, cancellation: CancellationToken) {
        let edits: CodeRenameEdits | null = null;
        try {
            edits = await $eq.collections.item(providers, at).renameAsync(this._editor.document, this._at, name, cancellation);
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
            if ((edits != null && edits.refusal == null)) {
                this.write(edits);
                return;
            }
            let said = CodeRename.said(refused, (edits?.refusal ?? null));
            if ((at + 1 | 0) < $eq.collections.count(providers)) this.rename(providers, at + 1 | 0, name, said, generation, cancellation); else this.refuse(said);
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
        this._request = null;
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

