import { CodeCompletionContext } from "./CodeCompletionContext";
import { CodeCompletionItem } from "./CodeCompletionItem";
import { CodeCompletionList } from "./CodeCompletionList";
import { CodeDocument } from "./CodeDocument";
import { CodePosition } from "./CodePosition";
import { CancellationToken } from "../../utils/cancellation";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";

export class CodeKeywordCompletionProvider {
    static $interfaces = ['eQuantic.UI.Code.ICodeCompletionProvider'];

    constructor() {}

    async completeAsync(document: CodeDocument, position: CodePosition, context: CodeCompletionContext, _cancellation: CancellationToken) {
        let line = document.line(position.line);
        let start = position.column;
        while (start > 0 && CodeDocument.isWordChar(line[start - 1 | 0])) start = start - 1 | 0;
        if (start > 0 && line[start - 1 | 0] === '.') return Promise.resolve(CodeCompletionList.empty);
        let items: CodeCompletionItem[] = [];
        for (const keyword of $eq$collections$sequenceWalk(context.language.keywords)) $eq$collections$listAdd(items, new CodeCompletionItem(keyword, 'keyword'));
        return Promise.resolve(new CodeCompletionList($eq$held(items, 'System.Collections.Generic.List`1[eQuantic.UI.Code.CodeCompletionItem]')));
    }

    get triggerCharacters(): string[] {
        return [];
    }

    async resolveAsync(item: CodeCompletionItem, _cancellation: CancellationToken) {
        return Promise.resolve(item);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeKeywordCompletionProvider';
    }
}

