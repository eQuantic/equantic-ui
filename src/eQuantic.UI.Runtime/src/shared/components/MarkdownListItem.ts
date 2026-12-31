import { MarkdownRun } from "./MarkdownRun";

export class MarkdownListItem {
    constructor() {
        this.runs = [];
        this.marker = '•';
    }

    runs!: MarkdownRun[];
    depth: number = 0;
    marker!: string;

    toString(): string {
        return 'eQuantic.UI.Components.MarkdownListItem';
    }
}

