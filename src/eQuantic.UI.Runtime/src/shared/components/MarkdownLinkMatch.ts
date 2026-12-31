export class MarkdownLinkMatch {
    constructor() {
        this.label = '';
        this.href = '';
    }

    label!: string;
    href!: string;
    end: number = 0;

    toString(): string {
        return 'eQuantic.UI.Components.MarkdownLinkMatch';
    }
}

