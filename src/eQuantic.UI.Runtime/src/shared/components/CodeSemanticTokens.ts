import { TimeSpan } from "../../semantics/time";
import { $eq$collections$count, $eq$collections$listAdd, $eq$collections$listClear, $eq$collections$listWalk } from "../../semantics/core";
import { $eq$delegates$bound, $eq$delegates$combine } from "../../semantics/language";
import { $eq$time$timeSpan } from "../../semantics/time";
import { CodeChange } from "./CodeChange";
import { CodeDocument } from "./CodeDocument";
import { CodeEdit } from "./CodeEdit";
import { CodeEditorController } from "./CodeEditorController";
import { CodeSemanticLayer } from "./CodeSemanticLayer";
import { CodeSemanticToken } from "./CodeSemanticToken";
import { ProviderQuestion } from "./ProviderQuestion";

export class CodeSemanticTokens {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._question = null!;
        this._since = [];
        this.providers = [];
        this.delay = $eq$time$timeSpan.fromMilliseconds(300n);
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        this._question = new ProviderQuestion((error) => this.failed?.(error));
        editor.changed = $eq$delegates$combine(editor.changed, $eq$delegates$bound(this, this.edited));
        editor.highlighter.languageChanged = $eq$delegates$combine(editor.highlighter.languageChanged, $eq$delegates$bound(this, this.check));
    }

    _editor!: CodeEditorController;
    _question!: ProviderQuestion;
    _since!: CodeEdit[];
    providers!: any[];
    delay!: TimeSpan;
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;

    check() {
        this._question.drop();
        if ($eq$collections$count(this.providers) > 0) this._question.start($eq$time$timeSpan.zero, $eq$delegates$bound(this, this.ask)); else this.show(null);
    }

    carry(edit: CodeEdit) {
        this._editor.highlighter.semantics?.carry(edit);
        if (this._question.isOut) $eq$collections$listAdd(this._since, edit);
    }

    edited(change: CodeChange) {
        if (change.replaced) {
            this._editor.highlighter.semantics = null;
            this.check();
            return;
        }
        if ($eq$collections$count(this.providers) > 0 && !this._question.isOut) this._question.start(this.delay, $eq$delegates$bound(this, this.ask));
    }

    show(layer: CodeSemanticLayer | null) {
        if (layer == null && this._editor.highlighter.semantics == null) return;
        this._editor.highlighter.semantics = layer;
        this.changed?.();
    }

    ask(number: number) {
        let document = this._editor.document;
        $eq$collections$listClear(this._since);
        this._question.first(number, [...this.providers], (provider, cancellation) => provider.tokensAsync(document, cancellation), (answer, _: number) => this.answered(answer, document));
    }

    answered(answer: CodeSemanticToken[] | null, document: CodeDocument) {
        this._question.over();
        let edited = this._since.length > 0;
        let layer: CodeSemanticLayer | null = null;
        if (!(answer == null)) {
            layer = new CodeSemanticLayer(answer, document);
            for (const edit of $eq$collections$listWalk(this._since)) layer.carry(edit);
        }
        $eq$collections$listClear(this._since);
        if (!(layer == null) || !this._question.threw) this.show(layer);
        if (edited && !this._question.isOut) this._question.start(this.delay, $eq$delegates$bound(this, this.ask));
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeSemanticTokens';
    }
}

