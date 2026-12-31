export class MermaidCurve {
    constructor() {
        this.path = '';
        this.viewBox = '';
    }

    x: number = 0;
    y: number = 0;
    w: number = 0;
    h: number = 0;
    path!: string;
    viewBox!: string;

    toString(): string {
        return 'eQuantic.UI.Components.MermaidCurve';
    }
}

