export class MermaidNodeRef {
    constructor() {
        this.id = '';
        this.label = '';
        this.shape = 'rect';
    }

    id!: string;
    label!: string;
    shape!: string;
    shaped: boolean = false;
    end: number = 0;

    toString(): string {
        return 'eQuantic.UI.Components.MermaidNodeRef';
    }
}

