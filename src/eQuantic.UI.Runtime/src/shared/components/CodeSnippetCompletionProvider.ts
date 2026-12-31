import { CodeCompletionContext } from "./CodeCompletionContext";
import { CodeCompletionItem } from "./CodeCompletionItem";
import { CodeCompletionList } from "./CodeCompletionList";
import { CodeDocument } from "./CodeDocument";
import { CodePosition } from "./CodePosition";
import { CodeSnippet } from "./CodeSnippet";
import { CodeSnippetDefinition } from "./CodeSnippetDefinition";
import { CancellationToken } from "../../utils/cancellation";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";

export class CodeSnippetCompletionProvider {
    static $interfaces = ['eQuantic.UI.Code.ICodeCompletionProvider'];

    constructor(snippets: CodeSnippetDefinition[]) {
        this._items = [];
        for (const snippet of $eq$collections$sequenceWalk(snippets)) {
            let $n0: CodeCompletionItem; 
            $eq$collections$listAdd(this._items, ($n0 = new CodeCompletionItem(snippet.prefix, 'snippet'), $n0.detail = snippet.description, $n0.snippet = CodeSnippet.parse(snippet.body), $n0));
        }
    }

    _items!: CodeCompletionItem[];

    async completeAsync(document: CodeDocument, position: CodePosition, _context: CodeCompletionContext, _cancellation: CancellationToken) {
        let line = document.line(position.line);
        let start = position.column;
        while (start > 0 && CodeDocument.isWordChar(line[start - 1 | 0])) start = start - 1 | 0;
        if (start > 0 && line[start - 1 | 0] === '.') return Promise.resolve(CodeCompletionList.empty);
        return Promise.resolve(new CodeCompletionList($eq$held(this._items, 'System.Collections.Generic.List`1[eQuantic.UI.Code.CodeCompletionItem]')));
    }

    get triggerCharacters(): string[] {
        return [];
    }

    async resolveAsync(item: CodeCompletionItem, _cancellation: CancellationToken) {
        return Promise.resolve(item);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeSnippetCompletionProvider';
    }
}

