export class MarkdownRun {
    constructor() {
        this.text = '';
        this.href = '';
    }

    text!: string;
    bold: boolean = false;
    italic: boolean = false;
    code: boolean = false;
    href!: string;

    get isLink(): boolean {
        return this.href.length > 0;
    }

    toString(): string {
        return 'eQuantic.UI.Components.MarkdownRun';
    }
}

