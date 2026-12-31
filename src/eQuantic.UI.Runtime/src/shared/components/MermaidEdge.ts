export class MermaidEdge {
    constructor() {
        this.from = '';
        this.to = '';
        this.label = '';
    }

    from!: string;
    to!: string;
    label!: string;
    arrow: boolean = true;

    toString(): string {
        return 'eQuantic.UI.Components.MermaidEdge';
    }
}

