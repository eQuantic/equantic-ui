export class MermaidMessage {
    constructor() {
        this.from = '';
        this.to = '';
        this.label = '';
    }

    from!: string;
    to!: string;
    label!: string;
    dashed: boolean = false;

    toString(): string {
        return 'eQuantic.UI.Components.MermaidMessage';
    }
}

