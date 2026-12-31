import { CodeCompletionContext } from "./CodeCompletionContext";
import { CodeCompletionItem } from "./CodeCompletionItem";
import { CodeCompletionList } from "./CodeCompletionList";
import { CodeDocument } from "./CodeDocument";
import { CodePosition } from "./CodePosition";
import { CancellationToken } from "../../utils/cancellation";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";
import { plain as $eq$text$plain } from "../../utils/plain-text";

export class CodeChoiceProvider {
    static $interfaces = ['eQuantic.UI.Code.ICodeCompletionProvider'];

    constructor(options: string[]) {
        this._list = null!;
        let items: CodeCompletionItem[] = [];
        for (let i = 0; i < $eq$collections$count(options); i = i + 1 | 0) {
            let $n0: CodeCompletionItem; 
            $eq$collections$listAdd(items, ($n0 = new CodeCompletionItem($eq$collections$item(options, i), 'value'), $n0.sortText = $eq$text$plain(i, 'int32').padStart(6, '0'), $n0));
        }
        this._list = new CodeCompletionList($eq$held(items, 'System.Collections.Generic.List`1[eQuantic.UI.Code.CodeCompletionItem]'));
    }

    _list!: CodeCompletionList;

    async completeAsync(_document: CodeDocument, _position: CodePosition, _context: CodeCompletionContext, _cancellation: CancellationToken) {
        return Promise.resolve(this._list);
    }

    get triggerCharacters(): string[] {
        return [];
    }

    async resolveAsync(item: CodeCompletionItem, _cancellation: CancellationToken) {
        return Promise.resolve(item);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeChoiceProvider';
    }
}

