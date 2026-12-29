import { CodeCompletionItem } from "./CodeCompletionItem";

export class ServedList {
    constructor(number: number = 0, items: CodeCompletionItem[] = null!) {
        this.number = number;
        this.items = items;
    }

    number!: number;
    items!: CodeCompletionItem[];

    toString(): string {
        return 'eQuantic.UI.Code.ServedList';
    }
}

