import { $eq, CancellationToken, CancellationTokenSource, TimeSpan } from "../runtime-exports";
import { CodeChange } from "./CodeChange";
import { CodeDocument } from "./CodeDocument";
import { CodeEdit } from "./CodeEdit";
import { CodeEditorController } from "./CodeEditorController";
import { CodeSemanticLayer } from "./CodeSemanticLayer";
import { CodeSemanticToken } from "./CodeSemanticToken";
import { ProviderRequest$cancel } from "./ProviderRequest$cancel";
import { UiThread$run } from "./UiThread$run";

export class CodeSemanticTokens {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._generation = 0;
        this._waiting = false;
        this._request = null;
        this._since = [];
        this.providers = [];
        this.delay = $eq.time.timeSpan.fromMilliseconds(300n);
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        editor.changed = $eq.delegates.combine(editor.changed, $eq.delegates.bound(this, this.edited));
    }

    _editor!: CodeEditorController;
    _generation!: number;
    _waiting!: boolean;
    _request!: CancellationTokenSource | null;
    _since!: CodeEdit[];
    providers!: any[];
    delay!: TimeSpan;
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;

    check() {
        this.drop();
        if ($eq.collections.count(this.providers) > 0) this.ask(); else this.show(null);
    }

    carry(edit: CodeEdit) {
        this._editor.highlighter.semantics?.carry(edit);
        if (!(this._request == null)) $eq.collections.listAdd(this._since, edit);
    }

    edited(change: CodeChange) {
        if (change.replaced) {
            this._editor.highlighter.semantics = null;
            this.check();
            return;
        }
        if ($eq.collections.count(this.providers) > 0 && this._request == null && !this._waiting) this.wait();
    }

    drop() {
        this._generation = this._generation + 1 | 0;
        this._waiting = false;
        ProviderRequest$cancel(this._request, this.failed);
        this._request = null;
        $eq.collections.listClear(this._since);
    }

    show(layer: CodeSemanticLayer | null) {
        if (layer == null && this._editor.highlighter.semantics == null) return;
        this._editor.highlighter.semantics = layer;
        this.changed?.();
    }

    async wait() {
        let generation = this._generation;
        if ((this.delay.compareTo($eq.time.timeSpan.zero) > 0)) {
            this._waiting = true;
            await $eq.task.delay(this.delay);
        }
        UiThread$run(() => {
            if (generation !== this._generation) return;
            this._waiting = false;
            this.ask();
        });
    }

    ask() {
        let request = $eq.cancellation.source();
        this._request = request;
        $eq.collections.listClear(this._since);
        this.askOne([...this.providers], 0, this._editor.document, this._generation, false, request.token);
    }

    async askOne(providers: any[], at: number, document: CodeDocument, generation: number, failed: boolean, cancellation: CancellationToken) {
        let answer: any = null;
        try {
            answer = await $eq.collections.item(providers, at).tokensAsync(document, cancellation);
        } catch ($e: any) {
            let error = $e;
            if ($eq.exceptions.is($e, 'System.OperationCanceledException') && $eq.exceptions.filter(() => cancellation.isCancellationRequested)) {
                return;
            } else {
                failed = true;
                UiThread$run(() => this.failed?.(error));
            }
        }
        UiThread$run(() => {
            if (generation !== this._generation) return;
            if (answer == null && (at + 1 | 0) < $eq.collections.count(providers)) {
                this.askOne(providers, at + 1 | 0, document, generation, failed, cancellation);
                return;
            }
            this.answered(answer, document, failed);
        });
    }

    answered(answer: CodeSemanticToken[] | null, document: CodeDocument, failed: boolean) {
        this._request = null;
        let edited = this._since.length > 0;
        if (!(answer == null)) {
            let layer = new CodeSemanticLayer(answer, document);
            for (const edit of $eq.collections.listWalk(this._since)) layer.carry(edit);
            this.show(layer);
        } else if (!failed) {
            this.show(null);
        }
        $eq.collections.listClear(this._since);
        if (edited && this._request == null && !this._waiting) this.wait();
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeSemanticTokens';
    }
}

