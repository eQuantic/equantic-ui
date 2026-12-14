import { MarkdownCell } from "./MarkdownCell";
import { MarkdownListItem } from "./MarkdownListItem";
import { MarkdownRow } from "./MarkdownRow";
import { MarkdownRun } from "./MarkdownRun";

export class MarkdownBlock {
    constructor() {
        this.kind = 'paragraph';
        this.level = 0;
        this.text = '';
        this.id = '';
        this.runs = [];
        this.items = [];
        this.lang = '';
        this.raw = '';
        this.head = [];
        this.rows = [];
    }

    kind!: string;
    level!: number;
    text!: string;
    id!: string;
    runs!: MarkdownRun[];
    items!: MarkdownListItem[];
    lang!: string;
    raw!: string;
    head!: MarkdownCell[];
    rows!: MarkdownRow[];

    toString(): string {
        return 'eQuantic.UI.Components.MarkdownBlock';
    }
}

