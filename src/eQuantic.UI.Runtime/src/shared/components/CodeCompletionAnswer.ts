import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { CodeCompletionList } from "./CodeCompletionList";
import { CodeCompletionOffer } from "./CodeCompletionOffer";
import { CodeEdit } from "./CodeEdit";
import { CodeRange } from "./CodeRange";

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
        for (const item of $eq$collections$sequenceWalk(list.items)) $eq$collections$listAdd(this.offers, new CodeCompletionOffer(this, item));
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
        if (this._through < 0 || !$eq$equals(range, this._from)) {
            this._from = range;
            this._to = range;
            this._through = this.asked;
        }
        for (; this._through < $eq$collections$count(edits); this._through = this._through + 1 | 0) this._to = new CodeRange($eq$collections$item(edits, this._through).carryAnchor(this._to.start), $eq$collections$item(edits, this._through).carryReach(this._to.end));
        return this._to;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeCompletionAnswer';
    }
}

