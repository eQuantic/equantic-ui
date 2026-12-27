export class MermaidLabel {
    constructor() {
        this.text = '';
    }

    text!: string;
    x: number = 0;
    y: number = 0;

    toString(): string {
        return 'eQuantic.UI.Components.MermaidLabel';
    }
}

