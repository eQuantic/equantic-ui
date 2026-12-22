import { MarkdownRun } from "./MarkdownRun";

export class MarkdownListItem {
    constructor() {
        this.runs = [];
        this.depth = 0;
        this.marker = '•';
    }

    runs!: MarkdownRun[];
    depth!: number;
    marker!: string;

    toString(): string {
        return 'eQuantic.UI.Components.MarkdownListItem';
    }
}

