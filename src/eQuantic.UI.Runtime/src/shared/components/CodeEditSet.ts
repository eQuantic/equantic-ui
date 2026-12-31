import { CodeDocument } from "./CodeDocument";
import { CodeDocumentEdit } from "./CodeDocumentEdit";
import { CodeTextEdit } from "./CodeTextEdit";
import { count as $eq$collections$count } from "../../utils/collections";
import { addRange as $eq$collections$addRange } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export class CodeEditSet {
    constructor(here: CodeTextEdit[], elsewhere: CodeDocumentEdit[]) {
        this.here = null!;
        this.elsewhere = null!;
        this.here = here;
        this.elsewhere = elsewhere;
    }

    here!: CodeTextEdit[];
    elsewhere!: CodeDocumentEdit[];

    static of(documents: CodeDocumentEdit[], document: CodeDocument) {
        let here: CodeTextEdit[] = [];
        let elsewhere: CodeDocumentEdit[] = [];
        for (const edits of $eq$collections$sequenceWalk(documents)) {
            if (edits.document == null) $eq$collections$addRange(here, edits.edits); else if ($eq$collections$count(edits.edits) > 0) $eq$collections$listAdd(elsewhere, edits);
        }
        let ordered: any; 
        return (ordered = CodeTextEdit.inOrder(here, document)) != null ? new CodeEditSet(ordered, elsewhere) : null;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeEditSet';
    }
}

