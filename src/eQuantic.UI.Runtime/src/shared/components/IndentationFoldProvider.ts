import { $eq, CancellationToken } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeFold } from "./CodeFold";
import { CodeLineCells } from "./CodeLineCells";

export class IndentationFoldProvider {
    static $interfaces = ['eQuantic.UI.Code.ICodeFoldProvider'];

    constructor(tabSize: number = 4, items: boolean = false) {
        this._tabSize = 0;
        this._items = false;
        this._tabSize = tabSize;
        this._items = items;
    }

    _tabSize!: number;
    _items!: boolean;

    async foldsAsync(document: CodeDocument, _cancellation: CancellationToken) {
        return Promise.resolve(IndentationFoldProvider.foldsOf(document, this._tabSize, this._items));
    }

    static depthOf(document: CodeDocument, line: number, tabSize: number, items: boolean) {
        let indent = document.indentOf(line);
        let text = document.line(line);
        let item = items && text[indent.length] === '-' && ((indent.length + 1 | 0) === text.length || $eq.text.isWhiteSpace(text[indent.length + 1 | 0]));
        return Math.imul(CodeLineCells.widthOf(indent, tabSize), 2) + (item ? 1 : 0) | 0;
    }

    static foldsOf(document: CodeDocument, tabSize: number, items: boolean) {
        let folds: CodeFold[] = [];
        for (let line = 0; line < (document.lineCount - 1 | 0); line = line + 1 | 0) {
            let text = document.line(line);
            if ($eq.text.trim(text).length === 0) continue;
            let indent = IndentationFoldProvider.depthOf(document, line, tabSize, items);
            let last = line;
            for (let next = line + 1 | 0; next < document.lineCount; next = next + 1 | 0) {
                let candidate = document.line(next);
                if ($eq.text.trim(candidate).length === 0) continue;
                if (IndentationFoldProvider.depthOf(document, next, tabSize, items) <= indent) break;
                last = next;
            }
            if (last > line) $eq.collections.listAdd(folds, new CodeFold(line, last));
        }
        return folds;
    }

    toString(): string {
        return 'eQuantic.UI.Code.IndentationFoldProvider';
    }
}

