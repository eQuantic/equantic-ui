export class MermaidEdgeRef {
    constructor() {
        this.label = '';
    }

    arrow: boolean = false;
    label!: string;
    end: number = 0;

    toString(): string {
        return 'eQuantic.UI.Components.MermaidEdgeRef';
    }
}

