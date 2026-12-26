import { CodeCompletionAnswer } from "./CodeCompletionAnswer";
import { CodeCompletionItem } from "./CodeCompletionItem";

export class CodeCompletionOffer {
    constructor(answer: CodeCompletionAnswer, item: CodeCompletionItem) {
        this.answer = null!;
        this.answered = null!;
        this.item = null!;
        this.typed = '';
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
    typed!: string;
    resolving!: boolean;
    resolved!: boolean;
    group!: number;
    sortKey!: string;

    get filter(): string {
        return this.answered.filterText ?? this.answered.label;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeCompletionOffer';
    }
}

