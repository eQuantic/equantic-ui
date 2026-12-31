import { CodeChange } from "./CodeChange";
import { CodeDocument } from "./CodeDocument";
import { CodeEdit } from "./CodeEdit";
import { CodeEditorController } from "./CodeEditorController";
import { CodeSemanticLayer } from "./CodeSemanticLayer";
import { CodeSemanticToken } from "./CodeSemanticToken";
import { ProviderQuestion } from "./ProviderQuestion";
import { count as $eq$collections$count } from "../../utils/collections";
import { timeSpan as $eq$time$timeSpan, TimeSpan } from "../../utils/datetime";
import { boundDelegate as $eq$delegates$bound } from "../../utils/delegates";
import { listAdd as $eq$collections$listAdd, listClear as $eq$collections$listClear, listWalk as $eq$collections$listWalk } from "../../utils/list-version";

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
        this._question = ProviderQuestion.aboutText(editor, $eq$delegates$bound(this, this.edited), $eq$delegates$bound(this, this.check), (error) => this.failed?.(error));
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

