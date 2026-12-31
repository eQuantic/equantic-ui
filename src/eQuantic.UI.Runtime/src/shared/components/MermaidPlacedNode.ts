import { MermaidNode } from "./MermaidNode";

export class MermaidPlacedNode {
    constructor() {
        this.node = new MermaidNode();
    }

    node!: MermaidNode;
    x: number = 0;
    y: number = 0;
    w: number = 0;
    h: number = 0;

    toString(): string {
        return 'eQuantic.UI.Components.MermaidPlacedNode';
    }
}

