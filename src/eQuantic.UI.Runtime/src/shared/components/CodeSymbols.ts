import { CodeDocument } from "./CodeDocument";
import { CodeEditorController } from "./CodeEditorController";
import { CodeSymbol } from "./CodeSymbol";
import { UiThread$run } from "./UiThread$run";
import { CancellationToken } from "../../utils/cancellation";
import { filter as $eq$exceptions$filter, is as $eq$exceptions$is } from "../../utils/exceptions";
import { addRange as $eq$collections$addRange } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export class CodeSymbols {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this.providers = [];
        this.failed = null;
        this._editor = editor;
    }

    _editor!: CodeEditorController;
    providers!: any[];
    failed!: ((exception: Error) => void) | null;

    async requestAsync(cancellation: CancellationToken) {
        let document = this._editor.document;
        let asked: any[] = [];
        for (const provider of $eq$collections$sequenceWalk(this.providers)) $eq$collections$listAdd(asked, this.askOne(provider, document, cancellation));
        let answer: CodeSymbol[] = [];
        for (const one of $eq$collections$listWalk(asked)) $eq$collections$addRange(answer, await one);
        cancellation.throwIfCancellationRequested();
        return answer;
    }

    async askOne(provider: any, document: CodeDocument, cancellation: CancellationToken) {
        try {
            return await provider.symbolsAsync(document, cancellation);
        } catch ($e: any) {
            let error = $e;
            if ($eq$exceptions$is($e, 'System.OperationCanceledException') && $eq$exceptions$filter(() => cancellation.isCancellationRequested)) {
                return [];
            } else {
                UiThread$run(() => this.failed?.(error));
                return [];
            }
        }
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeSymbols';
    }
}

