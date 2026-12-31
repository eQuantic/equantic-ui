import { CodeDocument } from "./CodeDocument";
import { CodeOccurrence } from "./CodeOccurrence";
import { CodePosition } from "./CodePosition";
import { CodeSearch } from "./CodeSearch";
import { CodeSearchPattern } from "./CodeSearchPattern";
import { CancellationToken } from "../../utils/cancellation";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";

export class CodeWordOccurrenceProvider {
    static $interfaces = ['eQuantic.UI.Code.ICodeOccurrenceProvider'];

    constructor() {}

    async occurrencesAsync(document: CodeDocument, position: CodePosition, _cancellation: CancellationToken) {
        return Promise.resolve(CodeWordOccurrenceProvider.of(document, position));
    }

    static of(document: CodeDocument, position: CodePosition) {
        let found: CodeOccurrence[] = [];
        let name: any; 
        if (!((name = document.nameAt(position)) != null)) return found;
        let search = new CodeSearch(document.textIn(name), true, true);
        for (const range of $eq$collections$listWalk(new CodeSearchPattern(search).in(document))) $eq$collections$listAdd(found, new CodeOccurrence(range));
        return found;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeWordOccurrenceProvider';
    }
}

