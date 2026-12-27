import { CodeDocument } from "./CodeDocument";
import { CodeEditorController } from "./CodeEditorController";
import { CodeLocation } from "./CodeLocation";
import { CodePosition } from "./CodePosition";
import { UiThread$run } from "./UiThread$run";
import { CancellationToken } from "../../utils/cancellation";
import { filter as $eq$exceptions$filter, is as $eq$exceptions$is } from "../../utils/exceptions";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export class CodeReferences {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this.providers = [];
        this.failed = null;
        this._editor = editor;
    }

    _editor!: CodeEditorController;
    providers!: any[];
    failed!: ((exception: Error) => void) | null;

    async requestAsync(position: CodePosition, cancellation: CancellationToken) {
        let document = this._editor.document;
        let asked: any[] = [];
        for (const provider of $eq$collections$sequenceWalk(this.providers)) $eq$collections$listAdd(asked, this.askOne(provider, document, position, cancellation));
        let answers: any[] = [];
        for (const one of $eq$collections$listWalk(asked)) $eq$collections$listAdd(answers, await one);
        cancellation.throwIfCancellationRequested();
        return CodeLocation.joined(answers);
    }

    async askOne(provider: any, document: CodeDocument, position: CodePosition, cancellation: CancellationToken) {
        try {
            return await provider.referencesAsync(document, position, cancellation);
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
        return 'eQuantic.UI.Code.CodeReferences';
    }
}

