import { CodeDocument } from "./CodeDocument";
import { CodeFold } from "./CodeFold";
import { CodeLineCells } from "./CodeLineCells";
import { CancellationToken } from "../../utils/cancellation";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { trim as $eq$text$trim } from "../../utils/white-space";

export class IndentationFoldProvider {
    static $interfaces = ['eQuantic.UI.Code.ICodeFoldProvider'];

    constructor(tabSize: number = 4) {
        this._tabSize = 0;
        this._tabSize = tabSize;
    }

    _tabSize!: number;

    async foldsAsync(document: CodeDocument, _cancellation: CancellationToken) {
        return Promise.resolve(this.foldsOf(document));
    }

    depthOf(document: CodeDocument, line: number) {
        return CodeLineCells.widthOf(document.indentOf(line), this._tabSize);
    }

    foldsOf(document: CodeDocument) {
        let folds: CodeFold[] = [];
        for (let line = 0; line < (document.lineCount - 1 | 0); line = line + 1 | 0) {
            let text = document.line(line);
            if ($eq$text$trim(text).length === 0) continue;
            let indent = this.depthOf(document, line);
            let last = line;
            for (let next = line + 1 | 0; next < document.lineCount; next = next + 1 | 0) {
                let candidate = document.line(next);
                if ($eq$text$trim(candidate).length === 0) continue;
                if (this.depthOf(document, next) <= indent) break;
                last = next;
            }
            if (last > line) $eq$collections$listAdd(folds, new CodeFold(line, last));
        }
        return folds;
    }

    toString(): string {
        return 'eQuantic.UI.Code.IndentationFoldProvider';
    }
}

