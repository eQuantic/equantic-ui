import { MermaidArrowhead } from "./MermaidArrowhead";
import { MermaidCurve } from "./MermaidCurve";
import { MermaidLabel } from "./MermaidLabel";
import { MermaidPlacedNode } from "./MermaidPlacedNode";
import { MermaidSegment } from "./MermaidSegment";

export class MermaidScene {
    constructor() {
        this.nodes = [];
        this.segments = [];
        this.curves = [];
        this.arrows = [];
        this.labels = [];
    }

    width: number = 0;
    height: number = 0;
    nodes!: MermaidPlacedNode[];
    segments!: MermaidSegment[];
    curves!: MermaidCurve[];
    arrows!: MermaidArrowhead[];
    labels!: MermaidLabel[];

    toString(): string {
        return 'eQuantic.UI.Components.MermaidScene';
    }
}

