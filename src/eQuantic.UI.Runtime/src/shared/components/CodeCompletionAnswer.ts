import { $eq } from "../runtime-exports";
import { CodeCompletionList } from "./CodeCompletionList";
import { CodeCompletionOffer } from "./CodeCompletionOffer";
import { CodeEdit } from "./CodeEdit";
import { CodeRange } from "./CodeRange";
import { CodeShift } from "./CodeShift";
import { CodeTextEdit } from "./CodeTextEdit";

export class CodeCompletionAnswer {
    constructor(provider: any, askedWord: string, asked: number, list: CodeCompletionList) {
        this._from = CodeRange.$zero();
        this._to = CodeRange.$zero();
        this._through = -1;
        this.provider = null;
        this.askedWord = null!;
        this.asked = 0;
        this.isIncomplete = false;
        this.offers = [];
        this.provider = provider;
        this.askedWord = askedWord;
        this.asked = asked;
        this.isIncomplete = list.isIncomplete;
        for (const item of $eq.collections.sequenceWalk(list.items)) $eq.collections.listAdd(this.offers, new CodeCompletionOffer(this, item));
    }

    _from!: CodeRange;
    _to!: CodeRange;
    _through!: number;
    provider!: any;
    askedWord!: string;
    asked!: number;
    isIncomplete!: boolean;
    offers!: CodeCompletionOffer[];

    carried(range: CodeRange, edits: CodeEdit[]) {
        if (this._through < 0 || !$eq.equals(range, this._from)) {
            this._from = range;
            this._to = range;
            this._through = this.asked;
        }
        for (; this._through < $eq.collections.count(edits); this._through = this._through + 1 | 0) this._to = new CodeRange($eq.collections.item(edits, this._through).carryAnchor(this._to.start), $eq.collections.item(edits, this._through).carryReach(this._to.end));
        return this._to;
    }

    carriedAway(additional: CodeTextEdit[], edits: CodeEdit[]) {
        let carried: CodeTextEdit[] = $eq.collections.listCopy(additional);
        for (let at = this.asked; at < $eq.collections.count(edits); at = at + 1 | 0) {
            let shift = new CodeShift($eq.collections.item(edits, at));
            for (let i = 0; i < carried.length; i = i + 1 | 0) $eq.collections.listSet(carried, i, $eq.withPatch(carried[i], { range: shift.carry(carried[i].range) }));
        }
        return carried;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeCompletionAnswer';
    }
}

