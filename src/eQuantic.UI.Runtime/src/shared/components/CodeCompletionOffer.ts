import { CodeCompletionAnswer } from "./CodeCompletionAnswer";
import { CodeCompletionItem } from "./CodeCompletionItem";

export class CodeCompletionOffer {
    constructor(answer: CodeCompletionAnswer, item: CodeCompletionItem) {
        this.answer = null!;
        this.answered = null!;
        this.item = null!;
        this.resolving = false;
        this.resolved = false;
        this.group = 0;
        this.sortKey = '';
        this.answer = answer;
        this.answered = item;
        this.item = item;
    }

    answer!: CodeCompletionAnswer;
    answered!: CodeCompletionItem;
    item!: CodeCompletionItem;
    resolving!: boolean;
    resolved!: boolean;
    group!: number;
    sortKey!: string;

    toString(): string {
        return 'eQuantic.UI.Code.CodeCompletionOffer';
    }
}

