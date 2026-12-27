import { MermaidEdge } from "./MermaidEdge";
import { MermaidMessage } from "./MermaidMessage";
import { MermaidNode } from "./MermaidNode";

export class MermaidGraph {
    constructor() {
        this.kind = 'flowchart';
        this.nodes = [];
        this.edges = [];
        this.messages = [];
    }

    kind!: string;
    vertical: boolean = true;
    nodes!: MermaidNode[];
    edges!: MermaidEdge[];
    messages!: MermaidMessage[];

    toString(): string {
        return 'eQuantic.UI.Components.MermaidGraph';
    }
}

